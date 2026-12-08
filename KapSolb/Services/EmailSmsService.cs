using KapSolb.Services.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace KapSolb.Services;

// Sends email through SMTP (MailKit) if an "Email" section is set up (User Secrets).
// If not, the message is written to the Output window so you can still test.
// Verification is by EMAIL only. SMS is only simulated (for the announcement checkbox).
public class EmailSmsService : IEmailSmsService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailSmsService> _logger;
    private readonly IHostEnvironment _env;

    public EmailSmsService(IConfiguration config, ILogger<EmailSmsService> logger, IHostEnvironment env)
    {
        _config = config;
        _logger = logger;
        _env = env;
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
        var password = (_config["Email:Password"] ?? "").Replace(" ", "");
        var from = _config["Email:From"] ?? username;

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("KapSolb", from));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };

            using var client = new SmtpClient();
            client.Timeout = 20000; // 20 seconds

            var security = port == 465
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

            await client.ConnectAsync(host, port, security);
            await client.AuthenticateAsync(username, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            _logger.LogInformation("EMAIL sent To: {To} | {Subject}", toEmail, subject);
        }
        catch (Exception ex)
        {
            // Do not crash the page for the resident. Log the real reason instead.
            _logger.LogError(ex, "EMAIL FAILED To: {To} | {Subject}", toEmail, subject);

            // While developing only: show the message so Reset Password can still be tested
            if (_env.IsDevelopment())
            {
                _logger.LogWarning("EMAIL (dev fallback) To: {To} | {Body}", toEmail, body);
            }
        }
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