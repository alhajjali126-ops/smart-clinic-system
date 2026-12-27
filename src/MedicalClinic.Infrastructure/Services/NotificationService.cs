using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MedicalClinic.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly MedicalClinicDbContext _context;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(MedicalClinicDbContext context, ILogger<NotificationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task CreateNotificationAsync(Guid userId, NotificationType type, string title, string message, string? actionUrl = null, Guid? relatedEntityId = null, string? relatedEntityType = null)
    {
        var notification = new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            ActionUrl = actionUrl,
            RelatedEntityId = relatedEntityId,
            RelatedEntityType = relatedEntityType
        };

        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Notification created for user {UserId}: {Title}", userId, title);
    }

    public async Task SendRealTimeNotificationAsync(Guid userId, NotificationType type, string title, string message)
    {
        await CreateNotificationAsync(userId, type, title, message);
    }

    public async Task<IReadOnlyList<Notification>> GetUserNotificationsAsync(Guid userId, bool unreadOnly = false)
    {
        var query = _context.Notifications.Where(n => n.UserId == userId);
        
        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        return await query.OrderByDescending(n => n.CreatedAt).ToListAsync();
    }

    public async Task MarkAsReadAsync(Guid notificationId)
    {
        var notification = await _context.Notifications.FindAsync(notificationId);
        if (notification != null && !notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        var notifications = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteNotificationAsync(Guid userId, Guid notificationId)
    {
        var item = await _context.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);
        if (item == null) return;
        _context.Notifications.Remove(item);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAllNotificationsAsync(Guid userId)
    {
        var items = await _context.Notifications.Where(n => n.UserId == userId).ToListAsync();
        if (items.Count == 0) return;
        _context.Notifications.RemoveRange(items);
        await _context.SaveChangesAsync();
    }
}