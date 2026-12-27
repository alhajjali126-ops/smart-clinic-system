using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Security.Claims;

namespace MedicalClinic.Core.Interfaces;

public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate);
    Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IOrderedQueryable<T>> orderBy);
    Task<IReadOnlyList<T>> GetAsync(Expression<Func<T, bool>> predicate, Func<IQueryable<T>, IOrderedQueryable<T>> orderBy, params Expression<Func<T, object>>[] includes);
    Task<T> AddAsync(T entity);
    Task AddRangeAsync(IEnumerable<T> entities);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
    Task<int> CountAsync(Expression<Func<T, bool>> predicate);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
}

public interface IUnitOfWork : IDisposable
{
    IGenericRepository<User> Users { get; }
    IGenericRepository<Patient> Patients { get; }
    IGenericRepository<Doctor> Doctors { get; }
    IGenericRepository<Receptionist> Receptionists { get; }
    IGenericRepository<Manager> Managers { get; }
    IGenericRepository<Insurance> Insurances { get; }
    IGenericRepository<DoctorSchedule> DoctorSchedules { get; }
    IGenericRepository<DoctorAvailability> DoctorAvailabilities { get; }
    IGenericRepository<Appointment> Appointments { get; }
    IGenericRepository<MedicalRecord> MedicalRecords { get; }
    IGenericRepository<Prescription> Prescriptions { get; }
    IGenericRepository<Payment> Payments { get; }
    IGenericRepository<PatientQueue> PatientQueues { get; }
    IGenericRepository<Notification> Notifications { get; }
    IGenericRepository<SystemSetting> SystemSettings { get; }
    IGenericRepository<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync();
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}

public interface IJwtService
{
    string GenerateToken(User user, IList<string> roles);
    string GenerateRefreshToken();
    ClaimsPrincipal GetPrincipalFromExpiredToken(string token);
    bool ValidateToken(string token);
}

public interface IPasswordService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
    Task SendAppointmentConfirmationAsync(string to, Appointment appointment);
    Task SendAppointmentReminderAsync(string to, Appointment appointment);
    Task SendPrescriptionReadyAsync(string to, Prescription prescription);
    Task SendLabResultAvailableAsync(string to, MedicalRecord record);
}

public interface INotificationService
{
    Task CreateNotificationAsync(Guid userId, NotificationType type, string title, string message, string? actionUrl = null, Guid? relatedEntityId = null, string? relatedEntityType = null);
    Task SendRealTimeNotificationAsync(Guid userId, NotificationType type, string title, string message);
    Task<IReadOnlyList<Notification>> GetUserNotificationsAsync(Guid userId, bool unreadOnly = false);
    Task MarkAsReadAsync(Guid notificationId);
    Task MarkAllAsReadAsync(Guid userId);
    Task DeleteNotificationAsync(Guid userId, Guid notificationId);
    Task DeleteAllNotificationsAsync(Guid userId);
}

public interface IQueueService
{
    Task<PatientQueue> AddToQueueAsync(Guid patientId, Guid? appointmentId = null, int priority = 0);
    Task<PatientQueue?> GetNextInQueueAsync(Guid doctorId);
    Task<PatientQueue> CallPatientAsync(Guid queueId, Guid receptionistId);
    Task<PatientQueue> CompleteQueueEntryAsync(Guid queueId);
    Task<PatientQueue> SkipQueueEntryAsync(Guid queueId);
    Task<IReadOnlyList<PatientQueue>> GetQueueForDoctorAsync(Guid doctorId);
    Task<int> GetQueuePositionAsync(Guid patientId);
}

public interface IAuditService
{
    Task LogAsync(Guid userId, string action, string? entityType = null, Guid? entityId = null, string? oldValues = null, string? newValues = null, string? ipAddress = null, string? userAgent = null);
    Task<IReadOnlyList<AuditLog>> GetAuditLogsAsync(Guid? userId = null, string? entityType = null, DateTime? fromDate = null, DateTime? toDate = null);
}