namespace KapSolb.Services.Interfaces;

public interface IEmailSmsService
{
    Task SendEmailAsync(string toEmail, string subject, string body);
    Task SendSmsAsync(string phoneNumber, string message);
    Task SendResetCodeAsync(string toEmail, string code);
}