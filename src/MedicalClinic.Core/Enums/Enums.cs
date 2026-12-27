namespace MedicalClinic.Core.Enums;

public enum UserRole
{
    Visitor = 1,
    Patient = 2,
    Doctor = 3,
    Receptionist = 4,
    Manager = 5,
    System = 6
}

public enum Gender
{
    Male = 1,
    Female = 2,
    Other = 3
}

public enum AppointmentStatus
{
    Scheduled = 1,
    Confirmed = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5,
    NoShow = 6
}

public enum AppointmentType
{
    Consultation = 1,
    FollowUp = 2,
    Emergency = 3,
    RoutineCheckup = 4,
    SpecialistReferral = 5
}

public enum MedicalRecordType
{
    Prescription = 1,
    LabResult = 2,
    ImagingReport = 3,
    ConsultationNote = 4,
    DischargeSummary = 5,
    VaccinationRecord = 6,
    AllergyRecord = 7
}

public enum PaymentStatus
{
    Pending = 1,
    Paid = 2,
    Partial = 3,
    Refunded = 4,
    Cancelled = 5
}

public enum PaymentMethod
{
    Cash = 1,
    CreditCard = 2,
    DebitCard = 3,
    Insurance = 4,
    BankTransfer = 5
}

public enum NotificationType
{
    AppointmentReminder = 1,
    AppointmentConfirmation = 2,
    AppointmentCancellation = 3,
    PrescriptionReady = 4,
    LabResultAvailable = 5,
    PaymentDue = 6,
    SystemAnnouncement = 7
}

public enum QueueStatus
{
    Waiting = 1,
    Called = 2,
    InProgress = 3,
    Completed = 4,
    Skipped = 5
}