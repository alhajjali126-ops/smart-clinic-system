using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MedicalClinic.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly MedicalClinicDbContext _context;
    private IDbContextTransaction? _transaction;
    
    private IGenericRepository<User>? _users;
    private IGenericRepository<Patient>? _patients;
    private IGenericRepository<Doctor>? _doctors;
    private IGenericRepository<Receptionist>? _receptionists;
    private IGenericRepository<Manager>? _managers;
    private IGenericRepository<Insurance>? _insurances;
    private IGenericRepository<DoctorSchedule>? _doctorSchedules;
    private IGenericRepository<DoctorAvailability>? _doctorAvailabilities;
    private IGenericRepository<Appointment>? _appointments;
    private IGenericRepository<MedicalRecord>? _medicalRecords;
    private IGenericRepository<Prescription>? _prescriptions;
    private IGenericRepository<Payment>? _payments;
    private IGenericRepository<PatientQueue>? _patientQueues;
    private IGenericRepository<Notification>? _notifications;
    private IGenericRepository<SystemSetting>? _systemSettings;
    private IGenericRepository<AuditLog>? _auditLogs;

    public UnitOfWork(MedicalClinicDbContext context)
    {
        _context = context;
    }

    public IGenericRepository<User> Users => _users ??= new GenericRepository<User>(_context);
    public IGenericRepository<Patient> Patients => _patients ??= new GenericRepository<Patient>(_context);
    public IGenericRepository<Doctor> Doctors => _doctors ??= new GenericRepository<Doctor>(_context);
    public IGenericRepository<Receptionist> Receptionists => _receptionists ??= new GenericRepository<Receptionist>(_context);
    public IGenericRepository<Manager> Managers => _managers ??= new GenericRepository<Manager>(_context);
    public IGenericRepository<Insurance> Insurances => _insurances ??= new GenericRepository<Insurance>(_context);
    public IGenericRepository<DoctorSchedule> DoctorSchedules => _doctorSchedules ??= new GenericRepository<DoctorSchedule>(_context);
    public IGenericRepository<DoctorAvailability> DoctorAvailabilities => _doctorAvailabilities ??= new GenericRepository<DoctorAvailability>(_context);
    public IGenericRepository<Appointment> Appointments => _appointments ??= new GenericRepository<Appointment>(_context);
    public IGenericRepository<MedicalRecord> MedicalRecords => _medicalRecords ??= new GenericRepository<MedicalRecord>(_context);
    public IGenericRepository<Prescription> Prescriptions => _prescriptions ??= new GenericRepository<Prescription>(_context);
    public IGenericRepository<Payment> Payments => _payments ??= new GenericRepository<Payment>(_context);
    public IGenericRepository<PatientQueue> PatientQueues => _patientQueues ??= new GenericRepository<PatientQueue>(_context);
    public IGenericRepository<Notification> Notifications => _notifications ??= new GenericRepository<Notification>(_context);
    public IGenericRepository<SystemSetting> SystemSettings => _systemSettings ??= new GenericRepository<SystemSetting>(_context);
    public IGenericRepository<AuditLog> AuditLogs => _auditLogs ??= new GenericRepository<AuditLog>(_context);

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public async Task BeginTransactionAsync()
    {
        _transaction = await _context.Database.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync()
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync();
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}