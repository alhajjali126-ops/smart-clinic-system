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

namespace MedicalClinic.Api.Services;

public class DoctorService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;
    private readonly ILogger<DoctorService> _logger;

    public DoctorService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IAuditService auditService,
        ILogger<DoctorService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<DoctorDto> CreateDoctorAsync(CreateDoctorDto createDto, Guid userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(createDto.UserId);
        if (user == null)
            throw new KeyNotFoundException("User not found");

        if (user.Role != UserRole.Doctor)
            throw new InvalidOperationException("User must have Doctor role");

        var existingDoctor = await _unitOfWork.Doctors.GetAsync(d => d.UserId == createDto.UserId);
        if (existingDoctor.Any())
            throw new InvalidOperationException("Doctor profile already exists for this user");

        var licenseExists = await _unitOfWork.Doctors.ExistsAsync(d => d.LicenseNumber == createDto.LicenseNumber);
        if (licenseExists)
            throw new InvalidOperationException("License number already exists");

        var doctor = _mapper.Map<Doctor>(createDto);
        doctor.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.Doctors.AddAsync(doctor);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "CreateDoctor", "Doctor", doctor.Id, null, $"Created doctor {doctor.LicenseNumber}");

        return _mapper.Map<DoctorDto>(doctor);
    }

    public async Task<DoctorDto?> GetDoctorByIdAsync(Guid id)
    {
        var doctors = await _unitOfWork.Doctors.GetAsync(
            d => d.Id == id,
            q => q.OrderBy(d => d.CreatedAt),
            d => d.User, d => d.Schedules);

        var doctor = doctors.FirstOrDefault();
        return doctor != null ? _mapper.Map<DoctorDto>(doctor) : null;
    }

    public async Task<DoctorDto?> GetDoctorByUserIdAsync(Guid userId)
    {
        var doctors = await _unitOfWork.Doctors.GetAsync(
            d => d.UserId == userId,
            q => q.OrderBy(d => d.CreatedAt),
            d => d.User, d => d.Schedules);

        var doctor = doctors.FirstOrDefault();
        return doctor != null ? _mapper.Map<DoctorDto>(doctor) : null;
    }

    public async Task<PagedResultDto<DoctorDto>> GetDoctorsAsync(
        string? specialization = null,
        bool? isAvailable = null,
        string? search = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        var query = (await _unitOfWork.Doctors.GetAsync(d => true, q => q.OrderByDescending(d => d.CreatedAt), d => d.User, d => d.Schedules)).AsQueryable();

        if (!string.IsNullOrEmpty(specialization))
            query = query.Where(d => d.Specialization.Contains(specialization));

        if (isAvailable.HasValue)
            query = query.Where(d => d.IsAvailable == isAvailable.Value);

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(d => 
                d.User.FirstName.Contains(search) ||
                d.User.LastName.Contains(search) ||
                d.LicenseNumber.Contains(search) ||
                d.Specialization.Contains(search));
        }

        var totalCount = query.Count();
        var doctors = query
            .OrderByDescending(d => d.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResultDto<DoctorDto>
        {
            Items = _mapper.Map<List<DoctorDto>>(doctors),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<DoctorDto> UpdateDoctorAsync(Guid id, UpdateDoctorDto updateDto, Guid userId)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(id);
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        if (updateDto.Specialization != null) doctor.Specialization = updateDto.Specialization;
        if (updateDto.SubSpecialization != null) doctor.SubSpecialization = updateDto.SubSpecialization;
        if (updateDto.YearsOfExperience.HasValue) doctor.YearsOfExperience = updateDto.YearsOfExperience.Value;
        if (updateDto.Bio != null) doctor.Bio = updateDto.Bio;
        if (updateDto.Education != null) doctor.Education = updateDto.Education;
        if (updateDto.Certifications != null) doctor.Certifications = updateDto.Certifications;
        if (updateDto.Languages != null) doctor.Languages = updateDto.Languages;
        if (updateDto.ConsultationFee.HasValue) doctor.ConsultationFee = updateDto.ConsultationFee.Value;
        if (updateDto.FollowUpFee.HasValue) doctor.FollowUpFee = updateDto.FollowUpFee.Value;
        if (updateDto.IsAvailable.HasValue) doctor.IsAvailable = updateDto.IsAvailable.Value;

        await _unitOfWork.Doctors.UpdateAsync(doctor);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "UpdateDoctor", "Doctor", id, null, "Doctor profile updated");

        return _mapper.Map<DoctorDto>(doctor);
    }

    public async Task DeleteDoctorAsync(Guid id, Guid userId)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(id);
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        await _unitOfWork.Doctors.DeleteAsync(doctor);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "DeleteDoctor", "Doctor", id, null, "Doctor deleted");
    }

    public async Task<DoctorScheduleDto> AddScheduleAsync(CreateDoctorScheduleDto createDto, Guid userId)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(createDto.DoctorId);
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        var existingSchedule = await _unitOfWork.DoctorSchedules.GetAsync(
            s => s.DoctorId == createDto.DoctorId && s.DayOfWeek == createDto.DayOfWeek);

        if (existingSchedule.Any())
            throw new InvalidOperationException("Schedule already exists for this day");

        var schedule = _mapper.Map<DoctorSchedule>(createDto);
        schedule.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.DoctorSchedules.AddAsync(schedule);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "AddDoctorSchedule", "DoctorSchedule", schedule.Id, null, $"Added schedule for doctor {doctor.UserId} on {createDto.DayOfWeek}");

        return _mapper.Map<DoctorScheduleDto>(schedule);
    }

    public async Task<DoctorScheduleDto> UpdateScheduleAsync(Guid id, CreateDoctorScheduleDto updateDto, Guid userId)
    {
        var schedule = await _unitOfWork.DoctorSchedules.GetByIdAsync(id);
        if (schedule == null)
            throw new KeyNotFoundException("Schedule not found");

        schedule.DayOfWeek = updateDto.DayOfWeek;
        schedule.StartTime = updateDto.StartTime;
        schedule.EndTime = updateDto.EndTime;
        schedule.SlotDurationMinutes = updateDto.SlotDurationMinutes;
        schedule.MaxAppointmentsPerSlot = updateDto.MaxAppointmentsPerSlot;

        await _unitOfWork.DoctorSchedules.UpdateAsync(schedule);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "UpdateDoctorSchedule", "DoctorSchedule", id, null, "Doctor schedule updated");

        return _mapper.Map<DoctorScheduleDto>(schedule);
    }

    public async Task DeleteScheduleAsync(Guid id, Guid userId)
    {
        var schedule = await _unitOfWork.DoctorSchedules.GetByIdAsync(id);
        if (schedule == null)
            throw new KeyNotFoundException("Schedule not found");

        await _unitOfWork.DoctorSchedules.DeleteAsync(schedule);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "DeleteDoctorSchedule", "DoctorSchedule", id, null, "Doctor schedule deleted");
    }

    public async Task<DoctorAvailabilityDto> AddAvailabilityAsync(CreateDoctorAvailabilityDto createDto, Guid userId)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(createDto.DoctorId);
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        var availability = _mapper.Map<DoctorAvailability>(createDto);
        availability.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.DoctorAvailabilities.AddAsync(availability);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "AddDoctorAvailability", "DoctorAvailability", availability.Id, null, $"Added availability for doctor {doctor.UserId} on {createDto.Date:yyyy-MM-dd}");

        return _mapper.Map<DoctorAvailabilityDto>(availability);
    }

    public async Task DeleteAvailabilityAsync(Guid id, Guid userId)
    {
        var availability = await _unitOfWork.DoctorAvailabilities.GetByIdAsync(id);
        if (availability == null)
            throw new KeyNotFoundException("Availability not found");

        await _unitOfWork.DoctorAvailabilities.DeleteAsync(availability);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "DeleteDoctorAvailability", "DoctorAvailability", id, null, "Doctor availability deleted");
    }

    public async Task<List<AppointmentDto>> GetDoctorAppointmentsAsync(Guid doctorId, DateTime? fromDate = null, DateTime? toDate = null, AppointmentStatus? status = null)
    {
        var appointments = await _unitOfWork.Appointments.GetAsync(
            a => a.DoctorId == doctorId &&
                 (!fromDate.HasValue || a.AppointmentDateTime >= fromDate.Value) &&
                 (!toDate.HasValue || a.AppointmentDateTime <= toDate.Value) &&
                 (!status.HasValue || a.Status == status.Value),
            q => q.OrderBy(a => a.AppointmentDateTime),
            a => a.Patient, a => a.Patient.User, a => a.Doctor, a => a.Doctor.User, a => a.Receptionist, a => a.Receptionist.User, a => a.PaidByInsurance);

        return appointments.Select(MapToAppointmentDto).ToList();
    }

    public async Task<DashboardStatsDto> GetDoctorDashboardStatsAsync(Guid doctorId)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var todayAppointments = _unitOfWork.Appointments.GetAllAsync().Result
            .Where(a => a.DoctorId == doctorId && a.AppointmentDateTime >= today && a.AppointmentDateTime < tomorrow)
            .ToList();

        var pendingAppointments = _unitOfWork.Appointments.GetAllAsync().Result
            .Where(a => a.DoctorId == doctorId && (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed))
            .Count();

        var completedToday = todayAppointments.Count(a => a.Status == AppointmentStatus.Completed);
        var revenueToday = todayAppointments.Where(a => a.Status == AppointmentStatus.Completed).Sum(a => a.Fee);

        var queue = await _unitOfWork.PatientQueues.GetAsync(
            q => q.Appointment != null && q.Appointment.DoctorId == doctorId && q.Status == QueueStatus.Waiting);

        var appointmentsByStatus = _unitOfWork.Appointments.GetAllAsync().Result
            .Where(a => a.DoctorId == doctorId)
            .GroupBy(a => a.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToDictionary(x => x.Status, x => x.Count);

        return new DashboardStatsDto
        {
            TotalAppointmentsToday = todayAppointments.Count,
            PendingAppointments = pendingAppointments,
            CompletedAppointmentsToday = completedToday,
            TotalRevenueToday = revenueToday,
            QueueLength = queue.Count,
            AppointmentsByStatus = appointmentsByStatus
        };
    }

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
