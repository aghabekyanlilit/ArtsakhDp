using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications.Models.Dtos;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Application.Notifications.Services;

public interface INotificationSendService
{
    Task SendBatchNotificationsAsync(Guid notificationId, CancellationToken cancellationToken);
}

public class NotificationSendService : INotificationSendService
{
    private const int BatchSize = 300;
    private const int MaxParallelism = 10;
    private const int MaxRetryAttempts = 3;
    private const int MaxRetryDelayMs = 30_000;
    private const int JitterMs = 500;

    private readonly IApplicationDbContext context;
    private readonly IEmailSenderService emailSenderService;
    private readonly ISmsSenderService smsSenderService;
    private readonly INotificationHub notificationHub;
    private readonly ILogger<NotificationSendService> logger;

    public NotificationSendService(
        IApplicationDbContext context,
        IEmailSenderService emailSenderService,
        ISmsSenderService smsSenderService,
        INotificationHub notificationHub,
        ILogger<NotificationSendService> logger)
    {
        this.context = context;
        this.emailSenderService = emailSenderService;
        this.smsSenderService = smsSenderService;
        this.notificationHub = notificationHub;
        this.logger = logger;
    }

    public async Task SendBatchNotificationsAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        var notification = await context.Notifications
            .AsNoTracking()
            .Include(n => n.Translations)
            .FirstOrDefaultAsync(n => n.Id == notificationId, cancellationToken);

        if (notification == null) return;

        // Pre-compute channel flags and cache translations — done once, reused across all batches
        bool sendInApp = notification.SendingTypes.Contains(NotificationSendingType.InApp.ToString());
        bool sendEmail = notification.SendingTypes.Contains(NotificationSendingType.Email.ToString());
        bool sendSms = notification.SendingTypes.Contains(NotificationSendingType.Sms.ToString());

        var translationsByLang = notification.Translations.ToDictionary(t => t.Language);

        var notificationDto = new NotificationDto(
            Id: notification.Id,
            Title: notification.Title,
            Body: notification.Body,
            CreatedAt: notification.Created,
            StartDate: notification.StartDate,
            EndDate: notification.EndDate,
            Category: notification.Category,
            Params: notification.Params
        );

        // One query for all recipient preferred languages — only (Id, Language), negligible memory
        var preferredLangs = await context.Users
            .Where(u => context.UserNotifications
                .Where(un => un.NotificationId == notificationId)
                .Select(un => un.UserId)
                .Contains(u.Id))
            .Select(u => new { u.Id, u.PreferredLanguage })
            .ToDictionaryAsync(u => u.Id, u => u.PreferredLanguage, cancellationToken);

        int offset = 0;
        while (true)
        {
            var batch = await context.UserNotifications
                .Where(un => un.NotificationId == notificationId
                    && (!sendInApp  || un.InAppState  != SendingState.Sent)
                    && (!sendEmail  || un.EmailState  != SendingState.Sent)
                    && (!sendSms    || un.SmsState    != SendingState.Sent))
                .OrderBy(un => un.Id)
                .Skip(offset)
                .Take(BatchSize)
                .Select(un => new { un.Id, un.UserId, un.UserEmail, un.UserPhoneNumber })
                .ToListAsync(cancellationToken);

            if (batch.Count == 0) break;

            var userIds = batch.Select(r => r.UserId).ToList();
            var batchIds = batch.Select(r => r.Id).ToList();

            // InApp: chunked SignalR calls (large userIds lists can exceed hub limits)
            if (sendInApp)
            {
                foreach (var chunk in userIds.Chunk(1000))
                    await notificationHub.SendNotificationsAsync(chunk.ToList(), notificationDto);

                await context.UserNotifications
                    .Where(un => batchIds.Contains(un.Id))
                    .ExecuteUpdateAsync(s => s.SetProperty(un => un.InAppState, SendingState.Sent), cancellationToken);
            }

            if (sendEmail || sendSms)
            {
                // Pre-resolve content per recipient — keyed by language
                var recipientContent = batch.Select(r =>
                {
                    var lang = preferredLangs.TryGetValue(r.UserId, out var l) ? l : Language.Hy;
                    translationsByLang.TryGetValue(lang, out var translation);
                    var title = translation?.Title
                        ?? NotificationTemplates.Get(lang, notification.Title, notification.Params)
                        ?? notification.Title;
                    var body = translation?.Body
                        ?? NotificationTemplates.Get(lang, notification.Body ?? string.Empty, notification.Params)
                        ?? notification.Body ?? string.Empty;
                    return (r.Id, r.UserEmail, r.UserPhoneNumber, Title: title, Body: body);
                }).ToList();

                // Email: one API call per language group instead of one per recipient
                var emailResultsById = new Dictionary<Guid, SendingState>();
                if (sendEmail)
                {
                    var byContent = recipientContent
                        .Where(r => !string.IsNullOrWhiteSpace(r.UserEmail))
                        .GroupBy(r => (r.Title, r.Body));

                    foreach (var group in byContent)
                    {
                        var emails = group.Select(r => r.UserEmail!).ToList();
                        var state = await SendEmailBatchWithRetryAsync(emails, group.Key.Title, group.Key.Body, cancellationToken);
                        foreach (var r in group)
                            emailResultsById[r.Id] = state;
                    }

                    foreach (var r in recipientContent.Where(r => string.IsNullOrWhiteSpace(r.UserEmail)))
                        emailResultsById[r.Id] = SendingState.Failed;
                }

                // SMS: no batch API — parallel per-recipient sends
                var smsResultsById = new Dictionary<Guid, SendingState>();
                if (sendSms)
                {
                    using var semaphore = new SemaphoreSlim(MaxParallelism, MaxParallelism);
                    var smsTasks = recipientContent.Select(async r =>
                    {
                        await semaphore.WaitAsync(cancellationToken);
                        try
                        {
                            var state = await SendSmsWithRetryAsync(r.UserPhoneNumber, r.Title, r.Body, cancellationToken);
                            return (r.Id, state);
                        }
                        finally { semaphore.Release(); }
                    });

                    foreach (var (id, state) in await Task.WhenAll(smsTasks))
                        smsResultsById[id] = state;
                }

                // Batch UPDATE grouped by outcome
                if (sendEmail)
                {
                    var sentIds = emailResultsById.Where(kv => kv.Value == SendingState.Sent).Select(kv => kv.Key).ToList();
                    var failedIds = emailResultsById.Where(kv => kv.Value == SendingState.Failed).Select(kv => kv.Key).ToList();

                    if (sentIds.Count > 0)
                        await context.UserNotifications.Where(un => sentIds.Contains(un.Id))
                            .ExecuteUpdateAsync(s => s.SetProperty(un => un.EmailState, SendingState.Sent), cancellationToken);
                    if (failedIds.Count > 0)
                        await context.UserNotifications.Where(un => failedIds.Contains(un.Id))
                            .ExecuteUpdateAsync(s => s.SetProperty(un => un.EmailState, SendingState.Failed), cancellationToken);
                }

                if (sendSms)
                {
                    var sentIds = smsResultsById.Where(kv => kv.Value == SendingState.Sent).Select(kv => kv.Key).ToList();
                    var failedIds = smsResultsById.Where(kv => kv.Value == SendingState.Failed).Select(kv => kv.Key).ToList();

                    if (sentIds.Count > 0)
                        await context.UserNotifications.Where(un => sentIds.Contains(un.Id))
                            .ExecuteUpdateAsync(s => s.SetProperty(un => un.SmsState, SendingState.Sent), cancellationToken);
                    if (failedIds.Count > 0)
                        await context.UserNotifications.Where(un => failedIds.Contains(un.Id))
                            .ExecuteUpdateAsync(s => s.SetProperty(un => un.SmsState, SendingState.Failed), cancellationToken);
                }
            }

            offset += batch.Count;
            if (batch.Count < BatchSize) break;
        }
    }

    private async Task<SendingState> SendEmailBatchWithRetryAsync(
        List<string> emails, string title, string body, CancellationToken cancellationToken)
    {
        for (int attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
            {
                var success = await emailSenderService.SendEmailsAsync(emails, title, title, body, cancellationToken);
                if (success) return SendingState.Sent;
            }
            catch (Exception ex) when (attempt < MaxRetryAttempts)
            {
                logger.LogWarning(ex, "Email batch attempt {Attempt}/{Max} failed ({Count} recipients)", attempt, MaxRetryAttempts, emails.Count);
                await Task.Delay(ExponentialBackoff(attempt), cancellationToken);
            }
        }

        logger.LogError("Email batch failed after {Max} attempts ({Count} recipients)", MaxRetryAttempts, emails.Count);
        return SendingState.Failed;
    }

    private async Task<SendingState> SendSmsWithRetryAsync(
        string? phone, string title, string body, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(phone)) return SendingState.Failed;

        var message = SmsMessageTemplate.GetNotificationMessage(title, body);
        for (int attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            try
            {
                var result = await smsSenderService.SendMessage(phone, message);
                if (result.Success) return SendingState.Sent;
            }
            catch (Exception ex) when (attempt < MaxRetryAttempts)
            {
                logger.LogWarning(ex, "SMS attempt {Attempt}/{Max} failed for {Phone}", attempt, MaxRetryAttempts, phone);
                await Task.Delay(ExponentialBackoff(attempt), cancellationToken);
            }
        }

        logger.LogError("SMS failed after {Max} attempts for {Phone}", MaxRetryAttempts, phone);
        return SendingState.Failed;
    }

    private static TimeSpan ExponentialBackoff(int attempt)
    {
        var baseMs = (int)Math.Min(Math.Pow(2, attempt) * 1000, MaxRetryDelayMs);
        var jitter = Random.Shared.Next(-JitterMs, JitterMs);
        return TimeSpan.FromMilliseconds(baseMs + jitter);
    }
}
