# نظام إدارة العيادة الطبية - Medical Clinic Management System

## 1. مقدمة وشرح فكرة المشروع

### وصف النظام
نظام إدارة العيادة الطبية هو تطبيق ويب شامل (Web API) مصمم لإدارة جميع عمليات العيادة الطبية بكفاءة وفعالية. يوفر النظام واجهة برمجة تطبيقات (API) كاملة تدعم ست أدوار مختلفة مع نظام صلاحيات متقدم، وإدارة المواعيد، والسجلات الطبية، والوصفات الطبية، والمدفوعات، ونظام طوابير المرضى، والإشعارات الفورية.

### الأهداف الرئيسية
1. **أتمتة العمليات**: تحويل العمليات اليدوية إلى عمليات رقمية مؤتمتة
2. **إدارة المواعيد**: نظام متكامل لحجز وإدارة وتتبع المواعيد
3. **السجلات الطبية الإلكترونية**: توثيق شامل للسجلات الطبية والوصفات والتحاليل
4. **إدارة الطوابير**: نظام طوابير ذكي لإدارة تدفق المرضى
5. **الإشعارات الفورية**: إشعارات لحظية عبر SignalR لجميع الأحداث المهمة
6. **التقارير والإحصائيات**: لوحات معلومات تفاعلية للإدارة والأطباء
7. **الأمان والامتثال**: نظام مصادقة JWT مع تدقيق شامل للعمليات

### الأدوار الستة في النظام

| الدور | الوصف | الصلاحيات الرئيسية |
|--------|--------|-------------------|
| **Visitor (زائر)** | مستخدم غير مسجل | تصفح المعلومات العامة، تسجيل حساب جديد |
| **Patient (مريض)** | مريض مسجل في العيادة | حجز المواعيد، عرض السجلات الطبية، الوصفات، المدفوعات، استلام الإشعارات |
| **Doctor (طبيب)** | طبيب يعمل في العيادة | إدارة المواعيد، إنشاء السجلات الطبية، كتابة الوصفات، عرض طابور المرضى، إدارة الجدول الزمني |
| **Receptionist (موظف استقبال)** | موظف استقبال | إدارة المواعيد، تسجيل المرضى، إدارة الطوابير، معالجة المدفوعات |
| **Manager (مدير)** | مدير العيادة | إدارة شاملة لجميع الكيانات، التقارير، إعدادات النظام، إدارة المستخدمين |
| **System (نظام)** | حساب النظام | عمليات النظام التلقائية، المهام المجدولة، الصيانة |

---

## 2. المخططات الهندسية

### 2.1 مخطط حالات الاستخدام (Use Case Diagram)

```mermaid
useCaseDiagram
    left to right direction
    
    actor Visitor
    actor Patient
    actor Doctor
    actor Receptionist
    actor Manager
    actor System
    
    package "Authentication" {
        usecase "Register" as UC1
        usecase "Login" as UC2
        usecase "Refresh Token" as UC3
        usecase "Logout" as UC4
        usecase "Change Password" as UC5
        usecase "Update Profile" as UC6
    }
    
    package "Patient Management" {
        usecase "Create Patient Profile" as UC7
        usecase "View Patient Profile" as UC8
        usecase "Update Patient Profile" as UC9
        usecase "View Medical Records" as UC10
        usecase "View Prescriptions" as UC11
        usecase "View Payments" as UC12
        usecase "View Appointments" as UC13
    }
    
    package "Doctor Management" {
        usecase "Create Doctor Profile" as UC14
        usecase "View Doctor Profile" as UC15
        usecase "Update Doctor Profile" as UC16
        usecase "Manage Schedule" as UC17
        usecase "Manage Availability" as UC18
        usecase "View Appointments" as UC19
        usecase "Create Medical Records" as UC20
        usecase "Create Prescriptions" as UC21
        usecase "View Queue" as UC22
        usecase "Dashboard" as UC23
    }
    
    package "Appointment Management" {
        usecase "Create Appointment" as UC24
        usecase "View Appointment" as UC25
        usecase "Update Appointment" as UC26
        usecase "Cancel Appointment" as UC27
        usecase "View Available Slots" as UC28
        usecase "Dashboard Stats" as UC29
    }
    
    package "Medical Records" {
        usecase "Create Medical Record" as UC30
        usecase "View Medical Record" as UC31
        usecase "List Medical Records" as UC32
        usecase "Delete Medical Record" as UC33
    }
    
    package "Prescriptions" {
        usecase "Create Prescription" as UC34
        usecase "View Prescription" as UC35
        usecase "List Prescriptions" as UC36
        usecase "Fulfill Prescription" as UC37
        usecase "Delete Prescription" as UC38
    }
    
    package "Payments" {
        usecase "Create Payment" as UC39
        usecase "View Payment" as UC40
        usecase "List Payments" as UC41
        usecase "Process Payment" as UC42
        usecase "Refund Payment" as UC43
    }
    
    package "Queue Management" {
        usecase "Add to Queue" as UC44
        usecase "Get Next in Queue" as UC45
        usecase "Call Patient" as UC46
        usecase "Complete Queue Entry" as UC47
        usecase "Skip Queue Entry" as UC48
        usecase "View Queue" as UC49
        usecase "Get Queue Position" as UC50
    }
    
    package "Notifications" {
        usecase "View Notifications" as UC51
        usecase "Mark as Read" as UC52
        usecase "Mark All as Read" as UC53
    }
    
    package "Insurance" {
        usecase "Create Insurance" as UC54
        usecase "View Insurance" as UC55
        usecase "List Insurances" as UC56
    }
    
    package "System Settings" {
        usecase "View Public Settings" as UC57
        usecase "View All Settings" as UC58
        usecase "Update Setting" as UC59
    }
    
    package "Audit Logs" {
        usecase "View Audit Logs" as UC60
    }
    
    Visitor --> UC1
    Visitor --> UC2
    
    Patient --> UC2
    Patient --> UC3
    Patient --> UC4
    Patient --> UC5
    Patient --> UC6
    Patient --> UC8
    Patient --> UC9
    Patient --> UC10
    Patient --> UC11
    Patient --> UC12
    Patient --> UC13
    Patient --> UC24
    Patient --> UC25
    Patient --> UC27
    Patient --> UC28
    Patient --> UC31
    Patient --> UC35
    Patient --> UC40
    Patient --> UC50
    Patient --> UC51
    Patient --> UC52
    Patient --> UC53
    
    Doctor --> UC2
    Doctor --> UC3
    Doctor --> UC4
    Doctor --> UC5
    Doctor --> UC6
    Doctor --> UC15
    Doctor --> UC16
    Doctor --> UC17
    Doctor --> UC18
    Doctor --> UC19
    Doctor --> UC20
    Doctor --> UC21
    Doctor --> UC22
    Doctor --> UC23
    Doctor --> UC25
    Doctor --> UC26
    Doctor --> UC30
    Doctor --> UC31
    Doctor --> UC32
    Doctor --> UC33
    Doctor --> UC34
    Doctor --> UC35
    Doctor --> UC36
    Doctor --> UC38
    Doctor --> UC45
    Doctor --> UC47
    Doctor --> UC48
    Doctor --> UC49
    
    Receptionist --> UC2
    Receptionist --> UC3
    Receptionist --> UC4
    Receptionist --> UC5
    Receptionist --> UC6
    Receptionist --> UC7
    Receptionist --> UC8
    Receptionist --> UC9
    Receptionist --> UC24
    Receptionist --> UC25
    Receptionist --> UC26
    Receptionist --> UC27
    Receptionist --> UC39
    Receptionist --> UC40
    Receptionist --> UC41
    Receptionist --> UC42
    Receptionist --> UC44
    Receptionist --> UC46
    Receptionist --> UC47
    Receptionist --> UC48
    Receptionist --> UC49
    
    Manager --> UC2
    Manager --> UC3
    Manager --> UC4
    Manager --> UC5
    Manager --> UC6
    Manager --> UC7
    Manager --> UC8
    Manager --> UC9
    Manager --> UC14
    Manager --> UC15
    Manager --> UC16
    Manager --> UC17
    Manager --> UC18
    Manager --> UC24
    Manager --> UC25
    Manager --> UC26
    Manager --> UC27
    Manager --> UC29
    Manager --> UC30
    Manager --> UC31
    Manager --> UC32
    Manager --> UC33
    Manager --> UC34
    Manager --> UC35
    Manager --> UC36
    Manager --> UC37
    Manager --> UC38
    Manager --> UC39
    Manager --> UC40
    Manager --> UC41
    Manager --> UC42
    Manager --> UC43
    Manager --> UC44
    Manager --> UC45
    Manager --> UC46
    Manager --> UC47
    Manager --> UC48
    Manager --> UC49
    Manager --> UC51
    Manager --> UC52
    Manager --> UC53
    Manager --> UC54
    Manager --> UC55
    Manager --> UC56
    Manager --> UC57
    Manager --> UC58
    Manager --> UC59
    Manager --> UC60
    
    System --> UC1
    System --> UC2
    System --> UC3
    System --> UC54
    System --> UC55
    System --> UC56
    System --> UC57
    System --> UC58
    System --> UC59
    System --> UC60
```

### 2.2 مخطط الكيانات والعلاقات (ERD)

```mermaid
erDiagram
    USER ||--o{ PATIENT : "has profile"
    USER ||--o{ DOCTOR : "has profile"
    USER ||--o{ RECEPTIONIST : "has profile"
    USER ||--o{ MANAGER : "has profile"
    USER ||--o{ NOTIFICATION : "receives"
    USER ||--o{ AUDIT_LOG : "performs"
    
    PATIENT ||--o{ APPOINTMENT : "has"
    PATIENT ||--o{ MEDICAL_RECORD : "has"
    PATIENT ||--o{ PRESCRIPTION : "has"
    PATIENT ||--o{ PAYMENT : "makes"
    PATIENT ||--o{ PATIENT_QUEUE : "in"
    PATIENT }|--o{ INSURANCE : "primary"
    PATIENT }|--o{ INSURANCE : "secondary"
    
    DOCTOR ||--o{ APPOINTMENT : "has"
    DOCTOR ||--o{ MEDICAL_RECORD : "creates"
    DOCTOR ||--o{ PRESCRIPTION : "prescribes"
    DOCTOR ||--o{ DOCTOR_SCHEDULE : "has"
    DOCTOR ||--o{ DOCTOR_AVAILABILITY : "has"
    
    RECEPTIONIST ||--o{ APPOINTMENT : "manages"
    RECEPTIONIST ||--o{ PAYMENT : "processes"
    RECEPTIONIST ||--o{ PATIENT_QUEUE : "manages"
    
    MANAGER ||--o{ DOCTOR : "manages"
    MANAGER ||--o{ RECEPTIONIST : "manages"
    MANAGER ||--o{ SYSTEM_SETTING : "configures"
    
    APPOINTMENT ||--o{ MEDICAL_RECORD : "generates"
    APPOINTMENT ||--o{ PRESCRIPTION : "generates"
    APPOINTMENT ||--o{ PAYMENT : "pays for"
    APPOINTMENT ||--o| PATIENT_QUEUE : "has"
    APPOINTMENT }|--o{ INSURANCE : "paid by"
    
    INSURANCE ||--o{ PATIENT : "covers (primary)"
    INSURANCE ||--o{ PATIENT : "covers (secondary)"
    
    USER {
        guid Id PK
        string FirstName
        string LastName
        string Email UK
        string PasswordHash
        string PhoneNumber
        enum Gender
        datetime DateOfBirth
        string Address
        string ProfileImageUrl
        enum Role
        bool IsActive
        bool EmailConfirmed
        datetime LastLoginAt
        string RefreshToken
        datetime RefreshTokenExpiryTime
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    PATIENT {
        guid Id PK
        guid UserId FK UK
        string PatientNumber UK
        string BloodType
        string Allergies
        string ChronicConditions
        string CurrentMedications
        string EmergencyContactName
        string EmergencyContactPhone
        string EmergencyContactRelation
        guid PrimaryInsuranceId FK
        guid SecondaryInsuranceId FK
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    DOCTOR {
        guid Id PK
        guid UserId FK UK
        string LicenseNumber UK
        string Specialization
        string SubSpecialization
        int YearsOfExperience
        string Bio
        string Education
        string Certifications
        string Languages
        decimal ConsultationFee
        decimal FollowUpFee
        bool IsAvailable
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    RECEPTIONIST {
        guid Id PK
        guid UserId FK UK
        string EmployeeNumber UK
        datetime HireDate
        decimal Salary
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    MANAGER {
        guid Id PK
        guid UserId FK UK
        string EmployeeNumber UK
        datetime HireDate
        decimal Salary
        string Department
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    INSURANCE {
        guid Id PK
        string Name
        string PolicyNumber UK
        string ProviderName
        string ProviderPhone
        decimal CoveragePercentage
        decimal MaxCoverageAmount
        datetime ExpiryDate
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    DOCTOR_SCHEDULE {
        guid Id PK
        guid DoctorId FK
        enum DayOfWeek
        time StartTime
        time EndTime
        int SlotDurationMinutes
        int MaxAppointmentsPerSlot
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    DOCTOR_AVAILABILITY {
        guid Id PK
        guid DoctorId FK
        date Date
        time StartTime
        time EndTime
        bool IsAvailable
        string Notes
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    APPOINTMENT {
        guid Id PK
        guid PatientId FK
        guid DoctorId FK
        guid ReceptionistId FK
        datetime AppointmentDateTime
        int DurationMinutes
        enum AppointmentType
        enum AppointmentStatus
        string ChiefComplaint
        string Notes
        decimal Fee
        guid PaidByInsuranceId FK
        datetime ConfirmedAt
        datetime StartedAt
        datetime CompletedAt
        datetime CancelledAt
        string CancellationReason
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    MEDICAL_RECORD {
        guid Id PK
        guid PatientId FK
        guid DoctorId FK
        guid AppointmentId FK
        enum MedicalRecordType
        string Title
        string Description
        string Diagnosis
        string TreatmentPlan
        string Attachments
        bool IsConfidential
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    PRESCRIPTION {
        guid Id PK
        guid PatientId FK
        guid DoctorId FK
        guid AppointmentId FK
        string MedicationName
        string Dosage
        string Frequency
        int DurationDays
        string Instructions
        datetime PrescribedDate
        datetime StartDate
        datetime EndDate
        bool IsActive
        bool IsFulfilled
        datetime FulfilledAt
        string PharmacyNotes
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    PAYMENT {
        guid Id PK
        guid PatientId FK
        guid AppointmentId FK
        guid ReceptionistId FK
        decimal Amount
        decimal InsuranceCoveredAmount
        decimal PatientPaidAmount
        enum PaymentMethod
        enum PaymentStatus
        string TransactionId
        string Notes
        datetime PaidAt
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    PATIENT_QUEUE {
        guid Id PK
        guid PatientId FK
        guid AppointmentId FK
        guid ReceptionistId FK
        int QueueNumber
        enum QueueStatus
        datetime CalledAt
        datetime StartedAt
        datetime CompletedAt
        string Notes
        int Priority
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    NOTIFICATION {
        guid Id PK
        guid UserId FK
        enum NotificationType
        string Title
        string Message
        bool IsRead
        datetime ReadAt
        string ActionUrl
        guid RelatedEntityId
        string RelatedEntityType
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    SYSTEM_SETTING {
        guid Id PK
        string Key UK
        string Value
        string Description
        bool IsPublic
        guid ManagerId FK
        datetime CreatedAt
        datetime UpdatedAt
        bool IsDeleted
    }
    
    AUDIT_LOG {
        guid Id PK
        guid UserId FK
        string Action
        string EntityType
        guid EntityId
        string OldValues
        string NewValues
        string IpAddress
        string UserAgent
        datetime CreatedAt
    }
```

### 2.3 مخطط الجداول مع المفاتيح الأساسية والأجنبية (Table Diagram)

#### جدول المستخدمين (Users)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| FirstName | nvarchar(100) | | الاسم الأول |
| LastName | nvarchar(100) | | الاسم الأخير |
| Email | nvarchar(255) | UK | البريد الإلكتروني (فريد) |
| PasswordHash | nvarchar(500) | | كلمة المرور المشفرة |
| PhoneNumber | nvarchar(20) | | رقم الهاتف |
| Gender | int | | الجنس (1: ذكر، 2: أنثى، 3: آخر) |
| DateOfBirth | datetime2 | | تاريخ الميلاد |
| Address | nvarchar(500) | | العنوان |
| ProfileImageUrl | nvarchar(500) | | رابط الصورة الشخصية |
| Role | int | | الدور (1-6) |
| IsActive | bit | | نشط/غير نشط |
| EmailConfirmed | bit | | تأكيد البريد |
| LastLoginAt | datetime2 | | آخر تسجيل دخول |
| RefreshToken | nvarchar(max) | | رمز التحديث |
| RefreshTokenExpiryTime | datetime2 | | انتهاء صلاحية رمز التحديث |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول المرضى (Patients)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| UserId | uniqueidentifier | FK, UK | مرجع للمستخدم |
| PatientNumber | nvarchar(50) | UK | رقم المريض |
| BloodType | nvarchar(20) | | فصيلة الدم |
| Allergies | nvarchar(1000) | | الحساسيات |
| ChronicConditions | nvarchar(1000) | | الأمراض المزمنة |
| CurrentMedications | nvarchar(1000) | | الأدوية الحالية |
| EmergencyContactName | nvarchar(500) | | اسم جهة الطوارئ |
| EmergencyContactPhone | nvarchar(20) | | هاتف جهة الطوارئ |
| EmergencyContactRelation | nvarchar(100) | | علاقة جهة الطوارئ |
| PrimaryInsuranceId | uniqueidentifier | FK | التأمين الأساسي |
| SecondaryInsuranceId | uniqueidentifier | FK | التأمين الثانوي |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول الأطباء (Doctors)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| UserId | uniqueidentifier | FK, UK | مرجع للمستخدم |
| LicenseNumber | nvarchar(50) | UK | رقم الترخيص الطبي |
| Specialization | nvarchar(100) | | التخصص |
| SubSpecialization | nvarchar(100) | | التخصص الدقيق |
| YearsOfExperience | int | | سنوات الخبرة |
| Bio | nvarchar(2000) | | السيرة الذاتية |
| Education | nvarchar(500) | | التعليم |
| Certifications | nvarchar(500) | | الشهادات |
| Languages | nvarchar(500) | | اللغات |
| ConsultationFee | decimal(10,2) | | رسوم الاستشارة |
| FollowUpFee | decimal(10,2) | | رسوم المتابعة |
| IsAvailable | bit | | متاح/غير متاح |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول المواعيد (Appointments)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| PatientId | uniqueidentifier | FK | مرجع للمريض |
| DoctorId | uniqueidentifier | FK | مرجع للطبيب |
| ReceptionistId | uniqueidentifier | FK | مرجع لموظف الاستقبال |
| AppointmentDateTime | datetime2 | | تاريخ ووقت الموعد |
| DurationMinutes | int | | المدة بالدقائق |
| AppointmentType | int | | نوع الموعد (1-5) |
| AppointmentStatus | int | | حالة الموعد (1-6) |
| ChiefComplaint | nvarchar(1000) | | الشكوى الرئيسية |
| Notes | nvarchar(1000) | | ملاحظات |
| Fee | decimal(10,2) | | الرسوم |
| PaidByInsuranceId | uniqueidentifier | FK | مرجع للتأمين |
| ConfirmedAt | datetime2 | | تاريخ التأكيد |
| StartedAt | datetime2 | | تاريخ البدء |
| CompletedAt | datetime2 | | تاريخ الإكمال |
| CancelledAt | datetime2 | | تاريخ الإلغاء |
| CancellationReason | nvarchar(500) | | سبب الإلغاء |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول السجلات الطبية (MedicalRecords)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| PatientId | uniqueidentifier | FK | مرجع للمريض |
| DoctorId | uniqueidentifier | FK | مرجع للطبيب |
| AppointmentId | uniqueidentifier | FK | مرجع للموعد |
| MedicalRecordType | int | | نوع السجل (1-7) |
| Title | nvarchar(200) | | العنوان |
| Description | nvarchar(5000) | | الوصف |
| Diagnosis | nvarchar(2000) | | التشخيص |
| TreatmentPlan | nvarchar(2000) | | خطة العلاج |
| Attachments | nvarchar(1000) | | المرفقات |
| IsConfidential | bit | | سري/غير سري |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول الوصفات الطبية (Prescriptions)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| PatientId | uniqueidentifier | FK | مرجع للمريض |
| DoctorId | uniqueidentifier | FK | مرجع للطبيب |
| AppointmentId | uniqueidentifier | FK | مرجع للموعد |
| MedicationName | nvarchar(200) | | اسم الدواء |
| Dosage | nvarchar(100) | | الجرعة |
| Frequency | nvarchar(100) | | التكرار |
| DurationDays | int | | المدة بالأيام |
| Instructions | nvarchar(1000) | | التعليمات |
| PrescribedDate | datetime2 | | تاريخ الوصفة |
| StartDate | datetime2 | | تاريخ البدء |
| EndDate | datetime2 | | تاريخ الانتهاء |
| IsActive | bit | | نشط/غير نشط |
| IsFulfilled | bit | | تم صرفه/لم يتم صرفه |
| FulfilledAt | datetime2 | | تاريخ الصرف |
| PharmacyNotes | nvarchar(500) | | ملاحظات الصيدلية |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول المدفوعات (Payments)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| PatientId | uniqueidentifier | FK | مرجع للمريض |
| AppointmentId | uniqueidentifier | FK | مرجع للموعد |
| ReceptionistId | uniqueidentifier | FK | مرجع لموظف الاستقبال |
| Amount | decimal(10,2) | | المبلغ الإجمالي |
| InsuranceCoveredAmount | decimal(10,2) | | المبلغ المغطى بالتأمين |
| PatientPaidAmount | decimal(10,2) | | المبلغ المدفوع من المريض |
| PaymentMethod | int | | طريقة الدفع (1-5) |
| PaymentStatus | int | | حالة الدفع (1-5) |
| TransactionId | nvarchar(100) | | معرف المعاملة |
| Notes | nvarchar(500) | | ملاحظات |
| PaidAt | datetime2 | | تاريخ الدفع |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول طابور المرضى (PatientQueues)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| PatientId | uniqueidentifier | FK | مرجع للمريض |
| AppointmentId | uniqueidentifier | FK | مرجع للموعد |
| ReceptionistId | uniqueidentifier | FK | مرجع لموظف الاستقبال |
| QueueNumber | int | | رقم الطابور |
| QueueStatus | int | | حالة الطابور (1-5) |
| CalledAt | datetime2 | | تاريخ النداء |
| StartedAt | datetime2 | | تاريخ البدء |
| CompletedAt | datetime2 | | تاريخ الإكمال |
| Notes | nvarchar(500) | | ملاحظات |
| Priority | int | | الأولوية |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

#### جدول الإشعارات (Notifications)
| العمود | النوع | المفتاح | وصف |
|--------|-------|---------|------|
| Id | uniqueidentifier | PK | معرف فريد |
| UserId | uniqueidentifier | FK | مرجع للمستخدم |
| NotificationType | int | | نوع الإشعار (1-7) |
| Title | nvarchar(200) | | العنوان |
| Message | nvarchar(1000) | | الرسالة |
| IsRead | bit | | مقروء/غير مقروء |
| ReadAt | datetime2 | | تاريخ القراءة |
| ActionUrl | nvarchar(500) | | رابط الإجراء |
| RelatedEntityId | uniqueidentifier | | معرف الكيان المرتبط |
| RelatedEntityType | nvarchar(50) | | نوع الكيان المرتبط |
| CreatedAt | datetime2 | | تاريخ الإنشاء |
| UpdatedAt | datetime2 | | تاريخ التحديث |
| IsDeleted | bit | | محذوف منطقياً |
| DeletedAt | datetime2 | | تاريخ الحذف |

---

## 3. قائمة كاملة بجميع الـ APIs (Endpoints)

### 3.1 Authentication APIs

| Method | Endpoint | Role | Description | Request Body | Response |
|--------|----------|------|-------------|--------------|----------|
| POST | `/api/auth/register` | Visitor | تسجيل مستخدم جديد | `RegisterDto` | `AuthResponseDto` |
| POST | `/api/auth/login` | Visitor | تسجيل الدخول | `LoginDto` | `AuthResponseDto` |
| POST | `/api/auth/refresh-token` | Visitor | تجديد التوكن | `RefreshTokenDto` | `AuthResponseDto` |
| POST | `/api/auth/logout` | All | تسجيل الخروج | - | `ApiResponseDto` |
| GET | `/api/auth/me` | All | الحصول على بيانات المستخدم الحالي | - | `UserDto` |
| PUT | `/api/auth/profile` | All | تحديث الملف الشخصي | `UpdateProfileDto` | `UserDto` |
| PUT | `/api/auth/change-password` | All | تغيير كلمة المرور | `ChangePasswordDto` | `ApiResponseDto` |

**مثال Register Request:**
```json
{
  "firstName": "أحمد",
  "lastName": "محمد",
  "email": "ahmed@example.com",
  "password": "SecurePass123",
  "confirmPassword": "SecurePass123",
  "phoneNumber": "+966501234567",
  "gender": 1,
  "dateOfBirth": "1990-01-15T00:00:00Z",
  "address": "الرياض، المملكة العربية السعودية",
  "role": 2
}
```

**مثال Login Request:**
```json
{
  "email": "ahmed@example.com",
  "password": "SecurePass123",
  "rememberMe": true
}
```

**مثال Auth Response:**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2ggdG9rZW4...",
  "expiresAt": "2024-01-15T11:30:00Z",
  "user": {
    "id": "11111111-1111-1111-1111-111111111111",
    "firstName": "أحمد",
    "lastName": "محمد",
    "email": "ahmed@example.com",
    "phoneNumber": "+966501234567",
    "gender": 1,
    "dateOfBirth": "1990-01-15T00:00:00Z",
    "address": "الرياض، المملكة العربية السعودية",
    "role": 2,
    "isActive": true,
    "emailConfirmed": true,
    "fullName": "أحمد محمد"
  }
}
```

### 3.2 Patient APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/patients` | Manager, Receptionist, System | إنشاء ملف مريض |
| GET | `/api/patients/{id}` | Patient (own), Doctor, Receptionist, Manager, System | الحصول على ملف مريض |
| GET | `/api/patients/me` | Patient | الحصول على ملفي الشخصي |
| GET | `/api/patients` | Manager, Receptionist, Doctor, System | قائمة المرضى (مع بحث وتقسيم صفحات) |
| PUT | `/api/patients/{id}` | Manager, Receptionist, Patient (own), System | تحديث ملف مريض |
| DELETE | `/api/patients/{id}` | Manager, System | حذف مريض |
| GET | `/api/patients/{patientId}/appointments` | Patient (own), Doctor, Receptionist, Manager, System | مواعيد مريض |
| GET | `/api/patients/{patientId}/medical-records` | Patient (own), Doctor, Manager, System | سجلات طبية لمريض |
| GET | `/api/patients/{patientId}/prescriptions` | Patient (own), Doctor, Manager, System | وصفات طبية لمريض |
| GET | `/api/patients/{patientId}/payments` | Patient (own), Receptionist, Manager, System | مدفوعات مريض |

**مثال Create Patient Request:**
```json
{
  "userId": "66666666-6666-6666-6666-666666666666",
  "patientNumber": "PAT-2024-003",
  "bloodType": "B+",
  "allergies": "لا يوجد",
  "chronicConditions": "السكري",
  "currentMedications": "Metformin 500mg",
  "emergencyContactName": "سارة أحمد",
  "emergencyContactPhone": "+966507654321",
  "emergencyContactRelation": "زوجة",
  "primaryInsuranceId": "11111111-2222-3333-4444-555555555555"
}
```

### 3.3 Doctor APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/doctors` | Manager, System | إنشاء ملف طبيب |
| GET | `/api/doctors/{id}` | All | الحصول على ملف طبيب |
| GET | `/api/doctors/me` | Doctor | الحصول على ملفي الشخصي |
| GET | `/api/doctors` | All | قائمة الأطباء (مع فلاتر) |
| PUT | `/api/doctors/{id}` | Manager, Doctor (own), System | تحديث ملف طبيب |
| DELETE | `/api/doctors/{id}` | Manager, System | حذف طبيب |
| POST | `/api/doctors/schedules` | Manager, Doctor, System | إضافة جدول زمني |
| PUT | `/api/doctors/schedules/{id}` | Manager, Doctor, System | تحديث جدول زمني |
| DELETE | `/api/doctors/schedules/{id}` | Manager, Doctor, System | حذف جدول زمني |
| POST | `/api/doctors/availabilities` | Manager, Doctor, System | إضافة توفر |
| DELETE | `/api/doctors/availabilities/{id}` | Manager, Doctor, System | حذف توفر |
| GET | `/api/doctors/{doctorId}/appointments` | Manager, Doctor (own), Receptionist, System | مواعيد طبيب |
| GET | `/api/doctors/{doctorId}/dashboard` | Manager, Doctor (own), System | لوحة معلومات طبيب |

**مثال Create Doctor Request:**
```json
{
  "userId": "33333333-3333-3333-3333-333333333333",
  "licenseNumber": "MED-2024-001",
  "specialization": "أمراض قلب",
  "subSpecialization": "قسطرة قلبية",
  "yearsOfExperience": 15,
  "bio": "استشاري أمراض قلب وقسطرة",
  "education": "بورد عربي في أمراض القلب",
  "certifications": "FACC, FSCAI",
  "languages": "العربية، الإنجليزية",
  "consultationFee": 600,
  "followUpFee": 350
}
```

**مثال Create Schedule Request:**
```json
{
  "doctorId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "dayOfWeek": 1,
  "startTime": "09:00:00",
  "endTime": "14:00:00",
  "slotDurationMinutes": 30,
  "maxAppointmentsPerSlot": 1
}
```

### 3.4 Appointment APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/appointments` | Patient, Receptionist, Manager, System | إنشاء موعد |
| GET | `/api/appointments/{id}` | Patient (own), Doctor (own), Receptionist, Manager, System | الحصول على موعد |
| GET | `/api/appointments` | Manager, Receptionist, Doctor, System | قائمة المواعيد (مع فلاتر) |
| PUT | `/api/appointments/{id}` | Manager, Receptionist, Doctor, System | تحديث موعد |
| DELETE | `/api/appointments/{id}` | Manager, Receptionist, System | إلغاء/حذف موعد |
| GET | `/api/appointments/doctor/{doctorId}/available-slots` | All | المواعيد المتاحة لطبيب في يوم معين |
| GET | `/api/appointments/dashboard` | Manager, Receptionist, System | لوحة معلومات عامة |
| GET | `/api/appointments/doctor/{doctorId}/dashboard` | Manager, Doctor (own), System | لوحة معلومات طبيب |

**مثال Create Appointment Request:**
```json
{
  "patientId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
  "doctorId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "receptionistId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
  "appointmentDateTime": "2024-01-20T10:30:00Z",
  "durationMinutes": 30,
  "type": 1,
  "chiefComplaint": "ألم في الصدر وضيق تنفس",
  "notes": "مريض لديه تاريخ مرضي للقلب",
  "insuranceId": "11111111-2222-3333-4444-555555555555"
}
```

**مثال Update Appointment Request:**
```json
{
  "appointmentDateTime": "2024-01-20T11:00:00Z",
  "status": 2,
  "notes": "تم تأكيد الموعد"
}
```

**مثال Available Slots Response:**
```json
{
  "success": true,
  "data": [
    {
      "startTime": "2024-01-20T09:00:00Z",
      "endTime": "2024-01-20T09:30:00Z",
      "isAvailable": true
    },
    {
      "startTime": "2024-01-20T09:30:00Z",
      "endTime": "2024-01-20T10:00:00Z",
      "isAvailable": false
    }
  ]
}
```

### 3.5 Medical Record APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/medical-records` | Doctor, Manager, System | إنشاء سجل طبي |
| GET | `/api/medical-records/{id}` | Patient (own), Doctor, Manager, System | الحصول على سجل طبي |
| GET | `/api/medical-records` | Manager, Doctor, System | قائمة السجلات الطبية (مع فلاتر) |
| DELETE | `/api/medical-records/{id}` | Doctor (own), Manager, System | حذف سجل طبي |

**مثال Create Medical Record Request:**
```json
{
  "patientId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
  "doctorId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "appointmentId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "type": 4,
  "title": "استشارة قلبية",
  "description": "المريض يشكو من ألم في الصدر منذ 3 أيام، يزداد مع الجهد",
  "diagnosis": "ذبحة صدرية مستقرة",
  "treatmentPlan": "إعطاء نيتريت تحت اللسان، بدء حاصرات بيتا، تحويل لقسطرة تشخيصية",
  "attachments": "ecg_report.pdf",
  "isConfidential": false
}
```

### 3.6 Prescription APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/prescriptions` | Doctor, Manager, System | إنشاء وصفة طبية |
| GET | `/api/prescriptions/{id}` | Patient (own), Doctor, Manager, System | الحصول على وصفة طبية |
| GET | `/api/prescriptions` | Manager, Doctor, System | قائمة الوصفات (مع فلاتر) |
| POST | `/api/prescriptions/{id}/fulfill` | Manager, System | صرف الوصفة |
| DELETE | `/api/prescriptions/{id}` | Doctor (own), Manager, System | حذف وصفة طبية |

**مثال Create Prescription Request:**
```json
{
  "patientId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
  "doctorId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
  "appointmentId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "medicationName": "Aspirin 100mg",
  "dosage": "100mg",
  "frequency": "مرة يومياً",
  "durationDays": 30,
  "instructions": "تؤخذ بعد الطعام مع كوب ماء",
  "startDate": "2024-01-15T00:00:00Z"
}
```

### 3.7 Payment APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/payments` | Manager, Receptionist, System | إنشاء دفعة |
| GET | `/api/payments/{id}` | Patient (own), Manager, Receptionist, System | الحصول على دفعة |
| GET | `/api/payments` | Manager, Receptionist, System | قائمة المدفوعات (مع فلاتر) |
| POST | `/api/payments/{id}/process` | Manager, Receptionist, System | معالجة دفعة |
| POST | `/api/payments/{id}/refund` | Manager, System | استرداد دفعة |

**مثال Create Payment Request:**
```json
{
  "patientId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
  "appointmentId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "amount": 500.00,
  "insuranceCoveredAmount": 400.00,
  "patientPaidAmount": 100.00,
  "method": 4,
  "transactionId": "TXN-2024-001234",
  "notes": "دفع جزئي عبر التأمين"
}
```

**مثال Process Payment Request:**
```json
{
  "status": 2,
  "transactionId": "TXN-2024-001234"
}
```

### 3.8 Queue APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/queue` | Manager, Receptionist, System | إضافة مريض للطابور |
| GET | `/api/queue/doctor/{doctorId}/next` | Manager, Doctor (own), Receptionist, System | المريض التالي في الطابور |
| POST | `/api/queue/{queueId}/call` | Manager, Receptionist, System | نداء مريض |
| POST | `/api/queue/{queueId}/complete` | Manager, Doctor, Receptionist, System | إكمال دخول طابور |
| POST | `/api/queue/{queueId}/skip` | Manager, Doctor, Receptionist, System | تخطي مريض |
| GET | `/api/queue/doctor/{doctorId}` | Manager, Doctor (own), Receptionist, System | طابور طبيب |
| GET | `/api/queue/patient/{patientId}/position` | Patient (own), Manager, Receptionist, System | موقع مريض في الطابور |

**مثال Add to Queue Request:**
```json
{
  "patientId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
  "appointmentId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
  "priority": 1
}
```

### 3.9 Notification APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| GET | `/api/notifications` | All | إشعارات المستخدم |
| GET | `/api/notifications/unread-count` | All | عدد الإشعارات غير المقروءة |
| POST | `/api/notifications/{notificationId}/read` | All | تحديد إشعار كمقروء |
| POST | `/api/notifications/read-all` | All | تحديد جميع الإشعارات كمقروءة |

### 3.10 Insurance APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| POST | `/api/insurance` | Manager, System | إنشاء تأمين |
| GET | `/api/insurance/{id}` | Manager, System | الحصول على تأمين |
| GET | `/api/insurance` | Manager, System | قائمة التأمينات |

### 3.11 System Settings APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| GET | `/api/systemsettings` | Public | الإعدادات العامة |
| GET | `/api/systemsettings/all` | Manager, System | جميع الإعدادات |
| GET | `/api/systemsettings/{key}` | Manager, System | إعداد محدد |
| PUT | `/api/systemsettings/{key}` | Manager, System | تحديث إعداد |

### 3.12 Audit Log APIs

| Method | Endpoint | Role | Description |
|--------|----------|------|-------------|
| GET | `/api/auditlogs` | Manager, System | سجلات التدقيق (مع فلاتر) |

---

## 4. المكتبات والتقنيات المستخدمة

### 4.1 ASP.NET Core 8.0
**الدور**: إطار العمل الرئيسي لبناء Web API
- **الميزات المستخدمة**: Dependency Injection، Middleware Pipeline، Controllers، Model Binding، Validation، Routing
- **الإصدار**: 8.0 (LTS)

### 4.2 Entity Framework Core 8.0
**الدور**: ORM للوصول إلى قاعدة البيانات
- **الحزم المستخدمة**:
  - `Microsoft.EntityFrameworkCore.SqlServer`: موفر SQL Server
  - `Microsoft.EntityFrameworkCore.Tools`: أدوات سطر الأوامر للهجرات
- **الميزات**: Code-First Mappings، LINQ Queries، Change Tracking، Migrations، Global Query Filters (Soft Delete)

### 4.3 ASP.NET Core Identity / JWT Authentication
**الدور**: المصادقة والترخيص
- **الحزم**: `Microsoft.AspNetCore.Authentication.JwtBearer`
- **التنفيذ المخصص**: 
  - `JwtService`: توليد وتحقق من JWT Tokens
  - `PasswordService`: تشفير كلمات المرور باستخدام BCrypt
  - Claims-based Authorization مع Roles
  - Refresh Token Rotation

### 4.4 Swashbuckle.AspNetCore (Swagger/OpenAPI)
**الدور**: توثيق API التفاعلي
- **الإصدار**: 6.5.0
- **الميزات**: Swagger UI، OpenAPI 3.0، XML Comments، JWT Auth في Swagger، Enum Schema Filter

### 4.5 SignalR
**الدور**: الاتصالات الفورية (Real-time)
- **الحزمة**: `Microsoft.AspNetCore.SignalR`
- **الاستخدام**: 
  - `NotificationHub`: Hub للإشعارات الفورية
  - Groups لكل مستخدم، طبيب، وطابور
  - إشعارات لحظية للمواعيد، الطوابير، الوصفات، والنتائج

### 4.6 SQL Server / LocalDB
**الدور**: قاعدة البيانات العلائقية
- **الإصدار**: SQL Server 2019+ / LocalDB للتطوير
- **الميزات**: 
  - Unique Constraints، Foreign Keys، Indexes
  - Cascade Delete Restrictions لتجنب Multiple Cascade Paths
  - Soft Delete Pattern مع Global Query Filters

### 4.7 BCrypt.Net-Next
**الدور**: تشفير كلمات المرور
- **الإصدار**: 4.0.3
- **الاستخدام**: `PasswordService.HashPassword()` و `VerifyPassword()` مع Work Factor 12

### 4.8 AutoMapper
**الدور**: تحويل الكائنات (Object Mapping)
- **الإصدار**: 13.0.1
- **الاستخدام**: `MappingProfile` لتحويل Entities ↔ DTOs

### 4.9 FluentValidation
**الدور**: التحقق من صحة البيانات
- **الإصدار**: 11.9.0
- **الاستخدام**: Validation Attributes على DTOs

### 4.10 Serilog
**الدور**: التسجيل المهيكلي (Structured Logging)
- **الحزم**: `Serilog.AspNetCore`، `Serilog.Sinks.Console`، `Serilog.Sinks.File`
- **الميزات**: Structured Logs، File Rolling، Console Output، Request Logging

### 4.11 نظام الترحيل (Migrations)
**الأوامر المستخدمة**:
```bash
# إنشاء ترحيل أولي
dotnet ef migrations add InitialCreate --project src/MedicalClinic.Infrastructure --startup-project src/MedicalClinic.Api

# تطبيق الترحيل على قاعدة البيانات
dotnet ef database update --project src/MedicalClinic.Infrastructure --startup-project src/MedicalClinic.Api
```

---

## 5. تعليمات التشغيل والتسليم

### 5.1 متطلبات النظام
- .NET 8.0 SDK
- SQL Server 2019+ أو LocalDB
- Visual Studio 2022 أو VS Code

### 5.2 أوامر تشغيل المشروع

```bash
# 1. استنساخ/الانتقال للمشروع
cd C:\Users\MMH\OneDrive\Desktop\Skills\MedicalClinicSystem

# 2. استعادة الحزم
dotnet restore MedicalClinicSystem.sln

# 3. بناء الحل
dotnet build MedicalClinicSystem.sln --configuration Release

# 4. إنشاء قاعدة البيانات وتطبيق الهجرات
cd src/MedicalClinic.Api
dotnet ef database update --project ../MedicalClinic.Infrastructure

# 5. تشغيل المشروع
dotnet run --project MedicalClinic.Api.csproj --urls "https://localhost:7000;http://localhost:5000"
```

### 5.3 الوصول للتوثيق
- **Swagger UI**: `https://localhost:7000/swagger`
- **API Base URL**: `https://localhost:7000/api`

### 5.4 بيانات الدخول التجريبية (من Data Seed)

| الدور | البريد الإلكتروني | كلمة المرور | ملاحظات |
|--------|------------------|-------------|---------|
| **System Admin** | `admin@clinic.com` | `Admin@123` | وصول كامل للنظام |
| **Manager** | `manager@clinic.com` | `Admin@123` | إدارة العيادة |
| **Doctor 1** | `doctor1@clinic.com` | `Admin@123` | د. سارة جونسون - قلب |
| **Doctor 2** | `doctor2@clinic.com` | `Admin@123` | د. محمد الراشد - أطفال |
| **Receptionist** | `receptionist@clinic.com` | `Admin@123` | موظفة استقبال |
| **Patient 1** | `patient1@clinic.com` | `Admin@123` | عمر الشيخ - مريض قلب |
| **Patient 2** | `patient2@clinic.com` | `Admin@123` | عائشة المنصور - مريضة |

### 5.5 توليد ملف PDF للتوثيق

```bash
# تثبيت أداة تحويل Markdown إلى PDF (إذا لم تكن مثبتة)
dotnet tool install --global dotnet-markdown-pdf

# أو استخدام pandoc
# توليد PDF من ملف التوثيق
markdown-pdf docs/MEDICAL_CLINIC_SYSTEM_DOCUMENTATION.md -o docs/MedicalClinicSystem_Documentation.pdf
```

### 5.6 اختبار API باستخدام curl

```bash
# تسجيل الدخول
curl -X POST "https://localhost:7000/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"email":"patient1@clinic.com","password":"Admin@123","rememberMe":true}'

# الحصول على المواعيد (مع التوكن)
curl -X GET "https://localhost:7000/api/appointments" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"

# إنشاء موعد
curl -X POST "https://localhost:7000/api/appointments" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "patientId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
    "doctorId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
    "appointmentDateTime": "2024-01-20T10:30:00Z",
    "durationMinutes": 30,
    "type": 1,
    "chiefComplaint": "فحص دوري",
    "insuranceId": "11111111-2222-3333-4444-555555555555"
  }'
```

### 5.7 SignalR Connection (JavaScript)

```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("https://localhost:7000/hubs/notifications", {
        accessTokenFactory: () => localStorage.getItem("accessToken")
    })
    .withAutomaticReconnect()
    .build();

connection.on("ReceiveNotification", (notification) => {
    console.log("New notification:", notification);
    // عرض الإشعار في الواجهة
});

connection.on("QueueUpdated", (queueUpdate) => {
    console.log("Queue updated:", queueUpdate);
    // تحديث عرض الطابور
});

connection.on("AppointmentUpdated", (appointmentUpdate) => {
    console.log("Appointment updated:", appointmentUpdate);
    // تحديث عرض المواعيد
});

await connection.start();
console.log("SignalR Connected");
```

### 5.8 هيكل قاعدة البيانات المنشأة

بعد تشغيل `dotnet ef database update`، سيتم إنشاء:
1. **قاعدة البيانات**: `MedicalClinicDb` (أو `MedicalClinicDb_Dev` للتطوير)
2. **جميع الجداول** مع العلاقات والمفاتيح
3. **البيانات البذرية** (Seed Data) للحسابات التجريبية
4. **الفهارس** للأداء
5. **القيود** (Foreign Keys، Unique Constraints، Check Constraints)

### 5.9 ملاحظات هامة

1. **Cascade Delete**: تم استخدام `DeleteBehavior.Restrict` في العلاقات التي قد تسبب Multiple Cascade Paths
2. **Soft Delete**: جميع الكيانات تدعم الحذف المنطقي عبر حقل `IsDeleted` و Global Query Filters
3. **Audit Trail**: جميع العمليات المهمة مسجلة في جدول `AuditLogs`
4. **Refresh Token Rotation**: يتم تدوير رمز التحديث عند كل استخدام
5. **CORS**: مُعد للسماح بالوصول من `localhost:3000` و `localhost:5173` للتطوير

---

## ملخص الملفات المنشأة

```
MedicalClinicSystem/
├── MedicalClinicSystem.sln
├── src/
│   ├── MedicalClinic.Api/
│   │   ├── Controllers/Controllers.cs
│   │   ├── DTOs/DTOs.cs
│   │   ├── Hubs/NotificationHub.cs
│   │   ├── Middleware/Middleware.cs
│   │   ├── Services/
│   │   │   ├── MappingProfile.cs
│   │   │   ├── AuthService.cs
│   │   │   ├── AppointmentService.cs
│   │   │   ├── PatientService.cs
│   │   │   ├── DoctorService.cs
│   │   │   └── BusinessServices.cs
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   └── MedicalClinic.Api.csproj
│   ├── MedicalClinic.Core/
│   │   ├── Entities/Entities.cs
│   │   ├── Enums/Enums.cs
│   │   ├── Interfaces/Interfaces.cs
│   │   └── MedicalClinic.Core.csproj
│   └── MedicalClinic.Infrastructure/
│       ├── Data/MedicalClinicDbContext.cs
│       ├── Repositories/
│       │   ├── GenericRepository.cs
│       │   └── UnitOfWork.cs
│       ├── Services/
│       │   ├── JwtService.cs
│       │   ├── PasswordService.cs
│       │   ├── EmailService.cs
│       │   ├── NotificationService.cs
│       │   ├── QueueService.cs
│       │   └── AuditService.cs
│       └── MedicalClinic.Infrastructure.csproj
└── docs/
    └── MEDICAL_CLINIC_SYSTEM_DOCUMENTATION.md
```

---

**تم إنشاء النظام بنجاح وجاهز للتشغيل!** 🎉