using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.ContactVerificationRequest;
using ArtsakhApp.Application.Conversations;
using ArtsakhApp.Application.Conversations.Commands;
using ArtsakhApp.Application.Conversations.Queries;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.Notifications.Services;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationStatusHistories;
using Microsoft.Extensions.DependencyInjection;

namespace ArtsakhApp.Application.DependencyInjection;
public static class NotificationAndVerificationServiceRegistration
{
    public static IServiceCollection AddNotificationAndVerificationServices(this IServiceCollection services)
    {
        // --- Notifications ---
        services.AddScoped<INotificationCreator, NotificationCreator>();
        services.AddScoped<INotificationSendService, NotificationSendService>();
        services.AddScoped<INotificationManager, NotificationManager>();
        services.AddScoped<INotificationReader, NotificationReader>();
        services.AddScoped<IUserNotificationService, UserNotificationService>();
        services.AddScoped<ITechnicalNotificationService, TechnicalNotificationService>();

        // --- Verification ---
        services.AddScoped<IVerificationCodeService, VerificationCodeService>();
        services.AddScoped<IContactVerificationRequestService, ContactVerificationRequestService>();
        services.AddScoped<IVerificationStatusHistoryService, VerificationStatusHistoryService>();
        services.AddScoped<IVerificationManager, VerificationManager>();

        // --- Communication ---
        services.AddSingleton<ISmsSenderService, SmsSenderService>();
        services.AddTransient<IEmailSenderService, EmailSenderService>();

        // --- Conversation ---
        services.AddScoped<IConversationCommandService, ConversationCommandService>();
        services.AddScoped<IConversationQueryService, ConversationQueryService>();
        services.AddScoped<INotificationHub, NotificationHubService>();

        return services;
    }
}
