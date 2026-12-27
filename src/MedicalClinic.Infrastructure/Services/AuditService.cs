using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace MedicalClinic.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly MedicalClinicDbContext _context;
    private readonly ILogger<AuditService> _logger;

    public AuditService(MedicalClinicDbContext context, ILogger<AuditService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogAsync(Guid userId, string action, string? entityType = null, Guid? entityId = null, string? oldValues = null, string? newValues = null, string? ipAddress = null, string? userAgent = null)
    {
        var auditLog = new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues,
            NewValues = newValues,
            IpAddress = ipAddress,
            UserAgent = userAgent
        };

        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Audit log created: {Action} by user {UserId}", action, userId);
    }

    public async Task LogEntityChangeAsync<T>(Guid userId, string action, T oldEntity, T newEntity, string? ipAddress = null, string? userAgent = null) where T : class
    {
        var entityType = typeof(T).Name;
        var entityIdProperty = typeof(T).GetProperty("Id");
        var entityId = entityIdProperty?.GetValue(newEntity ?? oldEntity) as Guid?;

        var oldValues = oldEntity != null ? JsonSerializer.Serialize(oldEntity) : null;
        var newValues = newEntity != null ? JsonSerializer.Serialize(newEntity) : null;

        await LogAsync(userId, action, entityType, entityId, oldValues, newValues, ipAddress, userAgent);
    }

    public async Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(Guid? userId = null, string? entityType = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _context.AuditLogs.AsQueryable();

        if (userId.HasValue)
        {
            query = query.Where(a => a.UserId == userId.Value);
        }

        if (!string.IsNullOrEmpty(entityType))
        {
            query = query.Where(a => a.EntityType == entityType);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(a => a.CreatedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(a => a.CreatedAt <= toDate.Value);
        }

        return await query.OrderByDescending(a => a.CreatedAt).ToListAsync();
    }
}