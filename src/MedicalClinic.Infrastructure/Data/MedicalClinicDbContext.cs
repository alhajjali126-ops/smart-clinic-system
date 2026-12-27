using Microsoft.EntityFrameworkCore;
using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;

namespace MedicalClinic.Infrastructure.Data;

public class MedicalClinicDbContext : DbContext
{
    public MedicalClinicDbContext(DbContextOptions<MedicalClinicDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Receptionist> Receptionists => Set<Receptionist>();
    public DbSet<Manager> Managers => Set<Manager>();
    public DbSet<Insurance> Insurances => Set<Insurance>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PatientQueue> PatientQueues => Set<PatientQueue>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    private static readonly DateTime SeedDate = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Role);
            entity.HasIndex(e => e.IsActive);
            
            entity.HasOne(e => e.PatientProfile)
                .WithOne(e => e.User)
                .HasForeignKey<Patient>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.DoctorProfile)
                .WithOne(e => e.User)
                .HasForeignKey<Doctor>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.ReceptionistProfile)
                .WithOne(e => e.User)
                .HasForeignKey<Receptionist>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.ManagerProfile)
                .WithOne(e => e.User)
                .HasForeignKey<Manager>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasIndex(e => e.PatientNumber).IsUnique();
            entity.HasIndex(e => e.UserId).IsUnique();
            
            entity.HasOne(e => e.PrimaryInsurance)
                .WithMany(e => e.PrimaryPatients)
                .HasForeignKey(e => e.PrimaryInsuranceId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasOne(e => e.SecondaryInsurance)
                .WithMany(e => e.SecondaryPatients)
                .HasForeignKey(e => e.SecondaryInsuranceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasIndex(e => e.LicenseNumber).IsUnique();
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasIndex(e => e.Specialization);
            entity.HasIndex(e => e.IsAvailable);
        });

        modelBuilder.Entity<Receptionist>(entity =>
        {
            entity.HasIndex(e => e.EmployeeNumber).IsUnique();
            entity.HasIndex(e => e.UserId).IsUnique();
        });

        modelBuilder.Entity<Manager>(entity =>
        {
            entity.HasIndex(e => e.EmployeeNumber).IsUnique();
            entity.HasIndex(e => e.UserId).IsUnique();
        });

        modelBuilder.Entity<Insurance>(entity =>
        {
            entity.HasIndex(e => e.PolicyNumber).IsUnique();
        });

        modelBuilder.Entity<DoctorSchedule>(entity =>
        {
            entity.HasIndex(e => new { e.DoctorId, e.DayOfWeek }).IsUnique();
            
            entity.HasOne(e => e.Doctor)
                .WithMany(e => e.Schedules)
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DoctorAvailability>(entity =>
        {
            entity.HasIndex(e => new { e.DoctorId, e.Date });
            
            entity.HasOne(e => e.Doctor)
                .WithMany(e => e.Availabilities)
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasIndex(e => e.AppointmentDateTime);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => new { e.DoctorId, e.AppointmentDateTime });
            entity.HasIndex(e => new { e.PatientId, e.AppointmentDateTime });
            
            entity.HasOne(e => e.Patient)
                .WithMany(e => e.Appointments)
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Doctor)
                .WithMany(e => e.Appointments)
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Receptionist)
                .WithMany(e => e.ManagedAppointments)
                .HasForeignKey(e => e.ReceptionistId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasOne(e => e.PaidByInsurance)
                .WithMany()
                .HasForeignKey(e => e.PaidByInsuranceId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<MedicalRecord>(entity =>
        {
            entity.HasIndex(e => e.PatientId);
            entity.HasIndex(e => e.DoctorId);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.AppointmentId);
            
            entity.HasOne(e => e.Patient)
                .WithMany(e => e.MedicalRecords)
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Doctor)
                .WithMany(e => e.MedicalRecords)
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Appointment)
                .WithMany(e => e.MedicalRecords)
                .HasForeignKey(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Prescription>(entity =>
        {
            entity.HasIndex(e => e.PatientId);
            entity.HasIndex(e => e.DoctorId);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.AppointmentId);
            
            entity.HasOne(e => e.Patient)
                .WithMany(e => e.Prescriptions)
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Doctor)
                .WithMany(e => e.Prescriptions)
                .HasForeignKey(e => e.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Appointment)
                .WithMany(e => e.Prescriptions)
                .HasForeignKey(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasIndex(e => e.PatientId);
            entity.HasIndex(e => e.AppointmentId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.TransactionId);
            
            entity.HasOne(e => e.Patient)
                .WithMany(e => e.Payments)
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Appointment)
                .WithMany(e => e.Payments)
                .HasForeignKey(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasOne(e => e.Receptionist)
                .WithMany(e => e.ProcessedPayments)
                .HasForeignKey(e => e.ReceptionistId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PatientQueue>(entity =>
        {
            entity.HasIndex(e => e.PatientId);
            entity.HasIndex(e => e.AppointmentId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.QueueNumber);
            
            entity.HasOne(e => e.Patient)
                .WithMany(e => e.QueueEntries)
                .HasForeignKey(e => e.PatientId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Appointment)
                .WithOne(e => e.QueueEntry)
                .HasForeignKey<PatientQueue>(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.SetNull);
            
            entity.HasOne(e => e.Receptionist)
                .WithMany(e => e.ManagedQueueEntries)
                .HasForeignKey(e => e.ReceptionistId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.IsRead);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => new { e.RelatedEntityType, e.RelatedEntityId });
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.HasIndex(e => e.Key).IsUnique();
            
            entity.HasOne(e => e.Manager)
                .WithMany(e => e.SystemSettings)
                .HasForeignKey(e => e.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.EntityType);
            entity.HasIndex(e => e.EntityId);
            entity.HasIndex(e => e.CreatedAt);
            
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        var passwordHash = "$2a$11$8K1p/a0dURXAm7QiTRqUauV9sN3VJ9Qz8J7Yz5Qz8J7Yz5Qz8J7Yz5Q"; // "Admin@123"

        var adminUser = new User
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            FirstName = "System",
            LastName = "Administrator",
            Email = "admin@clinic.com",
            PasswordHash = passwordHash,
            Role = UserRole.System,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = SeedDate
        };

        var managerUser = new User
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            FirstName = "أحمد",
            LastName = "المنصوري",
            Email = "manager@clinic.com",
            PasswordHash = passwordHash,
            Role = UserRole.Manager,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = SeedDate
        };

        var receptionistUser = new User
        {
            Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
            FirstName = "فاطمة",
            LastName = "الزهراء",
            Email = "receptionist@clinic.com",
            PasswordHash = passwordHash,
            Role = UserRole.Receptionist,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = SeedDate
        };

        var patientUser1 = new User
        {
            Id = Guid.Parse("66666666-6666-6666-6666-666666666666"),
            FirstName = "علي",
            LastName = "الحاج",
            Email = "patient1@clinic.com",
            PasswordHash = passwordHash,
            Role = UserRole.Patient,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = SeedDate
        };

        var patientUser2 = new User
        {
            Id = Guid.Parse("77777777-7777-7777-7777-777777777777"),
            FirstName = "Aisha",
            LastName = "Al-Mansour",
            Email = "patient2@clinic.com",
            PasswordHash = passwordHash,
            Role = UserRole.Patient,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = SeedDate
        };

        // 9 Doctors
        var doctorUsers = new[]
        {
            new { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), FirstName = "عبدالعزيز", LastName = "دوغن", Email = "doctor1@clinic.com", Spec = "عظمية", Fee = 600m, Years = 15, Bio = "استشاري جراحة العظام والمفاصل، خبرة واسعة في استبدال المفاصل وإصابات الرياضة.", Lic = "MED-2024-001" },
            new { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), FirstName = "سلمان", LastName = "حسون", Email = "doctor2@clinic.com", Spec = "داخلية", Fee = 500m, Years = 12, Bio = "استشاري الطب الباطني، متخصص في أمراض السكري والغدد الصماء والجهاز الهضمي.", Lic = "MED-2024-002" },
            new { Id = Guid.Parse("55555555-3333-3333-3333-333333333333"), FirstName = "خضر", LastName = "الوادي", Email = "doctor3@clinic.com", Spec = "قلبية", Fee = 800m, Years = 18, Bio = "استشاري أمراض القلب والقسطرة التداخلية، عضو الجمعية السعودية للقلب.", Lic = "MED-2024-003" },
            new { Id = Guid.Parse("66666666-4444-4444-4444-444444444444"), FirstName = "عمر", LastName = "العيسى", Email = "doctor4@clinic.com", Spec = "أطفال", Fee = 400m, Years = 10, Bio = "استشاري طب الأطفال وحديثي الولادة، مهتم بالتغذية والنمو والتطعيمات.", Lic = "MED-2024-004" },
            new { Id = Guid.Parse("77777777-3333-3333-3333-333333333333"), FirstName = "هدى", LastName = "الرفاعي", Email = "doctor5@clinic.com", Spec = "نسائية", Fee = 550m, Years = 14, Bio = "استشارية النساء والولادة، خبرة في المناظير النسائية والحمل عالي الخطورة.", Lic = "MED-2024-005" },
            new { Id = Guid.Parse("88888888-4444-4444-4444-444444444444"), FirstName = "إحسان", LastName = "داوود", Email = "doctor6@clinic.com", Spec = "أسنان", Fee = 350m, Years = 11, Bio = "استشاري جراحة الفم والأسنان، متخصص في زراعة الأسنان وتقويم الفكين.", Lic = "MED-2024-006" },
            new { Id = Guid.Parse("99999999-3333-3333-3333-333333333333"), FirstName = "محفوظ", LastName = "الحافظ", Email = "doctor7@clinic.com", Spec = "عينية", Fee = 450m, Years = 13, Bio = "استشاري طب وجراحة العيون، متخصص في المياه البيضاء والزرقاء وتصحيح النظر.", Lic = "MED-2024-007" },
            new { Id = Guid.Parse("aaaaaaaa-3333-3333-3333-333333333333"), FirstName = "أحمد", LastName = "الحج", Email = "doctor8@clinic.com", Spec = "جلدية", Fee = 400m, Years = 9, Bio = "استشاري الأمراض الجلدية والتناسلية، مهتم بالعلاج بالليزر والجراحة التجميلية.", Lic = "MED-2024-008" },
            new { Id = Guid.Parse("bbbbbbbb-3333-3333-3333-333333333333"), FirstName = "أمجد", LastName = "القوسي", Email = "doctor9@clinic.com", Spec = "عصبية", Fee = 750m, Years = 16, Bio = "استشاري الأعصاب، متخصص في الصرع والصداع النصفي وأمراض الأعصاب الطرفية.", Lic = "MED-2024-009" }
        };

        var doctorUserEntities = doctorUsers.Select((d, i) => new User
        {
            Id = d.Id,
            FirstName = d.FirstName,
            LastName = d.LastName,
            Email = d.Email,
            PasswordHash = passwordHash,
            Role = UserRole.Doctor,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = SeedDate
        }).ToArray();

        modelBuilder.Entity<User>().HasData(
            adminUser, managerUser, receptionistUser, patientUser1, patientUser2
        );
        modelBuilder.Entity<User>().HasData(doctorUserEntities);

        modelBuilder.Entity<Manager>().HasData(new Manager
        {
            Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            UserId = managerUser.Id,
            EmployeeNumber = "MGR-001",
            HireDate = new DateTime(2020, 1, 15),
            Salary = 15000,
            Department = "Administration",
            CreatedAt = SeedDate
        });

        var doctorEntities = doctorUsers.Select((d, i) => new Doctor
        {
            Id = new Guid($"{(i+1):D2}000000-0000-0000-0000-000000000000"),
            UserId = d.Id,
            LicenseNumber = d.Lic,
            Specialization = d.Spec,
            SubSpecialization = null,
            YearsOfExperience = d.Years,
            Bio = d.Bio,
            Education = "بورد سعودي / زمالة تخصصية",
            Certifications = "بورد سعودي في " + d.Spec,
            Languages = "العربية، الإنجليزية",
            ConsultationFee = d.Fee,
            FollowUpFee = Math.Round(d.Fee * 0.6m),
            IsAvailable = true,
            CreatedAt = SeedDate
        }).ToArray();

        modelBuilder.Entity<Doctor>().HasData(doctorEntities);

        modelBuilder.Entity<Receptionist>().HasData(new Receptionist
        {
            Id = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            UserId = receptionistUser.Id,
            EmployeeNumber = "REC-001",
            HireDate = new DateTime(2021, 3, 1),
            Salary = 6000,
            CreatedAt = SeedDate
        });

        modelBuilder.Entity<Patient>().HasData(
            new Patient
            {
                Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"),
                UserId = patientUser1.Id,
                PatientNumber = "PAT-2024-001",
                BloodType = "O+",
                Allergies = "Penicillin",
                ChronicConditions = "Hypertension",
                CurrentMedications = "Amlodipine 5mg daily",
                EmergencyContactName = "Layla Al-Sheikh",
                EmergencyContactPhone = "+966501234567",
                EmergencyContactRelation = "Wife",
                CreatedAt = SeedDate
            },
            new Patient
            {
                Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"),
                UserId = patientUser2.Id,
                PatientNumber = "PAT-2024-002",
                BloodType = "A-",
                Allergies = "None",
                ChronicConditions = "None",
                CurrentMedications = "None",
                EmergencyContactName = "Khalid Al-Mansour",
                EmergencyContactPhone = "+966507654321",
                EmergencyContactRelation = "Husband",
                CreatedAt = SeedDate
            }
        );

        modelBuilder.Entity<Insurance>().HasData(
            new Insurance
            {
                Id = Guid.Parse("11111111-2222-3333-4444-555555555555"),
                Name = "Bupa Arabia",
                PolicyNumber = "BUPA-2024-001",
                ProviderName = "Bupa Arabia for Cooperative Insurance",
                ProviderPhone = "8002440000",
                CoveragePercentage = 80,
                MaxCoverageAmount = 50000,
                ExpiryDate = new DateTime(2025, 12, 31),
                IsActive = true,
                CreatedAt = SeedDate
            },
            new Insurance
            {
                Id = Guid.Parse("22222222-3333-4444-5555-666666666666"),
                Name = "Tawuniya",
                PolicyNumber = "TAW-2024-001",
                ProviderName = "Tawuniya Insurance Company",
                ProviderPhone = "920000999",
                CoveragePercentage = 75,
                MaxCoverageAmount = 40000,
                ExpiryDate = new DateTime(2025, 12, 31),
                IsActive = true,
                CreatedAt = SeedDate
            }
        );

        var doctorIds = doctorUsers.Select((d, i) => new Guid($"{(i+1):D2}000000-0000-0000-0000-000000000000")).ToArray();

        var schedules = new List<DoctorSchedule>();
        var days = Enum.GetValues<DayOfWeek>().Where(d => d != DayOfWeek.Friday && d != DayOfWeek.Saturday).ToList();
        var startTimes = new[] { new TimeSpan(9, 0, 0), new TimeSpan(10, 0, 0), new TimeSpan(9, 30, 0), new TimeSpan(8, 0, 0), new TimeSpan(10, 30, 0), new TimeSpan(9, 0, 0), new TimeSpan(8, 30, 0), new TimeSpan(9, 0, 0), new TimeSpan(10, 0, 0) };
        var endTimes = new[] { new TimeSpan(14, 0, 0), new TimeSpan(15, 0, 0), new TimeSpan(14, 30, 0), new TimeSpan(13, 0, 0), new TimeSpan(15, 30, 0), new TimeSpan(14, 0, 0), new TimeSpan(13, 30, 0), new TimeSpan(14, 0, 0), new TimeSpan(15, 0, 0) };
        
        for (int i = 0; i < doctorIds.Length; i++)
        {
            foreach (var day in days)
            {
                schedules.Add(new DoctorSchedule
                {
                    Id = Guid.Parse($"900{(i+1):D2}000-0000-0000-{(int)day:D4}-000000000000"),
                    DoctorId = doctorIds[i],
                    DayOfWeek = day,
                    StartTime = startTimes[i],
                    EndTime = endTimes[i],
                    SlotDurationMinutes = 30,
                    MaxAppointmentsPerSlot = 1,
                    IsActive = true,
                    CreatedAt = SeedDate
                });
            }
        }

        modelBuilder.Entity<DoctorSchedule>().HasData(schedules);

        modelBuilder.Entity<SystemSetting>().HasData(
            new SystemSetting { Id = Guid.Parse("80000000-0000-0000-0000-000000000001"), Key = "ClinicName", Value = "Al-Shifa Medical Clinic", Description = "Name of the clinic", IsPublic = true, CreatedAt = SeedDate },
            new SystemSetting { Id = Guid.Parse("80000000-0000-0000-0000-000000000002"), Key = "ClinicPhone", Value = "+966112345678", Description = "Clinic contact phone", IsPublic = true, CreatedAt = SeedDate },
            new SystemSetting { Id = Guid.Parse("80000000-0000-0000-0000-000000000003"), Key = "ClinicEmail", Value = "info@alshifa-clinic.com", Description = "Clinic contact email", IsPublic = true, CreatedAt = SeedDate },
            new SystemSetting { Id = Guid.Parse("80000000-0000-0000-0000-000000000004"), Key = "ClinicAddress", Value = "Riyadh, Saudi Arabia", Description = "Clinic address", IsPublic = true, CreatedAt = SeedDate },
            new SystemSetting { Id = Guid.Parse("80000000-0000-0000-0000-000000000005"), Key = "AppointmentSlotDuration", Value = "30", Description = "Default appointment slot duration in minutes", IsPublic = false, CreatedAt = SeedDate },
            new SystemSetting { Id = Guid.Parse("80000000-0000-0000-0000-000000000006"), Key = "MaxAppointmentsPerDay", Value = "20", Description = "Maximum appointments per doctor per day", IsPublic = false, CreatedAt = SeedDate },
            new SystemSetting { Id = Guid.Parse("80000000-0000-0000-0000-000000000007"), Key = "CancellationPolicyHours", Value = "24", Description = "Minimum hours before appointment for free cancellation", IsPublic = true, CreatedAt = SeedDate }
        );
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
