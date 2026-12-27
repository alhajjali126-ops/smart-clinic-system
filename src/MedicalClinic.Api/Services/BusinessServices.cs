using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using MedicalClinic.Api.DTOs;
using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;
using MedicalClinic.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MedicalClinic.Api.Services;

public class MedicalRecordService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;
    private readonly INotificationService _notificationService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<MedicalRecordService> _logger;

    public MedicalRecordService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IAuditService auditService,
        INotificationService notificationService,
        IHubContext<NotificationHub> hubContext,
        ILogger<MedicalRecordService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
        _notificationService = notificationService;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<MedicalRecordDto> CreateMedicalRecordAsync(CreateMedicalRecordDto createDto, Guid userId)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(createDto.PatientId);
        if (patient == null)
            throw new KeyNotFoundException("Patient not found");

        var doctor = await _unitOfWork.Doctors.GetByIdAsync(createDto.DoctorId);
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        var medicalRecord = _mapper.Map<MedicalRecord>(createDto);
        medicalRecord.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.MedicalRecords.AddAsync(medicalRecord);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "CreateMedicalRecord", "MedicalRecord", medicalRecord.Id, null, $"Created {createDto.Type} record for patient {patient.UserId}");

        if (createDto.Type == MedicalRecordType.LabResult)
        {
            await _notificationService.CreateNotificationAsync(
                patient.UserId,
                NotificationType.LabResultAvailable,
                "نتائج المختبر متاحة",
                $"نتائج فحصك ({createDto.Title}) أصبحت متاحة الآن",
                $"/medical-records/{medicalRecord.Id}",
                medicalRecord.Id,
                "MedicalRecord"
            );

            await _hubContext.SendNotificationToUser(patient.UserId, new { Title = "نتائج المختبر متاحة", Message = $"نتائج فحصك ({createDto.Title}) أصبحت متاحة الآن" });
        }

        return _mapper.Map<MedicalRecordDto>(medicalRecord);
    }

    public async Task<MedicalRecordDto?> GetMedicalRecordByIdAsync(Guid id)
    {
        var records = await _unitOfWork.MedicalRecords.GetAsync(
            m => m.Id == id,
            q => q.OrderBy(m => m.CreatedAt),
            m => m.Patient, m => m.Patient.User, m => m.Doctor, m => m.Doctor.User, m => m.Appointment);

        var record = records.FirstOrDefault();
        return record != null ? _mapper.Map<MedicalRecordDto>(record) : null;
    }

    public async Task<PagedResultDto<MedicalRecordDto>> GetMedicalRecordsAsync(
        Guid? patientId = null,
        Guid? doctorId = null,
        MedicalRecordType? type = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        var query = _unitOfWork.MedicalRecords.GetAllAsync().Result.AsQueryable();

        if (patientId.HasValue)
            query = query.Where(m => m.PatientId == patientId.Value);

        if (doctorId.HasValue)
            query = query.Where(m => m.DoctorId == doctorId.Value);

        if (type.HasValue)
            query = query.Where(m => m.Type == type.Value);

        if (fromDate.HasValue)
            query = query.Where(m => m.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(m => m.CreatedAt <= toDate.Value);

        var totalCount = await query.CountAsync();
        var records = await query
            .Include(m => m.Patient).ThenInclude(p => p.User)
            .Include(m => m.Doctor).ThenInclude(d => d.User)
            .Include(m => m.Appointment)
            .OrderByDescending(m => m.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<MedicalRecordDto>
        {
            Items = _mapper.Map<List<MedicalRecordDto>>(records),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task DeleteMedicalRecordAsync(Guid id, Guid userId)
    {
        var record = await _unitOfWork.MedicalRecords.GetByIdAsync(id);
        if (record == null)
            throw new KeyNotFoundException("Medical record not found");

        await _unitOfWork.MedicalRecords.DeleteAsync(record);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "DeleteMedicalRecord", "MedicalRecord", id, null, "Medical record deleted");
    }
}

public class PrescriptionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;
    private readonly INotificationService _notificationService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<PrescriptionService> _logger;

    public PrescriptionService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IAuditService auditService,
        INotificationService notificationService,
        IHubContext<NotificationHub> hubContext,
        ILogger<PrescriptionService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
        _notificationService = notificationService;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<PrescriptionDto> CreatePrescriptionAsync(CreatePrescriptionDto createDto, Guid userId)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(createDto.PatientId);
        if (patient == null)
            throw new KeyNotFoundException("Patient not found");

        var doctor = (await _unitOfWork.Doctors.GetAsync(d => d.Id == createDto.DoctorId, q => q.OrderBy(d => d.CreatedAt), d => d.User)).FirstOrDefault();
        if (doctor == null)
            throw new KeyNotFoundException("Doctor not found");

        var prescription = _mapper.Map<Prescription>(createDto);
        prescription.CreatedAt = DateTime.UtcNow;

        await _unitOfWork.Prescriptions.AddAsync(prescription);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "CreatePrescription", "Prescription", prescription.Id, null, $"Prescribed {createDto.MedicationName} for patient {patient.UserId}");

        await _notificationService.CreateNotificationAsync(
            patient.UserId,
            NotificationType.PrescriptionReady,
            "تم إصدار وصفة طبية",
            $"وصف لك د. {doctor.User.FirstName} {doctor.User.LastName} الدواء: {createDto.MedicationName}",
            $"/prescriptions/{prescription.Id}",
            prescription.Id,
            "Prescription"
        );

        await _hubContext.SendNotificationToUser(patient.UserId, new { Title = "وصفة طبية جديدة", Message = $"وصف لك د. {doctor.User.FirstName} {doctor.User.LastName} الدواء: {createDto.MedicationName}" });

        return _mapper.Map<PrescriptionDto>(prescription);
    }

    public async Task<PrescriptionDto?> GetPrescriptionByIdAsync(Guid id)
    {
        var prescriptions = await _unitOfWork.Prescriptions.GetAsync(
            p => p.Id == id,
            q => q.OrderBy(p => p.PrescribedDate),
            p => p.Patient, p => p.Patient.User, p => p.Doctor, p => p.Doctor.User, p => p.Appointment);

        var prescription = prescriptions.FirstOrDefault();
        return prescription != null ? _mapper.Map<PrescriptionDto>(prescription) : null;
    }

    public async Task<PagedResultDto<PrescriptionDto>> GetPrescriptionsAsync(
        Guid? patientId = null,
        Guid? doctorId = null,
        bool? isActive = null,
        bool? isFulfilled = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        var query = _unitOfWork.Prescriptions.GetAllAsync().Result.AsQueryable();

        if (patientId.HasValue)
            query = query.Where(p => p.PatientId == patientId.Value);

        if (doctorId.HasValue)
            query = query.Where(p => p.DoctorId == doctorId.Value);

        if (isActive.HasValue)
            query = query.Where(p => p.IsActive == isActive.Value);

        if (isFulfilled.HasValue)
            query = query.Where(p => p.IsFulfilled == isFulfilled.Value);

        if (fromDate.HasValue)
            query = query.Where(p => p.PrescribedDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(p => p.PrescribedDate <= toDate.Value);

        var totalCount = await query.CountAsync();
        var prescriptions = await query
            .Include(p => p.Patient).ThenInclude(p => p.User)
            .Include(p => p.Doctor).ThenInclude(d => d.User)
            .Include(p => p.Appointment)
            .OrderByDescending(p => p.PrescribedDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<PrescriptionDto>
        {
            Items = _mapper.Map<List<PrescriptionDto>>(prescriptions),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<PrescriptionDto> FulfillPrescriptionAsync(Guid id, string? pharmacyNotes, Guid userId)
    {
        var prescription = await _unitOfWork.Prescriptions.GetByIdAsync(id);
        if (prescription == null)
            throw new KeyNotFoundException("Prescription not found");

        prescription.IsFulfilled = true;
        prescription.FulfilledAt = DateTime.UtcNow;
        prescription.PharmacyNotes = pharmacyNotes;

        await _unitOfWork.Prescriptions.UpdateAsync(prescription);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "FulfillPrescription", "Prescription", id, null, "Prescription fulfilled");

        await _notificationService.CreateNotificationAsync(
            prescription.PatientId,
            NotificationType.PrescriptionReady,
            "الوصفة جاهزة",
            $"وصفتك لدواء {prescription.MedicationName} جاهزة للاستلام",
            $"/prescriptions/{prescription.Id}",
            prescription.Id,
            "Prescription"
        );

        await _hubContext.SendNotificationToUser(prescription.Patient.UserId, new { Title = "الوصفة جاهزة", Message = $"وصفتك لدواء {prescription.MedicationName} جاهزة للاستلام" });

        return _mapper.Map<PrescriptionDto>(prescription);
    }

    public async Task DeletePrescriptionAsync(Guid id, Guid userId)
    {
        var prescription = await _unitOfWork.Prescriptions.GetByIdAsync(id);
        if (prescription == null)
            throw new KeyNotFoundException("Prescription not found");

        await _unitOfWork.Prescriptions.DeleteAsync(prescription);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "DeletePrescription", "Prescription", id, null, "Prescription deleted");
    }
}

public class PaymentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;
    private readonly INotificationService _notificationService;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IAuditService auditService,
        INotificationService notificationService,
        ILogger<PaymentService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<PaymentDto> CreatePaymentAsync(CreatePaymentDto createDto, Guid userId)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(createDto.PatientId);
        if (patient == null)
            throw new KeyNotFoundException("Patient not found");

        var payment = _mapper.Map<Payment>(createDto);
        payment.CreatedAt = DateTime.UtcNow;
        payment.Status = PaymentStatus.Pending;

        await _unitOfWork.Payments.AddAsync(payment);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "CreatePayment", "Payment", payment.Id, null, $"Created payment of {createDto.Amount} for patient {patient.UserId}");

        return _mapper.Map<PaymentDto>(payment);
    }

    public async Task<PaymentDto?> GetPaymentByIdAsync(Guid id)
    {
        var payments = await _unitOfWork.Payments.GetAsync(
            p => p.Id == id,
            q => q.OrderBy(p => p.CreatedAt),
            p => p.Patient, p => p.Patient.User, p => p.Appointment, p => p.Receptionist, p => p.Receptionist.User);

        var payment = payments.FirstOrDefault();
        return payment != null ? _mapper.Map<PaymentDto>(payment) : null;
    }

    public async Task<PagedResultDto<PaymentDto>> GetPaymentsAsync(
        Guid? patientId = null,
        Guid? appointmentId = null,
        PaymentStatus? status = null,
        PaymentMethod? method = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int pageNumber = 1,
        int pageSize = 20)
    {
        var query = _unitOfWork.Payments.GetAllAsync().Result.AsQueryable();

        if (patientId.HasValue)
            query = query.Where(p => p.PatientId == patientId.Value);

        if (appointmentId.HasValue)
            query = query.Where(p => p.AppointmentId == appointmentId.Value);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        if (method.HasValue)
            query = query.Where(p => p.Method == method.Value);

        if (fromDate.HasValue)
            query = query.Where(p => p.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(p => p.CreatedAt <= toDate.Value);

        var totalCount = await query.CountAsync();
        var payments = await query
            .Include(p => p.Patient).ThenInclude(p => p.User)
            .Include(p => p.Appointment)
            .Include(p => p.Receptionist).ThenInclude(r => r.User)
            .OrderByDescending(p => p.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<PaymentDto>
        {
            Items = _mapper.Map<List<PaymentDto>>(payments),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<PaymentDto> ProcessPaymentAsync(Guid id, PaymentStatus status, string? transactionId, Guid userId)
    {
        var payment = await _unitOfWork.Payments.GetByIdAsync(id);
        if (payment == null)
            throw new KeyNotFoundException("Payment not found");

        var oldStatus = payment.Status;
        payment.Status = status;

        if (status == PaymentStatus.Paid)
        {
            payment.PaidAt = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(transactionId))
                payment.TransactionId = transactionId;
        }

        await _unitOfWork.Payments.UpdateAsync(payment);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "ProcessPayment", "Payment", id, $"Status: {oldStatus}", $"Status: {status}");

        if (status == PaymentStatus.Paid && oldStatus != PaymentStatus.Paid)
        {
            await _notificationService.CreateNotificationAsync(
                (await _unitOfWork.Patients.GetByIdAsync(payment.PatientId))!.UserId,
                NotificationType.PaymentDue,
                "تم تأكيد الدفع",
                $"تم تأكيد دفعتك بمبلغ {payment.Amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}",
                $"/payments/{payment.Id}",
                payment.Id,
                "Payment"
            );
        }

        return _mapper.Map<PaymentDto>(payment);
    }

    public async Task<PaymentDto> RefundPaymentAsync(Guid id, string reason, Guid userId)
    {
        var payment = await _unitOfWork.Payments.GetByIdAsync(id);
        if (payment == null)
            throw new KeyNotFoundException("Payment not found");

        if (payment.Status != PaymentStatus.Paid)
            throw new InvalidOperationException("Only paid payments can be refunded");

        payment.Status = PaymentStatus.Refunded;
        payment.Notes = $"Refunded: {reason}";

        await _unitOfWork.Payments.UpdateAsync(payment);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(userId, "RefundPayment", "Payment", id, $"Status: Paid", $"Status: Refunded, Reason: {reason}");

        return _mapper.Map<PaymentDto>(payment);
    }
}

public class QueueServiceApi
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IQueueService _queueService;
    private readonly IAuditService _auditService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<QueueServiceApi> _logger;

    public QueueServiceApi(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IQueueService queueService,
        IAuditService auditService,
        IHubContext<NotificationHub> hubContext,
        ILogger<QueueServiceApi> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _queueService = queueService;
        _auditService = auditService;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<PatientQueueDto> AddToQueueAsync(Guid patientId, Guid? appointmentId = null, int priority = 0, Guid? userId = null)
    {
        var queueEntry = await _queueService.AddToQueueAsync(patientId, appointmentId, priority);
        
        if (userId.HasValue)
        {
            await _auditService.LogAsync(userId.Value, "AddToQueue", "PatientQueue", queueEntry.Id, null, $"Added patient {patientId} to queue with number {queueEntry.QueueNumber}");
        }

        if (appointmentId.HasValue)
        {
            var appointment = await _unitOfWork.Appointments.GetByIdAsync(appointmentId.Value);
            if (appointment != null)
            {
                await _hubContext.SendQueueUpdate(appointment.DoctorId, new { Action = "PatientAdded", QueueEntry = _mapper.Map<PatientQueueDto>(queueEntry) });
            }
        }

        return _mapper.Map<PatientQueueDto>(queueEntry);
    }

    public async Task<PatientQueueDto?> GetNextInQueueAsync(Guid doctorId)
    {
        var queueEntry = await _queueService.GetNextInQueueAsync(doctorId);
        return queueEntry != null ? _mapper.Map<PatientQueueDto>(queueEntry) : null;
    }

    public async Task<PatientQueueDto> CallPatientAsync(Guid queueId, Guid receptionistId, Guid userId)
    {
        var queueEntry = await _queueService.CallPatientAsync(queueId, receptionistId);
        
        await _auditService.LogAsync(userId, "CallPatient", "PatientQueue", queueId, null, $"Called patient {queueEntry.PatientId} from queue");

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(queueEntry.AppointmentId ?? Guid.Empty);
        if (appointment != null)
        {
            await _hubContext.SendQueueUpdate(appointment.DoctorId, new { Action = "PatientCalled", QueueEntry = _mapper.Map<PatientQueueDto>(queueEntry) });
            await _hubContext.SendNotificationToUser(queueEntry.Patient.UserId, new { Title = "حان دورك", Message = "تم نداء اسمك، الرجاء التوجه إلى غرفة الطبيب." });
        }

        return _mapper.Map<PatientQueueDto>(queueEntry);
    }

    public async Task<PatientQueueDto> CompleteQueueEntryAsync(Guid queueId, Guid userId)
    {
        var queueEntry = await _queueService.CompleteQueueEntryAsync(queueId);
        
        await _auditService.LogAsync(userId, "CompleteQueueEntry", "PatientQueue", queueId, null, $"Completed queue entry for patient {queueEntry.PatientId}");

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(queueEntry.AppointmentId ?? Guid.Empty);
        if (appointment != null)
        {
            await _hubContext.SendQueueUpdate(appointment.DoctorId, new { Action = "PatientCompleted", QueueEntry = _mapper.Map<PatientQueueDto>(queueEntry) });
        }

        return _mapper.Map<PatientQueueDto>(queueEntry);
    }

    public async Task<PatientQueueDto> SkipQueueEntryAsync(Guid queueId, Guid userId)
    {
        var queueEntry = await _queueService.SkipQueueEntryAsync(queueId);
        
        await _auditService.LogAsync(userId, "SkipQueueEntry", "PatientQueue", queueId, null, $"Skipped queue entry for patient {queueEntry.PatientId}");

        var appointment = await _unitOfWork.Appointments.GetByIdAsync(queueEntry.AppointmentId ?? Guid.Empty);
        if (appointment != null)
        {
            await _hubContext.SendQueueUpdate(appointment.DoctorId, new { Action = "PatientSkipped", QueueEntry = _mapper.Map<PatientQueueDto>(queueEntry) });
        }

        return _mapper.Map<PatientQueueDto>(queueEntry);
    }

    public async Task<List<PatientQueueDto>> GetQueueForDoctorAsync(Guid doctorId)
    {
        var queue = await _queueService.GetQueueForDoctorAsync(doctorId);
        return _mapper.Map<List<PatientQueueDto>>(queue);
    }

    public async Task<int> GetQueuePositionAsync(Guid patientId)
    {
        return await _queueService.GetQueuePositionAsync(patientId);
    }
}

public class NotificationServiceApi
{
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public NotificationServiceApi(
        INotificationService notificationService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<List<NotificationDto>> GetUserNotificationsAsync(Guid userId, bool unreadOnly = false)
    {
        var notifications = await _notificationService.GetUserNotificationsAsync(userId, unreadOnly);
        return _mapper.Map<List<NotificationDto>>(notifications);
    }

    public async Task MarkAsReadAsync(Guid notificationId)
    {
        await _notificationService.MarkAsReadAsync(notificationId);
    }

    public async Task MarkAllAsReadAsync(Guid userId)
    {
        await _notificationService.MarkAllAsReadAsync(userId);
    }

    public async Task DeleteNotificationAsync(Guid userId, Guid notificationId)
    {
        await _notificationService.DeleteNotificationAsync(userId, notificationId);
    }

    public async Task DeleteAllNotificationsAsync(Guid userId)
    {
        await _notificationService.DeleteAllNotificationsAsync(userId);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId)
    {
        var notifications = await _notificationService.GetUserNotificationsAsync(userId, true);
        return notifications.Count;
    }
}
