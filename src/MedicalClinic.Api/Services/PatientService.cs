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

public class PatientService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;
    private readonly ILogger<PatientService> _logger;

    public PatientService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IAuditService auditService,
        ILogger<PatientService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<PatientDto> CreatePatientAsync(CreatePatientDto createDto, Guid userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(createDto.UserId);
        if (user == null)
            throw new KeyNotFoundException("User not found");

        if (user.Role != UserRole.Patient)
            throw new InvalidOperationException("User must have Patient role");

        var existingPatient = await _unitOfWork.Patients.GetAsync(p => p.UserId == createDto.UserId);
        if (existingPatient.Any())
            throw new InvalidOperationException("Patient profile already exists for this user");

        var patientNumberExists = await _unitOfWork.Patients.ExistsAsync(p => p.PatientNumber == createDto.PatientNumber);
        if (patientNumberExists)
            throw new InvalidOperationException("Patient number already exists");

        var patient = _mapper.Map<Patient>(createDto);
        patient.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.Patients.AddAsync(patient);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "CreatePatient", "Patient", patient.Id, null, $"Created patient {patient.PatientNumber}");

        return _mapper.Map<PatientDto>(patient);
    }

    public async Task<PatientDto?> GetPatientByIdAsync(Guid id)
    {
        var patients = await _unitOfWork.Patients.GetAsync(
            p => p.Id == id,
            q => q.OrderBy(p => p.CreatedAt),
            p => p.User, p => p.PrimaryInsurance, p => p.SecondaryInsurance);

        var patient = patients.FirstOrDefault();
        return patient != null ? _mapper.Map<PatientDto>(patient) : null;
    }

    public async Task<PatientDto?> GetPatientByUserIdAsync(Guid userId)
    {
        var patients = await _unitOfWork.Patients.GetAsync(
            p => p.UserId == userId,
            q => q.OrderBy(p => p.CreatedAt),
            p => p.User, p => p.PrimaryInsurance, p => p.SecondaryInsurance);

        var patient = patients.FirstOrDefault();
        return patient != null ? _mapper.Map<PatientDto>(patient) : null;
    }

    public async Task<PagedResultDto<PatientDto>> GetPatientsAsync(
        string? search = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        var query = (await _unitOfWork.Patients.GetAsync(p => true, q => q.OrderByDescending(p => p.CreatedAt), p => p.User)).AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(p => 
                p.User.FirstName.Contains(search) ||
                p.User.LastName.Contains(search) ||
                p.PatientNumber.Contains(search) ||
                p.User.Email.Contains(search));
        }

        var totalCount = query.Count();
        var patients = query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedResultDto<PatientDto>
        {
            Items = _mapper.Map<List<PatientDto>>(patients),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<PatientDto> UpdatePatientAsync(Guid id, UpdatePatientDto updateDto, Guid userId)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(id);
        if (patient == null)
            throw new KeyNotFoundException("Patient not found");

        if (updateDto.BloodType != null) patient.BloodType = updateDto.BloodType;
        if (updateDto.Allergies != null) patient.Allergies = updateDto.Allergies;
        if (updateDto.ChronicConditions != null) patient.ChronicConditions = updateDto.ChronicConditions;
        if (updateDto.CurrentMedications != null) patient.CurrentMedications = updateDto.CurrentMedications;
        if (updateDto.EmergencyContactName != null) patient.EmergencyContactName = updateDto.EmergencyContactName;
        if (updateDto.EmergencyContactPhone != null) patient.EmergencyContactPhone = updateDto.EmergencyContactPhone;
        if (updateDto.EmergencyContactRelation != null) patient.EmergencyContactRelation = updateDto.EmergencyContactRelation;
        if (updateDto.PrimaryInsuranceId.HasValue) patient.PrimaryInsuranceId = updateDto.PrimaryInsuranceId.Value;
        if (updateDto.SecondaryInsuranceId.HasValue) patient.SecondaryInsuranceId = updateDto.SecondaryInsuranceId.Value;

        await _unitOfWork.Patients.UpdateAsync(patient);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "UpdatePatient", "Patient", id, null, "Patient profile updated");

        return _mapper.Map<PatientDto>(patient);
    }

    public async Task DeletePatientAsync(Guid id, Guid userId)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(id);
        if (patient == null)
            throw new KeyNotFoundException("Patient not found");

        await _unitOfWork.Patients.DeleteAsync(patient);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "DeletePatient", "Patient", id, null, "Patient deleted");
    }

    public async Task<List<AppointmentDto>> GetPatientAppointmentsAsync(Guid patientId, AppointmentStatus? status = null)
    {
        var query = _unitOfWork.Appointments.GetAllAsync().Result
            .Where(a => a.PatientId == patientId);

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        var appointments = query
            .OrderByDescending(a => a.AppointmentDateTime)
            .ToList();

        return appointments.Select(MapToAppointmentDto).ToList();
    }

    public async Task<List<MedicalRecordDto>> GetPatientMedicalRecordsAsync(Guid patientId, MedicalRecordType? type = null)
    {
        var query = _unitOfWork.MedicalRecords.GetAllAsync().Result
            .Where(m => m.PatientId == patientId);

        if (type.HasValue)
            query = query.Where(m => m.Type == type.Value);

        var records = query
            .OrderByDescending(m => m.CreatedAt)
            .ToList();

        return records.Select(MapToMedicalRecordDto).ToList();
    }

    public async Task<List<PrescriptionDto>> GetPatientPrescriptionsAsync(Guid patientId, bool activeOnly = false)
    {
        var query = _unitOfWork.Prescriptions.GetAllAsync().Result
            .Where(p => p.PatientId == patientId);

        if (activeOnly)
            query = query.Where(p => p.IsActive && !p.IsFulfilled);

        var prescriptions = query
            .OrderByDescending(p => p.PrescribedDate)
            .ToList();

        return prescriptions.Select(MapToPrescriptionDto).ToList();
    }

    public async Task<List<PaymentDto>> GetPatientPaymentsAsync(Guid patientId, PaymentStatus? status = null)
    {
        var query = _unitOfWork.Payments.GetAllAsync().Result
            .Where(p => p.PatientId == patientId);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var payments = query
            .OrderByDescending(p => p.CreatedAt)
            .ToList();

        return payments.Select(MapToPaymentDto).ToList();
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

    private MedicalRecordDto MapToMedicalRecordDto(MedicalRecord record)
    {
        return new MedicalRecordDto
        {
            Id = record.Id,
            PatientId = record.PatientId,
            PatientName = record.Patient?.User?.FullName ?? "Unknown",
            DoctorId = record.DoctorId,
            DoctorName = record.Doctor?.User?.FullName ?? "Unknown",
            AppointmentId = record.AppointmentId,
            Type = record.Type,
            Title = record.Title,
            Description = record.Description,
            Diagnosis = record.Diagnosis,
            TreatmentPlan = record.TreatmentPlan,
            Attachments = record.Attachments,
            IsConfidential = record.IsConfidential,
            CreatedAt = record.CreatedAt
        };
    }

    private PrescriptionDto MapToPrescriptionDto(Prescription prescription)
    {
        return new PrescriptionDto
        {
            Id = prescription.Id,
            PatientId = prescription.PatientId,
            PatientName = prescription.Patient?.User?.FullName ?? "Unknown",
            DoctorId = prescription.DoctorId,
            DoctorName = prescription.Doctor?.User?.FullName ?? "Unknown",
            AppointmentId = prescription.AppointmentId,
            MedicationName = prescription.MedicationName,
            Dosage = prescription.Dosage,
            Frequency = prescription.Frequency,
            DurationDays = prescription.DurationDays,
            Instructions = prescription.Instructions,
            PrescribedDate = prescription.PrescribedDate,
            StartDate = prescription.StartDate,
            EndDate = prescription.EndDate,
            IsActive = prescription.IsActive,
            IsFulfilled = prescription.IsFulfilled,
            FulfilledAt = prescription.FulfilledAt,
            PharmacyNotes = prescription.PharmacyNotes
        };
    }

    private PaymentDto MapToPaymentDto(Payment payment)
    {
        return new PaymentDto
        {
            Id = payment.Id,
            PatientId = payment.PatientId,
            PatientName = payment.Patient?.User?.FullName ?? "Unknown",
            AppointmentId = payment.AppointmentId,
            ReceptionistId = payment.ReceptionistId,
            ReceptionistName = payment.Receptionist?.User?.FullName,
            Amount = payment.Amount,
            InsuranceCoveredAmount = payment.InsuranceCoveredAmount,
            PatientPaidAmount = payment.PatientPaidAmount,
            Method = payment.Method,
            Status = payment.Status,
            TransactionId = payment.TransactionId,
            Notes = payment.Notes,
            PaidAt = payment.PaidAt,
            CreatedAt = payment.CreatedAt
        };
    }
}
