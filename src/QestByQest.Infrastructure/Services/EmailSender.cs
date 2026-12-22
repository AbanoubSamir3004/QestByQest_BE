using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using QestByQest.Application.Abstractions;
using QestByQest.Infrastructure.Options;

namespace QestByQest.Infrastructure.Services;

public class EmailSender(IOptions<SmtpOptions> options, IHostEnvironment environment, ILogger<EmailSender> logger)
    : IEmailSender
{
    public async Task SendPasswordResetCodeAsync(string email, string code, string language, CancellationToken ct)
    {
        var smtp = options.Value;
        if (string.IsNullOrWhiteSpace(smtp.Host))
        {
            if (environment.IsDevelopment())
                logger.LogWarning("SMTP is not configured. Password reset code for {Email}: {Code}", email, code);
            else
                logger.LogError("SMTP is not configured; the password reset email was not sent.");
            return;
        }

        var arabic = language == "ar";
        var message = new MimeMessage
        {
            Subject = arabic ? "كود استرجاع كلمة السر - قسط بقسط" : "Your Qest by Qest password reset code",
            Body = new TextPart("plain")
            {
                Text = arabic
                    ? $"كود استرجاع كلمة السر: {code}\nالكود صالح لدقائق قليلة. لو مطلبتوش تجاهل الرسالة."
                    : $"Your password reset code is: {code}\nIt is valid for a few minutes. Ignore this email if you did not ask for it."
            }
        };
        message.From.Add(MailboxAddress.Parse(smtp.From));
        message.To.Add(MailboxAddress.Parse(email));

        using var client = new SmtpClient();
        await client.ConnectAsync(smtp.Host, smtp.Port, SecureSocketOptions.StartTlsWhenAvailable, ct);
        if (!string.IsNullOrEmpty(smtp.User)) await client.AuthenticateAsync(smtp.User, smtp.Password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
