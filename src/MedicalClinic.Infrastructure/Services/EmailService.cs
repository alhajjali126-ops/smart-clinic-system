using MedicalClinic.Core.Entities;
using MedicalClinic.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Mail;
using System.Net;

namespace MedicalClinic.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        try
        {
            var smtpHost = _configuration["Email:SmtpHost"] ?? "smtp.gmail.com";
            var smtpPort = int.Parse(_configuration["Email:SmtpPort"] ?? "587");
            var smtpUser = _configuration["Email:SmtpUser"] ?? "";
            var smtpPass = _configuration["Email:SmtpPass"] ?? "";
            var fromEmail = _configuration["Email:FromEmail"] ?? "noreply@clinic.com";
            var fromName = _configuration["Email:FromName"] ?? "Medical Clinic";

            using var client = new SmtpClient(smtpHost, smtpPort)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(smtpUser, smtpPass)
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mailMessage.To.Add(to);

            await client.SendMailAsync(mailMessage);
            _logger.LogInformation("Email sent to {To} with subject {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", to);
        }
    }

    public async Task SendAppointmentConfirmationAsync(string to, Appointment appointment)
    {
        var subject = "Appointment Confirmation - Medical Clinic";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif; direction: rtl;'>
                <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #2c3e50;'>تأكيد الموعد</h2>
                    <p>مرحباً،</p>
                    <p>تم تأكيد موعدك بنجاح. تفاصيل الموعد:</p>
                    <table style='width: 100%; border-collapse: collapse; margin: 20px 0;'>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>التاريخ والوقت:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{appointment.AppointmentDateTime:yyyy-MM-dd HH:mm}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>الطبيب:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>Dr. {appointment.Doctor?.User?.FirstName} {appointment.Doctor?.User?.LastName}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>التخصص:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{appointment.Doctor?.Specialization}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>نوع الموعد:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{appointment.Type}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>المدة:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{appointment.DurationMinutes} دقيقة</td></tr>
                    </table>
                    <p>يرجى الحضور قبل 15 دقيقة من الموعد المحدد.</p>
                    <p>مع تحيات،<br>فريق العيادة الطبية</p>
                </div>
            </body>
            </html>";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendAppointmentReminderAsync(string to, Appointment appointment)
    {
        var subject = "Appointment Reminder - Medical Clinic";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif; direction: rtl;'>
                <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #e74c3c;'>تذكير بالموعد</h2>
                    <p>مرحباً،</p>
                    <p>هذا تذكير بموعدك غداً:</p>
                    <table style='width: 100%; border-collapse: collapse; margin: 20px 0;'>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>التاريخ والوقت:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{appointment.AppointmentDateTime:yyyy-MM-dd HH:mm}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>الطبيب:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>Dr. {appointment.Doctor?.User?.FirstName} {appointment.Doctor?.User?.LastName}</td></tr>
                    </table>
                    <p>يرجى الحضور قبل 15 دقيقة من الموعد المحدد.</p>
                    <p>مع تحيات،<br>فريق العيادة الطبية</p>
                </div>
            </body>
            </html>";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendPrescriptionReadyAsync(string to, Prescription prescription)
    {
        var subject = "Prescription Ready for Pickup - Medical Clinic";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif; direction: rtl;'>
                <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #27ae60;'>الوصفة الطبية جاهزة</h2>
                    <p>مرحباً،</p>
                    <p>وصفتك الطبية جاهزة للاستلام من الصيدلية:</p>
                    <table style='width: 100%; border-collapse: collapse; margin: 20px 0;'>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>الدواء:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{prescription.MedicationName}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>الجرعة:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{prescription.Dosage}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>التكرار:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{prescription.Frequency}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>المدة:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{prescription.DurationDays} يوم</td></tr>
                    </table>
                    <p>يرجى مراجعة الصيدلية لاستلام الدواء.</p>
                    <p>مع تحيات،<br>فريق العيادة الطبية</p>
                </div>
            </body>
            </html>";
        await SendEmailAsync(to, subject, body);
    }

    public async Task SendLabResultAvailableAsync(string to, MedicalRecord record)
    {
        var subject = "Lab Results Available - Medical Clinic";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif; direction: rtl;'>
                <div style='max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #3498db;'>نتائج التحاليل متاحة</h2>
                    <p>مرحباً،</p>
                    <p>نتائج التحاليل الخاصة بك متاحة الآن:</p>
                    <table style='width: 100%; border-collapse: collapse; margin: 20px 0;'>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>نوع التحليل:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{record.Title}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>الطبيب:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>Dr. {record.Doctor?.User?.FirstName} {record.Doctor?.User?.LastName}</td></tr>
                        <tr><td style='padding: 10px; border: 1px solid #ddd;'><strong>التاريخ:</strong></td><td style='padding: 10px; border: 1px solid #ddd;'>{record.CreatedAt:yyyy-MM-dd}</td></tr>
                    </table>
                    <p>يمكنك مراجعة النتائج من خلال بوابة المريض أو زيارة العيادة.</p>
                    <p>مع تحيات،<br>فريق العيادة الطبية</p>
                </div>
            </body>
            </html>";
        await SendEmailAsync(to, subject, body);
    }
}