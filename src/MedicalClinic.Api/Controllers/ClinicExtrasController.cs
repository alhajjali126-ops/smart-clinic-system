using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using MedicalClinic.Api.DTOs;
using MedicalClinic.Api.Services;
using MedicalClinic.Core.Enums;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MedicalClinic.Api.Controllers;

/// <summary>Clears demo data only: appointments, medical records, prescriptions, payments, queue and notifications. Users, doctors and specialties are kept.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Manager,System")]
public class AdminController : ControllerBase
{
    private readonly MedicalClinicDbContext _db;

    public AdminController(MedicalClinicDbContext db)
    {
        _db = db;
    }

    [HttpDelete("reset-records")]
    public async Task<ActionResult<ApiResponseDto<object>>> ResetRecords()
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        var queue = await _db.PatientQueues.ExecuteDeleteAsync();
        var payments = await _db.Payments.ExecuteDeleteAsync();
        var prescriptions = await _db.Prescriptions.ExecuteDeleteAsync();
        var records = await _db.MedicalRecords.ExecuteDeleteAsync();
        var appointments = await _db.Appointments.ExecuteDeleteAsync();
        var notifications = await _db.Notifications.ExecuteDeleteAsync();
        await tx.CommitAsync();

        return Ok(ApiResponseDto<object>.SuccessResult(
            new { appointments, records, prescriptions, payments, queue, notifications },
            "Demo records cleared"));
    }
}

public class UpdateMedicalRecordDto
{
    [MaxLength(200)]
    public string? Title { get; set; }

    [MaxLength(5000)]
    public string? Description { get; set; }

    [MaxLength(2000)]
    public string? Diagnosis { get; set; }

    [MaxLength(2000)]
    public string? TreatmentPlan { get; set; }
}

public class UpdatePrescriptionDto
{
    [MaxLength(200)]
    public string? MedicationName { get; set; }

    [MaxLength(100)]
    public string? Dosage { get; set; }

    [MaxLength(100)]
    public string? Frequency { get; set; }

    public int? DurationDays { get; set; }

    [MaxLength(1000)]
    public string? Instructions { get; set; }
}

[ApiController]
[Route("api/medicalrecords")]
[Authorize(Roles = "Doctor,Manager,System")]
public class MedicalRecordUpdateController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly DoctorService _doctorService;

    public MedicalRecordUpdateController(IUnitOfWork unitOfWork, DoctorService doctorService)
    {
        _unitOfWork = unitOfWork;
        _doctorService = doctorService;
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponseDto<MedicalRecordDto>>> Update(Guid id, [FromBody] UpdateMedicalRecordDto dto)
    {
        var record = await _unitOfWork.MedicalRecords.GetByIdAsync(id);
        if (record == null || record.IsDeleted)
            return NotFound(ApiResponseDto<MedicalRecordDto>.Failure("Medical record not found"));

        if (User.FindFirst(ClaimTypes.Role)?.Value == nameof(UserRole.Doctor))
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var myDoctor = await _doctorService.GetDoctorByUserIdAsync(userId);
            if (myDoctor?.Id != record.DoctorId)
                return Forbid();
        }

        if (dto.Title != null) record.Title = dto.Title;
        if (dto.Description != null) record.Description = dto.Description;
        if (dto.Diagnosis != null) record.Diagnosis = dto.Diagnosis;
        if (dto.TreatmentPlan != null) record.TreatmentPlan = dto.TreatmentPlan;

        await _unitOfWork.MedicalRecords.UpdateAsync(record);
        await _unitOfWork.SaveChangesAsync();

        return Ok(ApiResponseDto<MedicalRecordDto>.SuccessResult(new MedicalRecordDto
        {
            Id = record.Id,
            PatientId = record.PatientId,
            DoctorId = record.DoctorId,
            AppointmentId = record.AppointmentId,
            Type = record.Type,
            Title = record.Title,
            Description = record.Description,
            Diagnosis = record.Diagnosis,
            TreatmentPlan = record.TreatmentPlan,
            IsConfidential = record.IsConfidential,
            CreatedAt = record.CreatedAt
        }, "Medical record updated"));
    }
}

[ApiController]
[Route("api/prescriptions")]
[Authorize(Roles = "Doctor,Manager,System")]
public class PrescriptionUpdateController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly DoctorService _doctorService;

    public PrescriptionUpdateController(IUnitOfWork unitOfWork, DoctorService doctorService)
    {
        _unitOfWork = unitOfWork;
        _doctorService = doctorService;
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponseDto<PrescriptionDto>>> Update(Guid id, [FromBody] UpdatePrescriptionDto dto)
    {
        var rx = await _unitOfWork.Prescriptions.GetByIdAsync(id);
        if (rx == null || rx.IsDeleted)
            return NotFound(ApiResponseDto<PrescriptionDto>.Failure("Prescription not found"));

        if (User.FindFirst(ClaimTypes.Role)?.Value == nameof(UserRole.Doctor))
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var myDoctor = await _doctorService.GetDoctorByUserIdAsync(userId);
            if (myDoctor?.Id != rx.DoctorId)
                return Forbid();
        }

        if (!string.IsNullOrWhiteSpace(dto.MedicationName)) rx.MedicationName = dto.MedicationName;
        if (dto.Dosage != null) rx.Dosage = dto.Dosage;
        if (dto.Frequency != null) rx.Frequency = dto.Frequency;
        if (dto.DurationDays.HasValue) rx.DurationDays = dto.DurationDays.Value;
        if (dto.Instructions != null) rx.Instructions = dto.Instructions;

        await _unitOfWork.Prescriptions.UpdateAsync(rx);
        await _unitOfWork.SaveChangesAsync();

        return Ok(ApiResponseDto<PrescriptionDto>.SuccessResult(new PrescriptionDto
        {
            Id = rx.Id,
            PatientId = rx.PatientId,
            DoctorId = rx.DoctorId,
            AppointmentId = rx.AppointmentId,
            MedicationName = rx.MedicationName,
            Dosage = rx.Dosage,
            Frequency = rx.Frequency,
            DurationDays = rx.DurationDays,
            Instructions = rx.Instructions,
            PrescribedDate = rx.PrescribedDate,
            StartDate = rx.StartDate,
            EndDate = rx.EndDate,
            IsActive = rx.IsActive,
            IsFulfilled = rx.IsFulfilled
        }, "Prescription updated"));
    }
}
