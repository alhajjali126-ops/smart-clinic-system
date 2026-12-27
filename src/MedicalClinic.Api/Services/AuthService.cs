using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using MedicalClinic.Api.DTOs;
using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Enums;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MedicalClinic.Api.Services;

public class AuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtService _jwtService;
    private readonly IPasswordService _passwordService;
    private readonly IEmailService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUnitOfWork unitOfWork,
        IJwtService jwtService,
        IPasswordService passwordService,
        IEmailService emailService,
        ILogger<AuthService> logger)
    {
        _unitOfWork = unitOfWork;
        _jwtService = jwtService;
        _passwordService = passwordService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto registerDto)
    {
        var existingUser = await _unitOfWork.Users.GetAsync(u => u.Email == registerDto.Email);
        if (existingUser.Any())
        {
            throw new InvalidOperationException("Email already registered");
        }

        var user = new User
        {
            FirstName = registerDto.FirstName,
            LastName = registerDto.LastName,
            Email = registerDto.Email,
            PasswordHash = _passwordService.HashPassword(registerDto.Password),
            PhoneNumber = registerDto.PhoneNumber,
            Gender = registerDto.Gender,
            DateOfBirth = registerDto.DateOfBirth,
            Address = registerDto.Address,
            Role = registerDto.Role,
            IsActive = true,
            EmailConfirmed = false
        };

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        if (registerDto.Role == UserRole.Patient)
        {
            var patient = new Patient
            {
                UserId = user.Id,
                PatientNumber = $"PAT-{DateTime.UtcNow:yyyyMMdd}-{new Random().Next(1000, 9999)}",
                BloodType = "Unknown",
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.Patients.AddAsync(patient);
            await _unitOfWork.SaveChangesAsync();
        }

        var roles = new List<string> { user.Role.ToString() };
        var accessToken = _jwtService.GenerateToken(user, roles);
        var refreshToken = _jwtService.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            User = MapToUserDto(user)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto loginDto)
    {
        var user = await _unitOfWork.Users.GetAsync(u => u.Email == loginDto.Email && u.IsActive);
        var userEntity = user.FirstOrDefault();

        if (userEntity == null || !_passwordService.VerifyPassword(loginDto.Password, userEntity.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid email or password");
        }

        userEntity.LastLoginAt = DateTime.UtcNow;
        var roles = new List<string> { userEntity.Role.ToString() };
        var accessToken = _jwtService.GenerateToken(userEntity, roles);
        var refreshToken = _jwtService.GenerateRefreshToken();

        userEntity.RefreshToken = refreshToken;
        userEntity.RefreshTokenExpiryTime = loginDto.RememberMe 
            ? DateTime.UtcNow.AddDays(30) 
            : DateTime.UtcNow.AddDays(7);

        await _unitOfWork.Users.UpdateAsync(userEntity);
        await _unitOfWork.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            User = MapToUserDto(userEntity)
        };
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var users = await _unitOfWork.Users.GetAsync(u => u.RefreshToken == refreshToken);
        var user = users.FirstOrDefault();

        if (user == null || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException("Invalid or expired refresh token");
        }

        var roles = new List<string> { user.Role.ToString() };
        var newAccessToken = _jwtService.GenerateToken(user, roles);
        var newRefreshToken = _jwtService.GenerateRefreshToken();

        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            User = MapToUserDto(user)
        };
    }

    public async Task RevokeTokenAsync(Guid userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user != null)
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
        }
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid userId)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        return user != null ? MapToUserDto(user) : null;
    }

    public async Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileDto updateDto)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found");
        }

        if (updateDto.FirstName != null) user.FirstName = updateDto.FirstName;
        if (updateDto.LastName != null) user.LastName = updateDto.LastName;
        if (updateDto.PhoneNumber != null) user.PhoneNumber = updateDto.PhoneNumber;
        if (updateDto.Gender.HasValue) user.Gender = updateDto.Gender.Value;
        if (updateDto.DateOfBirth.HasValue) user.DateOfBirth = updateDto.DateOfBirth;
        if (updateDto.Address != null) user.Address = updateDto.Address;
        if (updateDto.ProfileImageUrl != null) user.ProfileImageUrl = updateDto.ProfileImageUrl;

        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();

        return MapToUserDto(user);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto changePasswordDto)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId);
        if (user == null)
        {
            throw new KeyNotFoundException("User not found");
        }

        if (!_passwordService.VerifyPassword(changePasswordDto.CurrentPassword, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Current password is incorrect");
        }

        user.PasswordHash = _passwordService.HashPassword(changePasswordDto.NewPassword);
        await _unitOfWork.Users.UpdateAsync(user);
        await _unitOfWork.SaveChangesAsync();
    }

    private UserDto MapToUserDto(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Gender = user.Gender,
            DateOfBirth = user.DateOfBirth,
            Address = user.Address,
            ProfileImageUrl = user.ProfileImageUrl,
            Role = user.Role,
            IsActive = user.IsActive,
            EmailConfirmed = user.EmailConfirmed,
            LastLoginAt = user.LastLoginAt
        };
    }
}
