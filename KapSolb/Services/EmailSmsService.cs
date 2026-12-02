using System.Net;
using System.Net.Mail;
using KapSolb.Services.Interfaces;

namespace KapSolb.Services;

// Sends email through SMTP if an "Email" section is set up (User Secrets or appsettings.json).
// If not, the message is written to the Output window so you can still test.
// Verification is by EMAIL only. SMS is only simulated (for the announcement checkbox).
public class EmailSmsService : IEmailSmsService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailSmsService> _logger;

    public EmailSmsService(IConfiguration config, ILogger<EmailSmsService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
        var host = _config["Email:SmtpHost"];

        if (string.IsNullOrWhiteSpace(host))
        {
            _logger.LogWarning("EMAIL (not sent - no SMTP set up) To: {To} | {Subject} | {Body}",
                toEmail, subject, body);
            return;
        }

        var port = int.Parse(_config["Email:SmtpPort"] ?? "587");
        var username = _config["Email:Username"] ?? "";
        var password = _config["Email:Password"] ?? "";
        var from = _config["Email:From"] ?? username;

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(username, password)
        };

        using var message = new MailMessage(from, toEmail, subject, body);
        await client.SendMailAsync(message);
    }

    // No SMS provider connected: messages are only logged (simulated).
    public Task SendSmsAsync(string phoneNumber, string message)
    {
        _logger.LogInformation("SMS (simulated) To: {Phone} | {Message}", phoneNumber, message);
        return Task.CompletedTask;
    }

    public Task SendResetCodeAsync(string toEmail, string code)
    {
        return SendEmailAsync(
            toEmail,
            "KapSolb password reset code",
            $"Your KapSolb verification code is {code}. It expires in 15 minutes.");
    }
}