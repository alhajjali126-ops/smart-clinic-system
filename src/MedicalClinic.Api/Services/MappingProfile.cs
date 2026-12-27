using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using AutoMapper;
using MedicalClinic.Api.DTOs;
using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;

namespace MedicalClinic.Api.Services;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<User, UserDto>();
        CreateMap<RegisterDto, User>()
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.Role));

        CreateMap<Patient, PatientDto>()
            .AfterMap((s, d, ctx) =>
            {
                var id = d.Id;
                if (s.User != null) ctx.Mapper.Map<User, UserDto>(s.User, d);
                d.Id = id;
            });
        CreateMap<CreatePatientDto, Patient>();
        CreateMap<UpdatePatientDto, Patient>();

        CreateMap<Doctor, DoctorDto>()
            .AfterMap((s, d, ctx) =>
            {
                var docId = s.Id;
                if (s.User != null) ctx.Mapper.Map<User, UserDto>(s.User, d);
                d.Id = docId;
            });
        CreateMap<CreateDoctorDto, Doctor>();
        CreateMap<UpdateDoctorDto, Doctor>();

        CreateMap<DoctorSchedule, DoctorScheduleDto>();
        CreateMap<CreateDoctorScheduleDto, DoctorSchedule>();

        CreateMap<DoctorAvailability, DoctorAvailabilityDto>();
        CreateMap<CreateDoctorAvailabilityDto, DoctorAvailability>();

        CreateMap<Appointment, AppointmentDto>();
        CreateMap<CreateAppointmentDto, Appointment>()
            .ForMember(dest => dest.Fee, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => AppointmentStatus.Scheduled));
        CreateMap<UpdateAppointmentDto, Appointment>();

        CreateMap<MedicalRecord, MedicalRecordDto>();
        CreateMap<CreateMedicalRecordDto, MedicalRecord>();

        CreateMap<Prescription, PrescriptionDto>();
        CreateMap<CreatePrescriptionDto, Prescription>()
            .ForMember(dest => dest.PrescribedDate, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true));

        CreateMap<Payment, PaymentDto>();
        CreateMap<CreatePaymentDto, Payment>()
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => PaymentStatus.Pending));

        CreateMap<PatientQueue, PatientQueueDto>();
        CreateMap<Notification, NotificationDto>();
        CreateMap<Insurance, InsuranceDto>();
        CreateMap<CreateInsuranceDto, Insurance>();
        CreateMap<SystemSetting, SystemSettingDto>();
        CreateMap<UpdateSystemSettingDto, SystemSetting>();
        CreateMap<AuditLog, AuditLogDto>();
    }
}
