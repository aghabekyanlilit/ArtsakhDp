using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application._Common.Services;
using ArtsakhApp.Application.ContactVerificationRequest;
using ArtsakhApp.Application.Conversations;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.SmsSender;
using ArtsakhApp.Application.TechnicalNotifications;
using ArtsakhApp.Application.TechnicalNotifications.Interfaces;
using ArtsakhApp.Application.VerificationCodes;
using ArtsakhApp.Application.VerificationStatusHistories;
using Microsoft.Extensions.DependencyInjection;

namespace ArtsakhApp.Application.DependencyInjection;
public static class NotificationAndVerificationServiceRegistration
{
    public static IServiceCollection AddNotificationAndVerificationServices(this IServiceCollection services)
    {
        // --- Notifications ---
        services.AddScoped<ITechnicalNotificationService, TechnicalNotificationService>();
        services.AddScoped<INotificationService, NotificationService>();

        // --- Verification ---
        services.AddScoped<IVerificationCodeService, VerificationCodeService>();
        services.AddScoped<IContactVerificationRequestService, ContactVerificationRequestService>();
        services.AddScoped<IVerificationStatusHistoryService, VerificationStatusHistoryService>();
        services.AddScoped<IVerificationManager, VerificationManager>();

        // --- Communication ---
        services.AddSingleton<ISmsSenderService, SmsSenderService>();
        services.AddTransient<IEmailSenderService, EmailSenderService>();

        // --- Conversation ---
        services.AddScoped<IConversationService, ConversationService>();

        return services;
    }
}
