using ArtsakhApp.Application.TechnicalNotifications.Models;

namespace ArtsakhApp.Application.TechnicalNotifications;

public interface ITechnicalNotificationService
{
    Task<bool> Create();
    Task<bool> Delete(Guid id);
    Task<TechicalNotificationResposne> GetAll();
    Task<TechicalNotificationResposne> GetById(Guid id);
}
