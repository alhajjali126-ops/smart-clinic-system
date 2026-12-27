using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MedicalClinic.Core.Enums;

namespace MedicalClinic.Core.Entities;

public abstract class BaseEntity
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
}

public class User : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty; [NotMapped] public string FullName => $"{FirstName} {LastName}".Trim();
    
    [Required]
    [MaxLength(255)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(500)]
    public string PasswordHash { get; set; } = string.Empty;
    
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }
    
    public Gender Gender { get; set; }
    
    public DateTime? DateOfBirth { get; set; }
    
    [MaxLength(500)]
    public string? Address { get; set; }
    
    [MaxLength(500)]
    public string? ProfileImageUrl { get; set; }
    
    public UserRole Role { get; set; } = UserRole.Visitor;
    
    public bool IsActive { get; set; } = true;
    
    public bool EmailConfirmed { get; set; } = false;
    
    public DateTime? LastLoginAt { get; set; }
    
    public string? RefreshToken { get; set; }
    
    public DateTime? RefreshTokenExpiryTime { get; set; }
    
    public virtual Patient? PatientProfile { get; set; }
    public virtual Doctor? DoctorProfile { get; set; }
    public virtual Receptionist? ReceptionistProfile { get; set; }
    public virtual Manager? ManagerProfile { get; set; }
}

public class Patient : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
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
    public virtual Insurance? PrimaryInsurance { get; set; }
    
    public Guid? SecondaryInsuranceId { get; set; }
    public virtual Insurance? SecondaryInsurance { get; set; }
    
    public virtual User User { get; set; } = null!;
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public virtual ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public virtual ICollection<PatientQueue> QueueEntries { get; set; } = new List<PatientQueue>();
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}

public class Doctor : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [MaxLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;
    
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
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal ConsultationFee { get; set; }
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal FollowUpFee { get; set; }
    
    public bool IsAvailable { get; set; } = true;
    
    public virtual User User { get; set; } = null!;
    public virtual ICollection<DoctorSchedule> Schedules { get; set; } = new List<DoctorSchedule>();
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public virtual ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public virtual ICollection<DoctorAvailability> Availabilities { get; set; } = new List<DoctorAvailability>();
}

public class Receptionist : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [MaxLength(50)]
    public string EmployeeNumber { get; set; } = string.Empty;
    
    public DateTime HireDate { get; set; }
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal Salary { get; set; }
    
    public virtual User User { get; set; } = null!;
    public virtual ICollection<Appointment> ManagedAppointments { get; set; } = new List<Appointment>();
    public virtual ICollection<Payment> ProcessedPayments { get; set; } = new List<Payment>();
    public virtual ICollection<PatientQueue> ManagedQueueEntries { get; set; } = new List<PatientQueue>();
}

public class Manager : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [MaxLength(50)]
    public string EmployeeNumber { get; set; } = string.Empty;
    
    public DateTime HireDate { get; set; }
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal Salary { get; set; }
    
    [MaxLength(200)]
    public string Department { get; set; } = string.Empty;
    
    public virtual User User { get; set; } = null!;
    public virtual ICollection<Doctor> ManagedDoctors { get; set; } = new List<Doctor>();
    public virtual ICollection<Receptionist> ManagedReceptionists { get; set; } = new List<Receptionist>();
    public virtual ICollection<SystemSetting> SystemSettings { get; set; } = new List<SystemSetting>();
}

public class Insurance : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(50)]
    public string PolicyNumber { get; set; } = string.Empty;
    
    [MaxLength(100)]
    public string? ProviderName { get; set; }
    
    [MaxLength(20)]
    public string? ProviderPhone { get; set; }
    
    [Column(TypeName = "decimal(5,2)")]
    public decimal CoveragePercentage { get; set; } = 100;
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal MaxCoverageAmount { get; set; }
    
    public DateTime? ExpiryDate { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public virtual ICollection<Patient> PrimaryPatients { get; set; } = new List<Patient>();
    public virtual ICollection<Patient> SecondaryPatients { get; set; } = new List<Patient>();
}

public class DoctorSchedule : BaseEntity
{
    [Required]
    public Guid DoctorId { get; set; }
    
    public DayOfWeek DayOfWeek { get; set; }
    
    public TimeSpan StartTime { get; set; }
    
    public TimeSpan EndTime { get; set; }
    
    public int SlotDurationMinutes { get; set; } = 30;
    
    public int MaxAppointmentsPerSlot { get; set; } = 1;
    
    public bool IsActive { get; set; } = true;
    
    public virtual Doctor Doctor { get; set; } = null!;
}

public class DoctorAvailability : BaseEntity
{
    [Required]
    public Guid DoctorId { get; set; }
    
    public DateTime Date { get; set; }
    
    public TimeSpan StartTime { get; set; }
    
    public TimeSpan EndTime { get; set; }
    
    public bool IsAvailable { get; set; } = true;
    
    public string? Notes { get; set; }
    
    public virtual Doctor Doctor { get; set; } = null!;
}

public class Appointment : BaseEntity
{
    [Required]
    public Guid PatientId { get; set; }
    
    [Required]
    public Guid DoctorId { get; set; }
    
    public Guid? ReceptionistId { get; set; }
    
    public DateTime AppointmentDateTime { get; set; }
    
    public int DurationMinutes { get; set; } = 30;
    
    public AppointmentType Type { get; set; } = AppointmentType.Consultation;
    
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
    
    [MaxLength(1000)]
    public string? ChiefComplaint { get; set; }
    
    [MaxLength(1000)]
    public string? Notes { get; set; }
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal Fee { get; set; }
    
    public Guid? PaidByInsuranceId { get; set; }
    
    public DateTime? ConfirmedAt { get; set; }
    
    public DateTime? StartedAt { get; set; }
    
    public DateTime? CompletedAt { get; set; }
    
    public DateTime? CancelledAt { get; set; }
    
    [MaxLength(500)]
    public string? CancellationReason { get; set; }
    
    public virtual Patient Patient { get; set; } = null!;
    public virtual Doctor Doctor { get; set; } = null!;
    public virtual Receptionist? Receptionist { get; set; }
    public virtual Insurance? PaidByInsurance { get; set; }
    public virtual ICollection<MedicalRecord> MedicalRecords { get; set; } = new List<MedicalRecord>();
    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public virtual PatientQueue? QueueEntry { get; set; }
}

public class MedicalRecord : BaseEntity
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
    
    [MaxLength(5000)]
    public string Description { get; set; } = string.Empty;
    
    [MaxLength(2000)]
    public string? Diagnosis { get; set; }
    
    [MaxLength(2000)]
    public string? TreatmentPlan { get; set; }
    
    [MaxLength(1000)]
    public string? Attachments { get; set; }
    
    public bool IsConfidential { get; set; } = false;
    
    public virtual Patient Patient { get; set; } = null!;
    public virtual Doctor Doctor { get; set; } = null!;
    public virtual Appointment? Appointment { get; set; }
}

public class Prescription : BaseEntity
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
    
    public DateTime PrescribedDate { get; set; } = DateTime.UtcNow;
    
    public DateTime? StartDate { get; set; }
    
    public DateTime? EndDate { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public bool IsFulfilled { get; set; } = false;
    
    public DateTime? FulfilledAt { get; set; }
    
    [MaxLength(500)]
    public string? PharmacyNotes { get; set; }
    
    public virtual Patient Patient { get; set; } = null!;
    public virtual Doctor Doctor { get; set; } = null!;
    public virtual Appointment? Appointment { get; set; }
}

public class Payment : BaseEntity
{
    [Required]
    public Guid PatientId { get; set; }
    
    public Guid? AppointmentId { get; set; }
    
    public Guid? ReceptionistId { get; set; }
    
    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal InsuranceCoveredAmount { get; set; } = 0;
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal PatientPaidAmount { get; set; } = 0;
    
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    
    [MaxLength(100)]
    public string? TransactionId { get; set; }
    
    [MaxLength(500)]
    public string? Notes { get; set; }
    
    public DateTime? PaidAt { get; set; }
    
    public virtual Patient Patient { get; set; } = null!;
    public virtual Appointment? Appointment { get; set; }
    public virtual Receptionist? Receptionist { get; set; }
}

public class PatientQueue : BaseEntity
{
    [Required]
    public Guid PatientId { get; set; }
    
    public Guid? AppointmentId { get; set; }
    
    public Guid? ReceptionistId { get; set; }
    
    [Required]
    public int QueueNumber { get; set; }
    
    public QueueStatus Status { get; set; } = QueueStatus.Waiting;
    
    public DateTime? CalledAt { get; set; }
    
    public DateTime? StartedAt { get; set; }
    
    public DateTime? CompletedAt { get; set; }
    
    [MaxLength(500)]
    public string? Notes { get; set; }
    
    public int Priority { get; set; } = 0;
    
    public virtual Patient Patient { get; set; } = null!;
    public virtual Appointment? Appointment { get; set; }
    public virtual Receptionist? Receptionist { get; set; }
}

public class Notification : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    public NotificationType Type { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;
    
    public bool IsRead { get; set; } = false;
    
    public DateTime? ReadAt { get; set; }
    
    [MaxLength(500)]
    public string? ActionUrl { get; set; }
    
    public Guid? RelatedEntityId { get; set; }
    
    [MaxLength(50)]
    public string? RelatedEntityType { get; set; }
    
    public virtual User User { get; set; } = null!;
}

public class SystemSetting : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string? Value { get; set; }
    
    [MaxLength(500)]
    public string? Description { get; set; }
    
    public bool IsPublic { get; set; } = false;
    
    public Guid? ManagerId { get; set; }
    
    public virtual Manager? Manager { get; set; }
}

public class AuditLog : BaseEntity
{
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string Action { get; set; } = string.Empty;
    
    [MaxLength(100)]
    public string? EntityType { get; set; }
    
    public Guid? EntityId { get; set; }
    
    [MaxLength(2000)]
    public string? OldValues { get; set; }
    
    [MaxLength(2000)]
    public string? NewValues { get; set; }
    
    [MaxLength(45)]
    public string? IpAddress { get; set; }
    
    [MaxLength(500)]
    public string? UserAgent { get; set; }
    
    public virtual User User { get; set; } = null!;
}
