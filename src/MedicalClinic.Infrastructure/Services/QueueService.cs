using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MedicalClinic.Infrastructure.Services;

public class QueueService : IQueueService
{
    private readonly MedicalClinicDbContext _context;
    private readonly ILogger<QueueService> _logger;

    public QueueService(MedicalClinicDbContext context, ILogger<QueueService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PatientQueue> AddToQueueAsync(Guid patientId, Guid? appointmentId = null, int priority = 0)
    {
        var maxQueueNumber = await _context.PatientQueues
            .Where(q => q.Status != QueueStatus.Completed && q.Status != QueueStatus.Skipped)
            .MaxAsync(q => (int?)q.QueueNumber) ?? 0;

        var queueEntry = new PatientQueue
        {
            PatientId = patientId,
            AppointmentId = appointmentId,
            QueueNumber = maxQueueNumber + 1,
            Status = QueueStatus.Waiting,
            Priority = priority
        };

        _context.PatientQueues.Add(queueEntry);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Patient {PatientId} added to queue with number {QueueNumber}", patientId, queueEntry.QueueNumber);
        return queueEntry;
    }

    public async Task<PatientQueue?> GetNextInQueueAsync(Guid doctorId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var queueEntry = await _context.PatientQueues
            .Include(q => q.Patient)
            .Include(q => q.Appointment)
            .Where(q => q.Status == QueueStatus.Waiting)
            .Where(q => q.Appointment != null && q.Appointment.DoctorId == doctorId)
            .Where(q => q.Appointment.AppointmentDateTime >= today && q.Appointment.AppointmentDateTime < tomorrow)
            .OrderByDescending(q => q.Priority)
            .ThenBy(q => q.QueueNumber)
            .FirstOrDefaultAsync();

        return queueEntry;
    }

    public async Task<PatientQueue> CallPatientAsync(Guid queueId, Guid receptionistId)
    {
        var queueEntry = await _context.PatientQueues
            .Include(q => q.Patient)
            .Include(q => q.Appointment)
            .FirstOrDefaultAsync(q => q.Id == queueId);

        if (queueEntry == null)
        {
            throw new InvalidOperationException("Queue entry not found");
        }

        queueEntry.Status = QueueStatus.Called;
        queueEntry.CalledAt = DateTime.UtcNow;
        queueEntry.ReceptionistId = receptionistId;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Patient {PatientId} called from queue {QueueId}", queueEntry.PatientId, queueId);
        return queueEntry;
    }

    public async Task<PatientQueue> CompleteQueueEntryAsync(Guid queueId)
    {
        var queueEntry = await _context.PatientQueues.FindAsync(queueId);
        if (queueEntry == null)
        {
            throw new InvalidOperationException("Queue entry not found");
        }

        queueEntry.Status = QueueStatus.Completed;
        queueEntry.CompletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Queue entry {QueueId} completed", queueId);
        return queueEntry;
    }

    public async Task<PatientQueue> SkipQueueEntryAsync(Guid queueId)
    {
        var queueEntry = await _context.PatientQueues.FindAsync(queueId);
        if (queueEntry == null)
        {
            throw new InvalidOperationException("Queue entry not found");
        }

        queueEntry.Status = QueueStatus.Skipped;
        queueEntry.CompletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        _logger.LogInformation("Queue entry {QueueId} skipped", queueId);
        return queueEntry;
    }

    public async Task<IReadOnlyList<PatientQueue>> GetQueueForDoctorAsync(Guid doctorId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        return await _context.PatientQueues
            .Include(q => q.Patient)
            .ThenInclude(p => p.User)
            .Include(q => q.Appointment)
            .Where(q => q.Appointment != null && q.Appointment.DoctorId == doctorId)
            .Where(q => q.Appointment.AppointmentDateTime >= today && q.Appointment.AppointmentDateTime < tomorrow)
            .Where(q => q.Status != QueueStatus.Completed && q.Status != QueueStatus.Skipped)
            .OrderByDescending(q => q.Priority)
            .ThenBy(q => q.QueueNumber)
            .ToListAsync();
    }

    public async Task<int> GetQueuePositionAsync(Guid patientId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var patientQueue = await _context.PatientQueues
            .Include(q => q.Appointment)
            .Where(q => q.PatientId == patientId)
            .Where(q => q.Appointment != null && q.Appointment.AppointmentDateTime >= today && q.Appointment.AppointmentDateTime < tomorrow)
            .Where(q => q.Status == QueueStatus.Waiting)
            .OrderByDescending(q => q.Priority)
            .ThenBy(q => q.QueueNumber)
            .FirstOrDefaultAsync();

        if (patientQueue == null) return -1;

        var position = await _context.PatientQueues
            .Include(q => q.Appointment)
            .Where(q => q.Appointment != null && q.Appointment.AppointmentDateTime >= today && q.Appointment.AppointmentDateTime < tomorrow)
            .Where(q => q.Status == QueueStatus.Waiting)
            .Where(q => q.Priority > patientQueue.Priority || (q.Priority == patientQueue.Priority && q.QueueNumber < patientQueue.QueueNumber))
            .CountAsync();

        return position + 1;
    }
}