using MedicalClinic.Core.Entities;
using Microsoft.EntityFrameworkCore;
using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using AutoMapper;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.DTOs;
using MedicalClinic.Api.Services;
using MedicalClinic.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MedicalClinic.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Register([FromBody] RegisterDto registerDto)
    {
        try
        {
            var result = await _authService.RegisterAsync(registerDto);
            return Ok(ApiResponseDto<AuthResponseDto>.SuccessResult(result, "Registration successful"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<AuthResponseDto>.Failure(ex.Message));
        }
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login([FromBody] LoginDto loginDto)
    {
        try
        {
            var result = await _authService.LoginAsync(loginDto);
            return Ok(ApiResponseDto<AuthResponseDto>.SuccessResult(result, "Login successful"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponseDto<AuthResponseDto>.Failure(ex.Message));
        }
    }

    [HttpPost("refresh-token")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> RefreshToken([FromBody] RefreshTokenDto refreshTokenDto)
    {
        try
        {
            var result = await _authService.RefreshTokenAsync(refreshTokenDto.RefreshToken);
            return Ok(ApiResponseDto<AuthResponseDto>.SuccessResult(result, "Token refreshed successfully"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(ApiResponseDto<AuthResponseDto>.Failure(ex.Message));
        }
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<object>>> Logout()
    {
        var userId = GetCurrentUserId();
        await _authService.RevokeTokenAsync(userId);
        return Ok(ApiResponseDto<object>.SuccessResult(null, "Logged out successfully"));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<UserDto>>> GetCurrentUser()
    {
        var userId = GetCurrentUserId();
        var user = await _authService.GetUserByIdAsync(userId);
        if (user == null)
            return NotFound(ApiResponseDto<UserDto>.Failure("User not found"));

        return Ok(ApiResponseDto<UserDto>.SuccessResult(user));
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<UserDto>>> UpdateProfile([FromBody] UpdateProfileDto updateDto)
    {
        var userId = GetCurrentUserId();
        try
        {
            var user = await _authService.UpdateProfileAsync(userId, updateDto);
            return Ok(ApiResponseDto<UserDto>.SuccessResult(user, "Profile updated successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<UserDto>.Failure(ex.Message));
        }
    }

    [HttpPut("change-password")]
    [Authorize]
    public async Task<ActionResult<ApiResponseDto<object>>> ChangePassword([FromBody] ChangePasswordDto changePasswordDto)
    {
        var userId = GetCurrentUserId();
        try
        {
            await _authService.ChangePasswordAsync(userId, changePasswordDto);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Password changed successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
        catch (UnauthorizedAccessException ex)
        {
            return BadRequest(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientsController : ControllerBase
{
    private readonly PatientService _patientService;

    public PatientsController(PatientService patientService)
    {
        _patientService = patientService;
    }

    [HttpPost]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PatientDto>>> CreatePatient([FromBody] CreatePatientDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var patient = await _patientService.CreatePatientAsync(createDto, userId);
            return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, ApiResponseDto<PatientDto>.SuccessResult(patient, "Patient created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<PatientDto>.Failure(ex.Message));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PatientDto>.Failure(ex.Message));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<PatientDto>>> GetPatient(Guid id)
    {
        var patient = await _patientService.GetPatientByIdAsync(id);
        if (patient == null)
            return NotFound(ApiResponseDto<PatientDto>.Failure("Patient not found"));

        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient && patient.Id != (await _patientService.GetPatientByUserIdAsync(currentUserId))?.Id)
            return Forbid();

        return Ok(ApiResponseDto<PatientDto>.SuccessResult(patient));
    }

    [HttpGet("me")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<ApiResponseDto<PatientDto>>> GetMyProfile()
    {
        var userId = GetCurrentUserId();
        var patient = await _patientService.GetPatientByUserIdAsync(userId);
        if (patient == null)
            return NotFound(ApiResponseDto<PatientDto>.Failure("Patient profile not found"));

        return Ok(ApiResponseDto<PatientDto>.SuccessResult(patient));
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Receptionist,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<PatientDto>>>> GetPatients(
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _patientService.GetPatientsAsync(search, pageNumber, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<PatientDto>>.SuccessResult(result));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Manager,Receptionist,Patient,System")]
    public async Task<ActionResult<ApiResponseDto<PatientDto>>> UpdatePatient(Guid id, [FromBody] UpdatePatientDto updateDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Patient)
            {
                var myPatient = await _patientService.GetPatientByUserIdAsync(userId);
                if (myPatient?.Id != id)
                    return Forbid();
            }

            var patient = await _patientService.UpdatePatientAsync(id, updateDto, userId);
            return Ok(ApiResponseDto<PatientDto>.SuccessResult(patient, "Patient updated successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PatientDto>.Failure(ex.Message));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Manager,System")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeletePatient(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _patientService.DeletePatientAsync(id, userId);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Patient deleted successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    [HttpGet("{patientId}/appointments")]
    public async Task<ActionResult<ApiResponseDto<List<AppointmentDto>>>> GetPatientAppointments(Guid patientId, [FromQuery] AppointmentStatus? status = null)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var myPatient = await _patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != patientId)
                return Forbid();
        }

        var appointments = await _patientService.GetPatientAppointmentsAsync(patientId, status);
        return Ok(ApiResponseDto<List<AppointmentDto>>.SuccessResult(appointments));
    }

    [HttpGet("{patientId}/medical-records")]
    public async Task<ActionResult<ApiResponseDto<List<MedicalRecordDto>>>> GetPatientMedicalRecords(Guid patientId, [FromQuery] MedicalRecordType? type = null)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var myPatient = await _patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != patientId)
                return Forbid();
        }

        var records = await _patientService.GetPatientMedicalRecordsAsync(patientId, type);
        return Ok(ApiResponseDto<List<MedicalRecordDto>>.SuccessResult(records));
    }

    [HttpGet("{patientId}/prescriptions")]
    public async Task<ActionResult<ApiResponseDto<List<PrescriptionDto>>>> GetPatientPrescriptions(Guid patientId, [FromQuery] bool activeOnly = false)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var myPatient = await _patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != patientId)
                return Forbid();
        }

        var prescriptions = await _patientService.GetPatientPrescriptionsAsync(patientId, activeOnly);
        return Ok(ApiResponseDto<List<PrescriptionDto>>.SuccessResult(prescriptions));
    }

    [HttpGet("{patientId}/payments")]
    public async Task<ActionResult<ApiResponseDto<List<PaymentDto>>>> GetPatientPayments(Guid patientId, [FromQuery] PaymentStatus? status = null)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var myPatient = await _patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != patientId)
                return Forbid();
        }

        var payments = await _patientService.GetPatientPaymentsAsync(patientId, status);
        return Ok(ApiResponseDto<List<PaymentDto>>.SuccessResult(payments));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return Enum.Parse<UserRole>(roleClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DoctorsController : ControllerBase
{
    private readonly DoctorService _doctorService;

    public DoctorsController(DoctorService doctorService)
    {
        _doctorService = doctorService;
    }

    [HttpPost]
    [Authorize(Roles = "Manager,System")]
    public async Task<ActionResult<ApiResponseDto<DoctorDto>>> CreateDoctor([FromBody] CreateDoctorDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var doctor = await _doctorService.CreateDoctorAsync(createDto, userId);
            return CreatedAtAction(nameof(GetDoctor), new { id = doctor.Id }, ApiResponseDto<DoctorDto>.SuccessResult(doctor, "Doctor created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<DoctorDto>.Failure(ex.Message));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<DoctorDto>.Failure(ex.Message));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<DoctorDto>>> GetDoctor(Guid id)
    {
        var doctor = await _doctorService.GetDoctorByIdAsync(id);
        if (doctor == null)
            return NotFound(ApiResponseDto<DoctorDto>.Failure("Doctor not found"));

        return Ok(ApiResponseDto<DoctorDto>.SuccessResult(doctor));
    }

    [HttpGet("me")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<ApiResponseDto<DoctorDto>>> GetMyProfile()
    {
        var userId = GetCurrentUserId();
        var doctor = await _doctorService.GetDoctorByUserIdAsync(userId);
        if (doctor == null)
            return NotFound(ApiResponseDto<DoctorDto>.Failure("Doctor profile not found"));

        return Ok(ApiResponseDto<DoctorDto>.SuccessResult(doctor));
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<DoctorDto>>>> GetDoctors(
        [FromQuery] string? specialization = null,
        [FromQuery] bool? isAvailable = null,
        [FromQuery] string? search = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _doctorService.GetDoctorsAsync(specialization, isAvailable, search, pageNumber, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<DoctorDto>>.SuccessResult(result));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<DoctorDto>>> UpdateDoctor(Guid id, [FromBody] UpdateDoctorDto updateDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var myDoctor = await _doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != id)
                    return Forbid();
            }

            var doctor = await _doctorService.UpdateDoctorAsync(id, updateDto, userId);
            return Ok(ApiResponseDto<DoctorDto>.SuccessResult(doctor, "Doctor updated successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<DoctorDto>.Failure(ex.Message));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Manager,System")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteDoctor(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _doctorService.DeleteDoctorAsync(id, userId);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Doctor deleted successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    [HttpPost("schedules")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<DoctorScheduleDto>>> AddSchedule([FromBody] CreateDoctorScheduleDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var myDoctor = await _doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != createDto.DoctorId)
                    return Forbid();
            }

            var schedule = await _doctorService.AddScheduleAsync(createDto, userId);
            return Ok(ApiResponseDto<DoctorScheduleDto>.SuccessResult(schedule, "Schedule added successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<DoctorScheduleDto>.Failure(ex.Message));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<DoctorScheduleDto>.Failure(ex.Message));
        }
    }

    [HttpPut("schedules/{id}")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<DoctorScheduleDto>>> UpdateSchedule(Guid id, [FromBody] CreateDoctorScheduleDto updateDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var schedule = await _doctorService.UpdateScheduleAsync(id, updateDto, userId);
            return Ok(ApiResponseDto<DoctorScheduleDto>.SuccessResult(schedule, "Schedule updated successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<DoctorScheduleDto>.Failure(ex.Message));
        }
    }

    [HttpDelete("schedules/{id}")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteSchedule(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _doctorService.DeleteScheduleAsync(id, userId);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Schedule deleted successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    [HttpPost("availabilities")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<DoctorAvailabilityDto>>> AddAvailability([FromBody] CreateDoctorAvailabilityDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var myDoctor = await _doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != createDto.DoctorId)
                    return Forbid();
            }

            var availability = await _doctorService.AddAvailabilityAsync(createDto, userId);
            return Ok(ApiResponseDto<DoctorAvailabilityDto>.SuccessResult(availability, "Availability added successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<DoctorAvailabilityDto>.Failure(ex.Message));
        }
    }

    [HttpDelete("availabilities/{id}")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteAvailability(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _doctorService.DeleteAvailabilityAsync(id, userId);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Availability deleted successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    [HttpGet("{doctorId}/appointments")]
    [Authorize(Roles = "Manager,Doctor,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<List<AppointmentDto>>>> GetDoctorAppointments(
        Guid doctorId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] AppointmentStatus? status = null)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var myDoctor = await _doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor?.Id != doctorId)
                return Forbid();
        }

        var appointments = await _doctorService.GetDoctorAppointmentsAsync(doctorId, fromDate, toDate, status);
        return Ok(ApiResponseDto<List<AppointmentDto>>.SuccessResult(appointments));
    }

    [HttpGet("{doctorId}/dashboard")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<DashboardStatsDto>>> GetDoctorDashboard(Guid doctorId)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var myDoctor = await _doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor?.Id != doctorId)
                return Forbid();
        }

        var stats = await _doctorService.GetDoctorDashboardStatsAsync(doctorId);
        return Ok(ApiResponseDto<DashboardStatsDto>.SuccessResult(stats));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return Enum.Parse<UserRole>(roleClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly AppointmentService _appointmentService;

    public AppointmentsController(AppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpPost]
    [Authorize(Roles = "Patient,Receptionist,Manager,System")]
    public async Task<ActionResult<ApiResponseDto<AppointmentDto>>> CreateAppointment([FromBody] CreateAppointmentDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Patient)
            {
                var patientService = HttpContext.RequestServices.GetRequiredService<PatientService>();
                var myPatient = await patientService.GetPatientByUserIdAsync(userId);
                if (myPatient?.Id != createDto.PatientId)
                    return Forbid();
            }

            var appointment = await _appointmentService.CreateAppointmentAsync(createDto, userId);
            return CreatedAtAction(nameof(GetAppointment), new { id = appointment.Id }, ApiResponseDto<AppointmentDto>.SuccessResult(appointment, "Appointment created successfully"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<AppointmentDto>.Failure(ex.Message));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<AppointmentDto>.Failure(ex.Message));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<AppointmentDto>>> GetAppointment(Guid id)
    {
        var appt = await _appointmentService.GetAppointmentByIdAsync(id);
        if (appt == null)
            return NotFound(ApiResponseDto<AppointmentDto>.Failure("Appointment not found"));

        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var patientService = HttpContext.RequestServices.GetRequiredService<PatientService>();
            var myPatient = await patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != appt.PatientId)
                return Forbid();
        }
        else if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor?.Id != appt.DoctorId)
                return Forbid();
        }

        return Ok(ApiResponseDto<AppointmentDto>.SuccessResult(appt));
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Receptionist,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<AppointmentDto>>>> GetAppointments(
        [FromQuery] Guid? patientId = null,
        [FromQuery] Guid? doctorId = null,
        [FromQuery] AppointmentStatus? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor != null)
                doctorId = myDoctor.Id;
        }

        var result = await _appointmentService.GetAppointmentsAsync(patientId, doctorId, status, fromDate, toDate, pageNumber, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<AppointmentDto>>.SuccessResult(result));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Manager,Receptionist,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<AppointmentDto>>> UpdateAppointment(Guid id, [FromBody] UpdateAppointmentDto updateDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var appt = await _appointmentService.GetAppointmentByIdAsync(id);
                if (appt == null)
                    return NotFound(ApiResponseDto<AppointmentDto>.Failure("Appointment not found"));
                
                var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
                var myDoctor = await doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != appt.DoctorId)
                    return Forbid();
            }

            var appointment = await _appointmentService.UpdateAppointmentAsync(id, updateDto, userId);
            return Ok(ApiResponseDto<AppointmentDto>.SuccessResult(appointment, "Appointment updated successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<AppointmentDto>.Failure(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<AppointmentDto>.Failure(ex.Message));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteAppointment(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _appointmentService.DeleteAppointmentAsync(id, userId);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Appointment deleted successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    [HttpGet("doctor/{doctorId}/available-slots")]
    public async Task<ActionResult<ApiResponseDto<List<TimeSlotDto>>>> GetAvailableTimeSlots(Guid doctorId, [FromQuery] DateTime date)
    {
        var timeSlots = await _appointmentService.GetAvailableTimeSlotsAsync(doctorId, date);
        return Ok(ApiResponseDto<List<TimeSlotDto>>.SuccessResult(timeSlots));
    }

    [HttpGet("dashboard")]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<DashboardStatsDto>>> GetDashboardStats()
    {
        var stats = await _appointmentService.GetDashboardStatsAsync();
        return Ok(ApiResponseDto<DashboardStatsDto>.SuccessResult(stats));
    }

    [HttpGet("doctor/{doctorId}/dashboard")]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<DashboardStatsDto>>> GetDoctorDashboardStats(Guid doctorId)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor?.Id != doctorId)
                return Forbid();
        }

        var stats = await _appointmentService.GetDashboardStatsAsync(doctorId);
        return Ok(ApiResponseDto<DashboardStatsDto>.SuccessResult(stats));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return Enum.Parse<UserRole>(roleClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MedicalRecordsController : ControllerBase
{
    private readonly MedicalRecordService _medicalRecordService;

    public MedicalRecordsController(MedicalRecordService medicalRecordService)
    {
        _medicalRecordService = medicalRecordService;
    }

    [HttpPost]
    [Authorize(Roles = "Doctor,Manager,System")]
    public async Task<ActionResult<ApiResponseDto<MedicalRecordDto>>> CreateMedicalRecord([FromBody] CreateMedicalRecordDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
                var myDoctor = await doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != createDto.DoctorId)
                    return Forbid();
            }

            var record = await _medicalRecordService.CreateMedicalRecordAsync(createDto, userId);
            return CreatedAtAction(nameof(GetMedicalRecord), new { id = record.Id }, ApiResponseDto<MedicalRecordDto>.SuccessResult(record, "Medical record created successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<MedicalRecordDto>.Failure(ex.Message));
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Patient,Doctor,Manager,System")]
    public async Task<ActionResult<ApiResponseDto<MedicalRecordDto>>> GetMedicalRecord(Guid id)
    {
        var record = await _medicalRecordService.GetMedicalRecordByIdAsync(id);
        if (record == null)
            return NotFound(ApiResponseDto<MedicalRecordDto>.Failure("Medical record not found"));

        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var patientService = HttpContext.RequestServices.GetRequiredService<PatientService>();
            var myPatient = await patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != record.PatientId)
                return Forbid();
        }
        else if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor?.Id != record.DoctorId && record.IsConfidential)
                return Forbid();
        }

        return Ok(ApiResponseDto<MedicalRecordDto>.SuccessResult(record));
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<MedicalRecordDto>>>> GetMedicalRecords(
        [FromQuery] Guid? patientId = null,
        [FromQuery] Guid? doctorId = null,
        [FromQuery] MedicalRecordType? type = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor != null)
                doctorId = myDoctor.Id;
        }

        var result = await _medicalRecordService.GetMedicalRecordsAsync(patientId, doctorId, type, fromDate, toDate, pageNumber, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<MedicalRecordDto>>.SuccessResult(result));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Doctor,Manager,System")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteMedicalRecord(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var record = await _medicalRecordService.GetMedicalRecordByIdAsync(id);
                if (record == null)
                    return NotFound(ApiResponseDto<object>.Failure("Medical record not found"));
                
                var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
                var myDoctor = await doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != record.DoctorId)
                    return Forbid();
            }

            await _medicalRecordService.DeleteMedicalRecordAsync(id, userId);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Medical record deleted successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return Enum.Parse<UserRole>(roleClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PrescriptionsController : ControllerBase
{
    private readonly PrescriptionService _prescriptionService;

    public PrescriptionsController(PrescriptionService prescriptionService)
    {
        _prescriptionService = prescriptionService;
    }

    [HttpPost]
    [Authorize(Roles = "Doctor,Manager,System")]
    public async Task<ActionResult<ApiResponseDto<PrescriptionDto>>> CreatePrescription([FromBody] CreatePrescriptionDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
                var myDoctor = await doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != createDto.DoctorId)
                    return Forbid();
            }

            var prescription = await _prescriptionService.CreatePrescriptionAsync(createDto, userId);
            return CreatedAtAction(nameof(GetPrescription), new { id = prescription.Id }, ApiResponseDto<PrescriptionDto>.SuccessResult(prescription, "Prescription created successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PrescriptionDto>.Failure(ex.Message));
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Patient,Doctor,Manager,System")]
    public async Task<ActionResult<ApiResponseDto<PrescriptionDto>>> GetPrescription(Guid id)
    {
        var prescription = await _prescriptionService.GetPrescriptionByIdAsync(id);
        if (prescription == null)
            return NotFound(ApiResponseDto<PrescriptionDto>.Failure("Prescription not found"));

        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var patientService = HttpContext.RequestServices.GetRequiredService<PatientService>();
            var myPatient = await patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != prescription.PatientId)
                return Forbid();
        }

        return Ok(ApiResponseDto<PrescriptionDto>.SuccessResult(prescription));
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Doctor,System")]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<PrescriptionDto>>>> GetPrescriptions(
        [FromQuery] Guid? patientId = null,
        [FromQuery] Guid? doctorId = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] bool? isFulfilled = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor != null)
                doctorId = myDoctor.Id;
        }

        var result = await _prescriptionService.GetPrescriptionsAsync(patientId, doctorId, isActive, isFulfilled, fromDate, toDate, pageNumber, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<PrescriptionDto>>.SuccessResult(result));
    }

    [HttpPost("{id}/fulfill")]
    [Authorize(Roles = "Manager,System")]
    public async Task<ActionResult<ApiResponseDto<PrescriptionDto>>> FulfillPrescription(Guid id, [FromQuery] string? pharmacyNotes = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var prescription = await _prescriptionService.FulfillPrescriptionAsync(id, pharmacyNotes, userId);
            return Ok(ApiResponseDto<PrescriptionDto>.SuccessResult(prescription, "Prescription fulfilled successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PrescriptionDto>.Failure(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<PrescriptionDto>.Failure(ex.Message));
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Doctor,Manager,System")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeletePrescription(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var currentUserRole = GetCurrentUserRole();
            
            if (currentUserRole == UserRole.Doctor)
            {
                var prescription = await _prescriptionService.GetPrescriptionByIdAsync(id);
                if (prescription == null)
                    return NotFound(ApiResponseDto<object>.Failure("Prescription not found"));
                
                var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
                var myDoctor = await doctorService.GetDoctorByUserIdAsync(userId);
                if (myDoctor?.Id != prescription.DoctorId)
                    return Forbid();
            }

            await _prescriptionService.DeletePrescriptionAsync(id, userId);
            return Ok(ApiResponseDto<object>.SuccessResult(null, "Prescription deleted successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<object>.Failure(ex.Message));
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return Enum.Parse<UserRole>(roleClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _paymentService;

    public PaymentsController(PaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PaymentDto>>> CreatePayment([FromBody] CreatePaymentDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var payment = await _paymentService.CreatePaymentAsync(createDto, userId);
            return CreatedAtAction(nameof(GetPayment), new { id = payment.Id }, ApiResponseDto<PaymentDto>.SuccessResult(payment, "Payment created successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PaymentDto>.Failure(ex.Message));
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Patient,Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PaymentDto>>> GetPayment(Guid id)
    {
        var payment = await _paymentService.GetPaymentByIdAsync(id);
        if (payment == null)
            return NotFound(ApiResponseDto<PaymentDto>.Failure("Payment not found"));

        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var patientService = HttpContext.RequestServices.GetRequiredService<PatientService>();
            var myPatient = await patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != payment.PatientId)
                return Forbid();
        }

        return Ok(ApiResponseDto<PaymentDto>.SuccessResult(payment));
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<PaymentDto>>>> GetPayments(
        [FromQuery] Guid? patientId = null,
        [FromQuery] Guid? appointmentId = null,
        [FromQuery] PaymentStatus? status = null,
        [FromQuery] PaymentMethod? method = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _paymentService.GetPaymentsAsync(patientId, appointmentId, status, method, fromDate, toDate, pageNumber, pageSize);
        return Ok(ApiResponseDto<PagedResultDto<PaymentDto>>.SuccessResult(result));
    }

    [HttpPost("{id}/process")]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PaymentDto>>> ProcessPayment(Guid id, [FromBody] ProcessPaymentDto processDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var payment = await _paymentService.ProcessPaymentAsync(id, processDto.Status, processDto.TransactionId, userId);
            return Ok(ApiResponseDto<PaymentDto>.SuccessResult(payment, "Payment processed successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PaymentDto>.Failure(ex.Message));
        }
    }

    [HttpPost("{id}/refund")]
    [Authorize(Roles = "Manager,System")]
    public async Task<ActionResult<ApiResponseDto<PaymentDto>>> RefundPayment(Guid id, [FromBody] RefundPaymentDto refundDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var payment = await _paymentService.RefundPaymentAsync(id, refundDto.Reason, userId);
            return Ok(ApiResponseDto<PaymentDto>.SuccessResult(payment, "Payment refunded successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PaymentDto>.Failure(ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponseDto<PaymentDto>.Failure(ex.Message));
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return Enum.Parse<UserRole>(roleClaim!.Value);
    }
}

public class ProcessPaymentDto
{
    public PaymentStatus Status { get; set; }
    public string? TransactionId { get; set; }
}

public class RefundPaymentDto
{
    public string Reason { get; set; } = string.Empty;
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class QueueController : ControllerBase
{
    private readonly QueueServiceApi _queueService;

    public QueueController(QueueServiceApi queueService)
    {
        _queueService = queueService;
    }

    [HttpPost]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PatientQueueDto>>> AddToQueue([FromBody] AddToQueueDto addDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var queueEntry = await _queueService.AddToQueueAsync(addDto.PatientId, addDto.AppointmentId, addDto.Priority, userId);
            return Ok(ApiResponseDto<PatientQueueDto>.SuccessResult(queueEntry, "Patient added to queue successfully"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponseDto<PatientQueueDto>.Failure(ex.Message));
        }
    }

    [HttpGet("doctor/{doctorId}/next")]
    [Authorize(Roles = "Manager,Doctor,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PatientQueueDto?>>> GetNextInQueue(Guid doctorId)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor?.Id != doctorId)
                return Forbid();
        }

        var queueEntry = await _queueService.GetNextInQueueAsync(doctorId);
        return Ok(ApiResponseDto<PatientQueueDto?>.SuccessResult(queueEntry));
    }

    [HttpPost("{queueId}/call")]
    [Authorize(Roles = "Manager,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PatientQueueDto>>> CallPatient(Guid queueId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var queueEntry = await _queueService.CallPatientAsync(queueId, userId, userId);
            return Ok(ApiResponseDto<PatientQueueDto>.SuccessResult(queueEntry, "Patient called successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PatientQueueDto>.Failure(ex.Message));
        }
    }

    [HttpPost("{queueId}/complete")]
    [Authorize(Roles = "Manager,Doctor,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PatientQueueDto>>> CompleteQueueEntry(Guid queueId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var queueEntry = await _queueService.CompleteQueueEntryAsync(queueId, userId);
            return Ok(ApiResponseDto<PatientQueueDto>.SuccessResult(queueEntry, "Queue entry completed successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PatientQueueDto>.Failure(ex.Message));
        }
    }

    [HttpPost("{queueId}/skip")]
    [Authorize(Roles = "Manager,Doctor,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<PatientQueueDto>>> SkipQueueEntry(Guid queueId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var queueEntry = await _queueService.SkipQueueEntryAsync(queueId, userId);
            return Ok(ApiResponseDto<PatientQueueDto>.SuccessResult(queueEntry, "Queue entry skipped successfully"));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponseDto<PatientQueueDto>.Failure(ex.Message));
        }
    }

    [HttpGet("doctor/{doctorId}")]
    [Authorize(Roles = "Manager,Doctor,Receptionist,System")]
    public async Task<ActionResult<ApiResponseDto<List<PatientQueueDto>>>> GetQueueForDoctor(Guid doctorId)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Doctor)
        {
            var doctorService = HttpContext.RequestServices.GetRequiredService<DoctorService>();
            var myDoctor = await doctorService.GetDoctorByUserIdAsync(currentUserId);
            if (myDoctor?.Id != doctorId)
                return Forbid();
        }

        var queue = await _queueService.GetQueueForDoctorAsync(doctorId);
        return Ok(ApiResponseDto<List<PatientQueueDto>>.SuccessResult(queue));
    }

    [HttpGet("patient/{patientId}/position")]
    public async Task<ActionResult<ApiResponseDto<int>>> GetQueuePosition(Guid patientId)
    {
        var currentUserId = GetCurrentUserId();
        var currentUserRole = GetCurrentUserRole();
        
        if (currentUserRole == UserRole.Patient)
        {
            var patientService = HttpContext.RequestServices.GetRequiredService<PatientService>();
            var myPatient = await patientService.GetPatientByUserIdAsync(currentUserId);
            if (myPatient?.Id != patientId)
                return Forbid();
        }

        var position = await _queueService.GetQueuePositionAsync(patientId);
        return Ok(ApiResponseDto<int>.SuccessResult(position));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }

    private UserRole GetCurrentUserRole()
    {
        var roleClaim = User.FindFirst(ClaimTypes.Role);
        return Enum.Parse<UserRole>(roleClaim!.Value);
    }
}

public class AddToQueueDto
{
    public Guid PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public int Priority { get; set; } = 0;
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly NotificationServiceApi _notificationService;

    public NotificationsController(NotificationServiceApi notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<List<NotificationDto>>>> GetNotifications([FromQuery] bool unreadOnly = false)
    {
        var userId = GetCurrentUserId();
        var notifications = await _notificationService.GetUserNotificationsAsync(userId, unreadOnly);
        return Ok(ApiResponseDto<List<NotificationDto>>.SuccessResult(notifications));
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<ApiResponseDto<int>>> GetUnreadCount()
    {
        var userId = GetCurrentUserId();
        var count = await _notificationService.GetUnreadCountAsync(userId);
        return Ok(ApiResponseDto<int>.SuccessResult(count));
    }

    [HttpPost("{notificationId}/read")]
    public async Task<ActionResult<ApiResponseDto<object>>> MarkAsRead(Guid notificationId)
    {
        await _notificationService.MarkAsReadAsync(notificationId);
        return Ok(ApiResponseDto<object>.SuccessResult(null, "Notification marked as read"));
    }

    [HttpPost("read-all")]
    public async Task<ActionResult<ApiResponseDto<object>>> MarkAllAsRead()
    {
        var userId = GetCurrentUserId();
        await _notificationService.MarkAllAsReadAsync(userId);
        return Ok(ApiResponseDto<object>.SuccessResult(null, "All notifications marked as read"));
    }

    [HttpDelete]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteAll()
    {
        await _notificationService.DeleteAllNotificationsAsync(GetCurrentUserId());
        return Ok(ApiResponseDto<object>.SuccessResult(null, "All notifications deleted"));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteOne(Guid id)
    {
        await _notificationService.DeleteNotificationAsync(GetCurrentUserId(), id);
        return Ok(ApiResponseDto<object>.SuccessResult(null, "Notification deleted"));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Manager,System")]
public class InsuranceController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;

    public InsuranceController(IUnitOfWork unitOfWork, IMapper mapper, IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<InsuranceDto>>> CreateInsurance([FromBody] CreateInsuranceDto createDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var policyExists = await _unitOfWork.Insurances.ExistsAsync(i => i.PolicyNumber == createDto.PolicyNumber);
            if (policyExists)
                return BadRequest(ApiResponseDto<InsuranceDto>.Failure("Policy number already exists"));

            var insurance = _mapper.Map<Insurance>(createDto);
            insurance.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.Insurances.AddAsync(insurance);
            await _unitOfWork.SaveChangesAsync();

            await _auditService.LogAsync(userId, "CreateInsurance", "Insurance", insurance.Id, null, $"Created insurance {insurance.Name}");

            return CreatedAtAction(nameof(GetInsurance), new { id = insurance.Id }, ApiResponseDto<InsuranceDto>.SuccessResult(_mapper.Map<InsuranceDto>(insurance), "Insurance created successfully"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponseDto<InsuranceDto>.Failure(ex.Message));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<InsuranceDto>>> GetInsurance(Guid id)
    {
        var insurance = await _unitOfWork.Insurances.GetByIdAsync(id);
        if (insurance == null)
            return NotFound(ApiResponseDto<InsuranceDto>.Failure("Insurance not found"));

        return Ok(ApiResponseDto<InsuranceDto>.SuccessResult(_mapper.Map<InsuranceDto>(insurance)));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<InsuranceDto>>>> GetInsurances(
        [FromQuery] bool? isActive = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var query = _unitOfWork.Insurances.GetAllAsync().Result.AsQueryable();

        if (isActive.HasValue)
            query = query.Where(i => i.IsActive == isActive.Value);

        var totalCount = await query.CountAsync();
        var insurances = await query
            .OrderByDescending(i => i.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var result = new PagedResultDto<InsuranceDto>
        {
            Items = _mapper.Map<List<InsuranceDto>>(insurances),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        return Ok(ApiResponseDto<PagedResultDto<InsuranceDto>>.SuccessResult(result));
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Manager,System")]
public class SystemSettingsController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;

    public SystemSettingsController(IUnitOfWork unitOfWork, IMapper mapper, IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _auditService = auditService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseDto<List<SystemSettingDto>>>> GetPublicSettings()
    {
        var settings = await _unitOfWork.SystemSettings.GetAsync(s => s.IsPublic);
        return Ok(ApiResponseDto<List<SystemSettingDto>>.SuccessResult(_mapper.Map<List<SystemSettingDto>>(settings)));
    }

    [HttpGet("all")]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<SystemSettingDto>>>> GetAllSettings(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var totalCount = await _unitOfWork.SystemSettings.CountAsync(s => true);
        var settings = await _unitOfWork.SystemSettings.GetAsync(
            s => true,
            q => q.OrderBy(s => s.Key),
            null);

        var result = new PagedResultDto<SystemSettingDto>
        {
            Items = _mapper.Map<List<SystemSettingDto>>(settings.Skip((pageNumber - 1) * pageSize).Take(pageSize)),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        return Ok(ApiResponseDto<PagedResultDto<SystemSettingDto>>.SuccessResult(result));
    }

    [HttpGet("{key}")]
    public async Task<ActionResult<ApiResponseDto<SystemSettingDto>>> GetSetting(string key)
    {
        var settings = await _unitOfWork.SystemSettings.GetAsync(s => s.Key == key);
        var setting = settings.FirstOrDefault();
        if (setting == null)
            return NotFound(ApiResponseDto<SystemSettingDto>.Failure("Setting not found"));

        return Ok(ApiResponseDto<SystemSettingDto>.SuccessResult(_mapper.Map<SystemSettingDto>(setting)));
    }

    [HttpPut("{key}")]
    public async Task<ActionResult<ApiResponseDto<SystemSettingDto>>> UpdateSetting(string key, [FromBody] UpdateSystemSettingDto updateDto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var settings = await _unitOfWork.SystemSettings.GetAsync(s => s.Key == key);
            var setting = settings.FirstOrDefault();
            if (setting == null)
                return NotFound(ApiResponseDto<SystemSettingDto>.Failure("Setting not found"));

            if (updateDto.Value != null) setting.Value = updateDto.Value;
            if (updateDto.Description != null) setting.Description = updateDto.Description;
            if (updateDto.IsPublic.HasValue) setting.IsPublic = updateDto.IsPublic.Value;

            await _unitOfWork.SystemSettings.UpdateAsync(setting);
            await _unitOfWork.SaveChangesAsync();

            await _auditService.LogAsync(userId, "UpdateSystemSetting", "SystemSetting", setting.Id, null, $"Updated setting {key}");

            return Ok(ApiResponseDto<SystemSettingDto>.SuccessResult(_mapper.Map<SystemSettingDto>(setting), "Setting updated successfully"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponseDto<SystemSettingDto>.Failure(ex.Message));
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!.Value);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Manager,System")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditService _auditService;
    private readonly IMapper _mapper;

    public AuditLogsController(IAuditService auditService, IMapper mapper)
    {
        _auditService = auditService;
        _mapper = mapper;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<PagedResultDto<AuditLogDto>>>> GetAuditLogs(
        [FromQuery] Guid? userId = null,
        [FromQuery] string? entityType = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50)
    {
        var logs = await _auditService.GetAuditLogsAsync(userId, entityType, fromDate, toDate);
        
        var totalCount = logs.Count;
        var pagedLogs = logs.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

        var result = new PagedResultDto<AuditLogDto>
        {
            Items = _mapper.Map<List<AuditLogDto>>(pagedLogs),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        return Ok(ApiResponseDto<PagedResultDto<AuditLogDto>>.SuccessResult(result));
    }
}
