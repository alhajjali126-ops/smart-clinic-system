using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using MedicalClinic.Api.DTOs;
using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace MedicalClinic.Api.Services;

public class AppointmentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly IQueueService _queueService;
    private readonly IAuditService _auditService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<AppointmentService> _logger;

    public AppointmentService(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        IQueueService queueService,
        IAuditService auditService,
        IHubContext<NotificationHub> hubContext,
        ILogger<AppointmentService> logger)
    {
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _queueService = queueService;
        _auditService = auditService;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentDto createDto, Guid userId)
    {
        var patient = (await _unitOfWork.Patients.GetAsync(p => p.Id == createDto.PatientId, q => q.OrderBy(p => p.CreatedAt), p => p.User)).FirstOrDefault();
        if (patient == null)
            throw new KeyNotFoundException("Patient not found");

        var doctor = (await _unitOfWork.Doctors.GetAsync(d => d.Id == createDto.DoctorId, q => q.OrderBy(d => d.CreatedAt), d => d.User)).FirstOrDefault();
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        if (!doctor.IsAvailable)
            throw new InvalidOperationException("Doctor is not available");

        var conflictingAppointments = await _unitOfWork.Appointments.GetAsync(
            a => a.DoctorId == createDto.DoctorId &&
                 (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.InProgress) &&
                 a.AppointmentDateTime < createDto.AppointmentDateTime.AddMinutes(createDto.DurationMinutes) &&
                 a.AppointmentDateTime.AddMinutes(a.DurationMinutes) > createDto.AppointmentDateTime);

        if (conflictingAppointments.Any())
            throw new InvalidOperationException("Time slot is already booked");

        var appointment = new Appointment
        {
            PatientId = createDto.PatientId,
            DoctorId = createDto.DoctorId,
            ReceptionistId = createDto.ReceptionistId,
            AppointmentDateTime = createDto.AppointmentDateTime,
            DurationMinutes = createDto.DurationMinutes,
            Type = createDto.Type,
            Status = AppointmentStatus.Scheduled,
            ChiefComplaint = createDto.ChiefComplaint,
            Notes = createDto.Notes,
            Fee = doctor.ConsultationFee,
            PaidByInsuranceId = createDto.InsuranceId
        };

        await _unitOfWork.Appointments.AddAsync(appointment);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "CreateAppointment", "Appointment", appointment.Id, null, $"Created appointment for patient {patient.UserId} with doctor {doctor.UserId}");

        await _notificationService.CreateNotificationAsync(
            patient.UserId,
            NotificationType.AppointmentConfirmation,
            "تم حجز موعدك",
            $"تم حجز موعدك مع د. {doctor.User.FirstName} {doctor.User.LastName} بتاريخ {Fmt(appointment.AppointmentDateTime)}",
            $"/appointments/{appointment.Id}",
            appointment.Id,
            "Appointment"
        );

        if (doctor.UserId != Guid.Empty)
        {
            await _notificationService.CreateNotificationAsync(
                doctor.UserId,
                NotificationType.AppointmentConfirmation,
                "موعد جديد",
                $"تم حجز موعد جديد مع المريض {patient.User.FirstName} {patient.User.LastName} بتاريخ {Fmt(appointment.AppointmentDateTime)}",
                $"/appointments/{appointment.Id}",
                appointment.Id,
                "Appointment"
            );
        }

        await _hubContext.SendNotificationToUser(patient.UserId, new { Title = "تم حجز موعدك", Message = $"تم حجز موعدك بتاريخ {Fmt(appointment.AppointmentDateTime)}" });
        await _hubContext.SendAppointmentUpdate(doctor.UserId, new { Action = "Created", AppointmentId = appointment.Id });

        return MapToAppointmentDto(appointment);
    }

    public async Task<AppointmentDto?> GetAppointmentByIdAsync(Guid id)
    {
        var appointments = await _unitOfWork.Appointments.GetAsync(
            a => a.Id == id,
            q => q.OrderBy(a => a.AppointmentDateTime),
            a => a.Patient, a => a.Patient.User, a => a.Doctor, a => a.Doctor.User, a => a.Receptionist, a => a.Receptionist.User, a => a.PaidByInsurance);

        var appointment = appointments.FirstOrDefault();
        return appointment != null ? MapToAppointmentDto(appointment) : null;
    }

    public async Task<PagedResultDto<AppointmentDto>> GetAppointmentsAsync(
        Guid? patientId = null,
        Guid? doctorId = null,
        AppointmentStatus? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        var query = (await _unitOfWork.Appointments.GetAsync(a => true, q => q.OrderByDescending(a => a.AppointmentDateTime), a => a.Patient, a => a.Patient.User, a => a.Doctor, a => a.Doctor.User, a => a.Receptionist, a => a.Receptionist.User, a => a.PaidByInsurance)).AsQueryable();

        if (patientId.HasValue)
            query = query.Where(a => a.PatientId == patientId.Value);

        if (doctorId.HasValue)
            query = query.Where(a => a.DoctorId == doctorId.Value);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        if (fromDate.HasValue)
            query = query.Where(a => a.AppointmentDateTime >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.AppointmentDateTime <= toDate.Value);

        var totalCount = query.Count();
        var appointments = query
            .OrderByDescending(a => a.AppointmentDateTime)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResultDto<AppointmentDto>
        {
            Items = appointments.Select(MapToAppointmentDto).ToList(),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<AppointmentDto> UpdateAppointmentAsync(Guid id, UpdateAppointmentDto updateDto, Guid userId)
    {
        var appointment = await LoadAppointmentAsync(id);
        if (appointment == null)
            throw new KeyNotFoundException("Appointment not found");

        var oldStatus = appointment.Status;
        var oldDateTime = appointment.AppointmentDateTime;

        if (updateDto.AppointmentDateTime.HasValue)
        {
            var conflictingAppointments = await _unitOfWork.Appointments.GetAsync(
                a => a.DoctorId == appointment.DoctorId &&
                     a.Id != id &&
                     (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.InProgress) &&
                     a.AppointmentDateTime < updateDto.AppointmentDateTime.Value.AddMinutes(appointment.DurationMinutes) &&
                     a.AppointmentDateTime.AddMinutes(a.DurationMinutes) > updateDto.AppointmentDateTime.Value);

            if (conflictingAppointments.Any())
                throw new InvalidOperationException("Time slot is already booked");

            appointment.AppointmentDateTime = updateDto.AppointmentDateTime.Value;
        }

        if (updateDto.DurationMinutes.HasValue) appointment.DurationMinutes = updateDto.DurationMinutes.Value;
        if (updateDto.Type.HasValue) appointment.Type = updateDto.Type.Value;
        if (updateDto.Status.HasValue) appointment.Status = updateDto.Status.Value;
        if (updateDto.ChiefComplaint != null) appointment.ChiefComplaint = updateDto.ChiefComplaint;
        if (updateDto.Notes != null) appointment.Notes = updateDto.Notes;
        if (updateDto.InsuranceId.HasValue) appointment.PaidByInsuranceId = updateDto.InsuranceId.Value;

        if (updateDto.Status == AppointmentStatus.Cancelled)
        {
            appointment.CancelledAt = DateTime.UtcNow;
            appointment.CancellationReason = updateDto.CancellationReason;
        }
        else if (updateDto.Status == AppointmentStatus.Confirmed)
        {
            appointment.ConfirmedAt = DateTime.UtcNow;
        }
        else if (updateDto.Status == AppointmentStatus.InProgress)
        {
            appointment.StartedAt = DateTime.UtcNow;
        }
        else if (updateDto.Status == AppointmentStatus.Completed)
        {
            appointment.CompletedAt = DateTime.UtcNow;
        }

        await _unitOfWork.Appointments.UpdateAsync(appointment);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "UpdateAppointment", "Appointment", id, $"Status: {oldStatus}, DateTime: {oldDateTime}", $"Status: {appointment.Status}, DateTime: {appointment.AppointmentDateTime}");

        if (oldStatus != appointment.Status)
        {
            var notificationType = appointment.Status switch
            {
                AppointmentStatus.Confirmed => NotificationType.AppointmentConfirmation,
                AppointmentStatus.Cancelled => NotificationType.AppointmentCancellation,
                _ => NotificationType.AppointmentConfirmation
            };

            await _notificationService.CreateNotificationAsync(
                appointment.Patient.UserId,
                notificationType,
                $"حالة الموعد: {StatusAr(appointment.Status)}",
                $"موعدك مع د. {appointment.Doctor.User.FirstName} {appointment.Doctor.User.LastName} أصبح: {StatusAr(appointment.Status)}",
                $"/appointments/{appointment.Id}",
                appointment.Id,
                "Appointment"
            );

            await _hubContext.SendNotificationToUser(appointment.Patient.UserId, new { Title = $"حالة الموعد: {StatusAr(appointment.Status)}", Message = $"موعدك أصبح: {StatusAr(appointment.Status)}" });
        }

        await _hubContext.SendAppointmentUpdate(appointment.Doctor.UserId, new { Action = "Updated", AppointmentId = appointment.Id, Status = appointment.Status });

        return MapToAppointmentDto(appointment);
    }

    public async Task DeleteAppointmentAsync(Guid id, Guid userId)
    {
        var appointment = await LoadAppointmentAsync(id);
        if (appointment == null)
            throw new KeyNotFoundException("Appointment not found");

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancelledAt = DateTime.UtcNow;
        appointment.CancellationReason = "Deleted by user";

        await _unitOfWork.Appointments.UpdateAsync(appointment);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "DeleteAppointment", "Appointment", id, null, "Appointment cancelled and deleted");

        await _notificationService.CreateNotificationAsync(
            appointment.Patient.UserId,
            NotificationType.AppointmentCancellation,
            "تم إلغاء الموعد",
            $"تم إلغاء موعدك مع د. {appointment.Doctor.User.FirstName} {appointment.Doctor.User.LastName}",
            null,
            appointment.Id,
            "Appointment"
        );
    }

    public async Task<List<TimeSlotDto>> GetAvailableTimeSlotsAsync(Guid doctorId, DateTime date)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        var dayOfWeek = date.DayOfWeek;
        var schedule = await _unitOfWork.DoctorSchedules.GetAsync(
            s => s.DoctorId == doctorId && s.DayOfWeek == dayOfWeek && s.IsActive);

        var scheduleEntity = schedule.FirstOrDefault();
        if (scheduleEntity == null)
            return new List<TimeSlotDto>();

        var availabilities = await _unitOfWork.DoctorAvailabilities.GetAsync(
            a => a.DoctorId == doctorId && a.Date.Date == date.Date);

        var appointments = await _unitOfWork.Appointments.GetAsync(
            a => a.DoctorId == doctorId &&
                 a.AppointmentDateTime.Date == date.Date &&
                 (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.InProgress));

        var timeSlots = new List<TimeSlotDto>();
        var currentTime = scheduleEntity.StartTime;
        
        while (currentTime.Add(TimeSpan.FromMinutes(scheduleEntity.SlotDurationMinutes)) <= scheduleEntity.EndTime)
        {
            var slotStart = date.Date.Add(currentTime);
            var slotEnd = slotStart.AddMinutes(scheduleEntity.SlotDurationMinutes);
            
            var isBooked = appointments.Any(a => 
                a.AppointmentDateTime < slotEnd && 
                a.AppointmentDateTime.AddMinutes(a.DurationMinutes) > slotStart);

            var isAvailableOverride = availabilities.FirstOrDefault(a => 
                a.StartTime <= currentTime && a.EndTime > currentTime);

            var available = !isBooked && (isAvailableOverride == null || isAvailableOverride.IsAvailable);

            timeSlots.Add(new TimeSlotDto
            {
                StartTime = slotStart,
                EndTime = slotEnd,
                IsAvailable = available,
                IsBooked = isBooked
            });

            currentTime = currentTime.Add(TimeSpan.FromMinutes(scheduleEntity.SlotDurationMinutes));
        }

        var firstAvailable = timeSlots.FirstOrDefault(ts => ts.IsAvailable && !ts.IsBooked)?.StartTime;
        foreach (var slot in timeSlots)
        {
            slot.NextAvailableSlot = timeSlots.SkipWhile(ts => ts.StartTime <= slot.StartTime).FirstOrDefault(ts => ts.IsAvailable && !ts.IsBooked)?.StartTime ?? firstAvailable;
        }

        return timeSlots;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(Guid? doctorId = null)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var appointmentsQuery = _unitOfWork.Appointments.GetAllAsync().Result.AsQueryable();
        if (doctorId.HasValue)
            appointmentsQuery = appointmentsQuery.Where(a => a.DoctorId == doctorId.Value);

        var todayAppointments = appointmentsQuery
            .Where(a => a.AppointmentDateTime >= today && a.AppointmentDateTime < tomorrow)
            .ToList();

        var pendingAppointments = appointmentsQuery
            .Where(a => a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed)
            .Count();

        var completedToday = todayAppointments.Count(a => a.Status == AppointmentStatus.Completed);
        var revenueToday = todayAppointments.Where(a => a.Status == AppointmentStatus.Completed).Sum(a => a.Fee);

        var queueLength = 0;
        if (doctorId.HasValue)
        {
            var queue = await _unitOfWork.PatientQueues.GetAsync(
                q => q.Appointment != null && q.Appointment.DoctorId == doctorId.Value &&
                     q.Status == QueueStatus.Waiting);
            queueLength = queue.Count;
        }

        var appointmentsByStatus = appointmentsQuery
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToDictionary(x => x.Status, x => x.Count);

        var appointmentsByDoctor = new Dictionary<string, int>();
        if (!doctorId.HasValue)
        {
            var doctorStats = (await _unitOfWork.Appointments.GetAsync(
                    a => a.AppointmentDateTime >= today && a.AppointmentDateTime < tomorrow,
                    q => q.OrderBy(a => a.AppointmentDateTime),
                    a => a.Doctor, a => a.Doctor.User))
                .GroupBy(a => a.Doctor.User.FirstName + " " + a.Doctor.User.LastName)
                .Select(g => new { Doctor = g.Key, Count = g.Count() })
                .ToDictionary(x => x.Doctor, x => x.Count);
            appointmentsByDoctor = doctorStats;
        }

        return new DashboardStatsDto
        {
            TotalPatients = await _unitOfWork.Patients.CountAsync(p => true),
            TotalDoctors = await _unitOfWork.Doctors.CountAsync(d => true),
            TotalAppointmentsToday = todayAppointments.Count,
            PendingAppointments = pendingAppointments,
            CompletedAppointmentsToday = completedToday,
            TotalRevenueToday = revenueToday,
            QueueLength = queueLength,
            AppointmentsByStatus = appointmentsByStatus,
            AppointmentsByDoctor = appointmentsByDoctor
        };
    }

    private async Task<Appointment?> LoadAppointmentAsync(Guid id)
    {
        var list = await _unitOfWork.Appointments.GetAsync(
            a => a.Id == id,
            q => q.OrderBy(a => a.AppointmentDateTime),
            a => a.Patient, a => a.Patient.User, a => a.Doctor, a => a.Doctor.User,
            a => a.Receptionist, a => a.Receptionist.User, a => a.PaidByInsurance);
        return list.FirstOrDefault();
    }

    private static string Fmt(DateTime d) => d.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static string StatusAr(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Scheduled => "قيد المراجعة",
        AppointmentStatus.Confirmed => "مؤكد",
        AppointmentStatus.InProgress => "جارٍ الكشف",
        AppointmentStatus.Completed => "مكتمل",
        AppointmentStatus.Cancelled => "ملغى",
        AppointmentStatus.NoShow => "لم يحضر",
        _ => s.ToString()
    };

    private AppointmentDto MapToAppointmentDto(Appointment appointment)
    {
        return new AppointmentDto
        {
            Id = appointment.Id,
            PatientId = appointment.PatientId,
            PatientName = appointment.Patient?.User?.FullName ?? "Unknown",
            PatientNumber = appointment.Patient?.PatientNumber ?? "Unknown",
            DoctorId = appointment.DoctorId,
            DoctorName = appointment.Doctor?.User?.FullName ?? "Unknown",
            DoctorSpecialization = appointment.Doctor?.Specialization ?? "Unknown",
            ReceptionistId = appointment.ReceptionistId,
            ReceptionistName = appointment.Receptionist?.User?.FullName,
            AppointmentDateTime = appointment.AppointmentDateTime,
            DurationMinutes = appointment.DurationMinutes,
            Type = appointment.Type,
            Status = appointment.Status,
            ChiefComplaint = appointment.ChiefComplaint,
            Notes = appointment.Notes,
            Fee = appointment.Fee,
            PaidByInsuranceId = appointment.PaidByInsuranceId,
            InsuranceName = appointment.PaidByInsurance?.Name,
            ConfirmedAt = appointment.ConfirmedAt,
            StartedAt = appointment.StartedAt,
            CompletedAt = appointment.CompletedAt,
            CancelledAt = appointment.CancelledAt,
            CancellationReason = appointment.CancellationReason
        };
    }
}
