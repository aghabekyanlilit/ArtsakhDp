using ArtsakhApp.Application._Common.Exceptions;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.TechnicalNotifications.Interfaces;
using ArtsakhApp.Domain.Entities.Chatting;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Logging;

namespace ArtsakhApp.Application.TechnicalNotifications;

public partial class TechnicalNotificationService(
    IApplicationDbContext context,
    IEmailSenderService emailSenderService,
    ILogger<TechnicalNotificationService> logger
) : ITechnicalNotificationService;
