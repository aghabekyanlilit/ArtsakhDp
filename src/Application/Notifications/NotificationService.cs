using ArtsakhApp.Application.ActionHistories;
using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.People.Queries;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IEmailSenderService emailSenderService,
    IPersonQueryService personQueryService,
    ILogger<NotificationService> logger,
    IActionHistoryService actionHistoryService)
    : INotificationService;
