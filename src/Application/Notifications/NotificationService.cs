using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.EmailSender;
using ArtsakhApp.Application.Notifications.Interfaces;
using ArtsakhApp.Application.People;

namespace ArtsakhApp.Application.Notifications;

public partial class NotificationService(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IEmailSenderService emailSenderService,
    IPersonService personService)
    : INotificationService;
