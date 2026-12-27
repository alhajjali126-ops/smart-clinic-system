using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using System.ComponentModel.DataAnnotations;
using MedicalClinic.Core.Enums;

namespace MedicalClinic.Api.DTOs;

public class RegisterDto
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare("Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public Gender Gender { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public UserRole Role { get; set; } = UserRole.Patient;
}

public class LoginDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = false;
}

public class RefreshTokenDto
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public UserDto User { get; set; } = null!;
}

public class UserDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Address { get; set; }
    public string? ProfileImageUrl { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public bool EmailConfirmed { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string FullName => $"{FirstName} {LastName}";
}

public class UpdateProfileDto
{
    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public Gender? Gender { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? ProfileImageUrl { get; set; }
}

public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [Compare("NewPassword")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public class PatientDto : UserDto
{
    public string PatientNumber { get; set; } = string.Empty;
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicConditions { get; set; }
    public string? CurrentMedications { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? EmergencyContactRelation { get; set; }
    public InsuranceDto? PrimaryInsurance { get; set; }
    public InsuranceDto? SecondaryInsurance { get; set; }
}

public class CreatePatientDto
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string PatientNumber { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? BloodType { get; set; }

    [MaxLength(1000)]
    public string? Allergies { get; set; }

    [MaxLength(1000)]
    public string? ChronicConditions { get; set; }

    [MaxLength(1000)]
    public string? CurrentMedications { get; set; }

    [MaxLength(500)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(20)]
    public string? EmergencyContactPhone { get; set; }

    [MaxLength(100)]
    public string? EmergencyContactRelation { get; set; }

    public Guid? PrimaryInsuranceId { get; set; }
    public Guid? SecondaryInsuranceId { get; set; }
}

public class UpdatePatientDto
{
    [MaxLength(20)]
    public string? BloodType { get; set; }

    [MaxLength(1000)]
    public string? Allergies { get; set; }

    [MaxLength(1000)]
    public string? ChronicConditions { get; set; }

    [MaxLength(1000)]
    public string? CurrentMedications { get; set; }

    [MaxLength(500)]
    public string? EmergencyContactName { get; set; }

    [MaxLength(20)]
    public string? EmergencyContactPhone { get; set; }

    [MaxLength(100)]
    public string? EmergencyContactRelation { get; set; }

    public Guid? PrimaryInsuranceId { get; set; }
    public Guid? SecondaryInsuranceId { get; set; }
}

public class DoctorDto : UserDto
{
    public string LicenseNumber { get; set; } = string.Empty;
    public string Specialization { get; set; } = string.Empty;
    public string? SubSpecialization { get; set; }
    public int YearsOfExperience { get; set; }
    public string? Bio { get; set; }
    public string? Education { get; set; }
    public string? Certifications { get; set; }
    public string? Languages { get; set; }
    public decimal ConsultationFee { get; set; }
    public decimal FollowUpFee { get; set; }
    public bool IsAvailable { get; set; }
    public List<DoctorScheduleDto> Schedules { get; set; } = new();
}

public class CreateDoctorDto
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Specialization { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? SubSpecialization { get; set; }

    public int YearsOfExperience { get; set; }

    [MaxLength(2000)]
    public string? Bio { get; set; }

    [MaxLength(500)]
    public string? Education { get; set; }

    [MaxLength(500)]
    public string? Certifications { get; set; }

    [MaxLength(500)]
    public string? Languages { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ConsultationFee { get; set; }

    [Range(0, double.MaxValue)]
    public decimal FollowUpFee { get; set; }
}

public class UpdateDoctorDto
{
    [MaxLength(100)]
    public string? Specialization { get; set; }

    [MaxLength(100)]
    public string? SubSpecialization { get; set; }

    public int? YearsOfExperience { get; set; }

    [MaxLength(2000)]
    public string? Bio { get; set; }

    [MaxLength(500)]
    public string? Education { get; set; }

    [MaxLength(500)]
    public string? Certifications { get; set; }

    [MaxLength(500)]
    public string? Languages { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? ConsultationFee { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? FollowUpFee { get; set; }

    public bool? IsAvailable { get; set; }
}

public class DoctorScheduleDto
{
    public Guid Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int SlotDurationMinutes { get; set; }
    public int MaxAppointmentsPerSlot { get; set; }
    public bool IsActive { get; set; }
}

public class CreateDoctorScheduleDto
{
    [Required]
    public Guid DoctorId { get; set; }

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    public int SlotDurationMinutes { get; set; } = 30;
    public int MaxAppointmentsPerSlot { get; set; } = 1;
}

public class DoctorAvailabilityDto
{
    public Guid Id { get; set; }
    public DateTime Date { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public bool IsAvailable { get; set; }
    public string? Notes { get; set; }
}

public class CreateDoctorAvailabilityDto
{
    [Required]
    public Guid DoctorId { get; set; }

    [Required]
    public DateTime Date { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    public bool IsAvailable { get; set; } = true;
    public string? Notes { get; set; }
}

public class AppointmentDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientNumber { get; set; } = string.Empty;
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string DoctorSpecialization { get; set; } = string.Empty;
    public Guid? ReceptionistId { get; set; }
    public string? ReceptionistName { get; set; }
    public DateTime AppointmentDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public AppointmentType Type { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? ChiefComplaint { get; set; }
    public string? Notes { get; set; }
    public decimal Fee { get; set; }
    public Guid? PaidByInsuranceId { get; set; }
    public string? InsuranceName { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
}

public class CreateAppointmentDto
{
    [Required]
    public Guid PatientId { get; set; }

    [Required]
    public Guid DoctorId { get; set; }

    public Guid? ReceptionistId { get; set; }

    [Required]
    public DateTime AppointmentDateTime { get; set; }

    public int DurationMinutes { get; set; } = 30;

    public AppointmentType Type { get; set; } = AppointmentType.Consultation;

    [MaxLength(1000)]
    public string? ChiefComplaint { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public Guid? InsuranceId { get; set; }
}

public class UpdateAppointmentDto
{
    public DateTime? AppointmentDateTime { get; set; }
    public int? DurationMinutes { get; set; }
    public AppointmentType? Type { get; set; }
    public AppointmentStatus? Status { get; set; }
    [MaxLength(1000)]
    public string? ChiefComplaint { get; set; }
    [MaxLength(1000)]
    public string? Notes { get; set; }
    public Guid? InsuranceId { get; set; }
    [MaxLength(500)]
    public string? CancellationReason { get; set; }
}

public class MedicalRecordDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public Guid? AppointmentId { get; set; }
    public MedicalRecordType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? Attachments { get; set; }
    public bool IsConfidential { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateMedicalRecordDto
{
    [Required]
    public Guid PatientId { get; set; }

    [Required]
    public Guid DoctorId { get; set; }

    public Guid? AppointmentId { get; set; }

    [Required]
    public MedicalRecordType Type { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(5000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Diagnosis { get; set; }

    [MaxLength(2000)]
    public string? TreatmentPlan { get; set; }

    [MaxLength(1000)]
    public string? Attachments { get; set; }

    public bool IsConfidential { get; set; } = false;
}

public class PrescriptionDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public Guid? AppointmentId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public int DurationDays { get; set; }
    public string? Instructions { get; set; }
    public DateTime PrescribedDate { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
    public bool IsFulfilled { get; set; }
    public DateTime? FulfilledAt { get; set; }
    public string? PharmacyNotes { get; set; }
}

public class CreatePrescriptionDto
{
    [Required]
    public Guid PatientId { get; set; }

    [Required]
    public Guid DoctorId { get; set; }

    public Guid? AppointmentId { get; set; }

    [Required]
    [MaxLength(200)]
    public string MedicationName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Dosage { get; set; }

    [MaxLength(100)]
    public string? Frequency { get; set; }

    public int DurationDays { get; set; }

    [MaxLength(1000)]
    public string? Instructions { get; set; }

    public DateTime? StartDate { get; set; }
}

public class PaymentDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid? AppointmentId { get; set; }
    public Guid? ReceptionistId { get; set; }
    public string? ReceptionistName { get; set; }
    public decimal Amount { get; set; }
    public decimal InsuranceCoveredAmount { get; set; }
    public decimal PatientPaidAmount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public string? TransactionId { get; set; }
    public string? Notes { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePaymentDto
{
    [Required]
    public Guid PatientId { get; set; }

    public Guid? AppointmentId { get; set; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal InsuranceCoveredAmount { get; set; } = 0;

    [Range(0, double.MaxValue)]
    public decimal PatientPaidAmount { get; set; } = 0;

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    [MaxLength(100)]
    public string? TransactionId { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class PatientQueueDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientNumber { get; set; } = string.Empty;
    public Guid? AppointmentId { get; set; }
    public Guid? ReceptionistId { get; set; }
    public string? ReceptionistName { get; set; }
    public int QueueNumber { get; set; }
    public QueueStatus Status { get; set; }
    public DateTime? CalledAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Notes { get; set; }
    public int Priority { get; set; }
}

public class NotificationDto
{
    public Guid Id { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public string? ActionUrl { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public string? RelatedEntityType { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class InsuranceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;
    public string? ProviderName { get; set; }
    public string? ProviderPhone { get; set; }
    public decimal CoveragePercentage { get; set; }
    public decimal MaxCoverageAmount { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public bool IsActive { get; set; }
}

public class CreateInsuranceDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string PolicyNumber { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ProviderName { get; set; }

    [MaxLength(20)]
    public string? ProviderPhone { get; set; }

    [Range(0, 100)]
    public decimal CoveragePercentage { get; set; } = 100;

    [Range(0, double.MaxValue)]
    public decimal MaxCoverageAmount { get; set; }

    public DateTime? ExpiryDate { get; set; }
}

public class SystemSettingDto
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Description { get; set; }
    public bool IsPublic { get; set; }
}

public class UpdateSystemSettingDto
{
    [MaxLength(1000)]
    public string? Value { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool? IsPublic { get; set; }
}

public class AuditLogDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

public class ApiResponseDto<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();

    public static ApiResponseDto<T> SuccessResult(T data, string? message = null)
    {
        return new ApiResponseDto<T> { Success = true, Data = data, Message = message };
    }

    public static ApiResponseDto<T> Failure(string message, List<string>? errors = null)
    {
        return new ApiResponseDto<T> { Success = false, Message = message, Errors = errors ?? new List<string>() };
    }
}

public class TimeSlotDto
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsBooked { get; set; }
    public DateTime? NextAvailableSlot { get; set; }
}

public class DashboardStatsDto
{
    public int TotalPatients { get; set; }
    public int TotalDoctors { get; set; }
    public int TotalAppointmentsToday { get; set; }
    public int PendingAppointments { get; set; }
    public int CompletedAppointmentsToday { get; set; }
    public decimal TotalRevenueToday { get; set; }
    public int QueueLength { get; set; }
    public Dictionary<string, int> AppointmentsByStatus { get; set; } = new();
    public Dictionary<string, int> AppointmentsByDoctor { get; set; } = new();
}
