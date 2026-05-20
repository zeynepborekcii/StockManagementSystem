using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using StockManagement.Application.Abstractions.Email;

namespace StockManagement.Infrastructure.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly MailSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<MailSettings> options, ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken cancellationToken = default)
    {
        ValidateSettings();

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder
        {
            HtmlBody = htmlBody,
            TextBody = textBody
        }.ToMessageBody();

        using var client = new SmtpClient();

        try
        {
            _logger.LogInformation(
                "SMTP password reset email send started. Host={SmtpHost}, Port={SmtpPort}, UserConfigured={UserConfigured}, FromEmail={FromEmail}, ToDomain={ToDomain}",
                _settings.SmtpHost,
                _settings.SmtpPort,
                !string.IsNullOrWhiteSpace(_settings.SmtpUser),
                _settings.FromEmail,
                GetDomain(toEmail));

            await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.StartTls, cancellationToken);
            _logger.LogInformation("SMTP connection succeeded. Host={SmtpHost}, Port={SmtpPort}, IsConnected={IsConnected}", _settings.SmtpHost, _settings.SmtpPort, client.IsConnected);

            await client.AuthenticateAsync(_settings.SmtpUser, _settings.SmtpPassword, cancellationToken);
            _logger.LogInformation("SMTP authentication succeeded for configured user {SmtpUser}.", _settings.SmtpUser);

            await client.SendAsync(message, cancellationToken);
            _logger.LogInformation("SMTP message accepted by server. RecipientDomain={ToDomain}", GetDomain(toEmail));
        }
        catch (MailKit.Security.AuthenticationException exception)
        {
            _logger.LogError(
                exception,
                "SMTP authentication failed for {SmtpUser}. For Gmail, enable 2-Step Verification and use a Gmail App Password; a normal Gmail password will not work.",
                _settings.SmtpUser);
            throw;
        }
        catch (SmtpCommandException exception)
        {
            _logger.LogError(
                exception,
                "SMTP command failed. StatusCode={StatusCode}, ErrorCode={ErrorCode}, ServerResponse={ServerResponse}",
                exception.StatusCode,
                exception.ErrorCode,
                exception.Message);
            throw;
        }
        catch (SmtpProtocolException exception)
        {
            _logger.LogError(exception, "SMTP protocol failure while sending email. ServerResponse={ServerResponse}", exception.Message);
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "SMTP email send failed before completion. Host={SmtpHost}, Port={SmtpPort}", _settings.SmtpHost, _settings.SmtpPort);
            throw;
        }
        finally
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync(true, cancellationToken);
                _logger.LogInformation("SMTP connection closed.");
            }
        }
    }

    private void ValidateSettings()
    {
        var missingFields = _settings.GetMissingRequiredFields();

        if (missingFields.Count > 0)
        {
            var message = $"MailSettings must be configured before sending email. Missing: {string.Join(", ", missingFields)}.";
            _logger.LogError(
                "{Message} Gmail requires 2-Step Verification and SmtpPassword must be a Gmail App Password, not the normal Gmail password.",
                message);
            throw new InvalidOperationException(message);
        }

        if (!MailboxAddress.TryParse(_settings.FromEmail, out _))
        {
            _logger.LogError("MailSettings.FromEmail is not a valid email address: {FromEmail}", _settings.FromEmail);
            throw new InvalidOperationException("MailSettings.FromEmail must be a valid email address.");
        }
    }

    private static string GetDomain(string email)
    {
        var atIndex = email.LastIndexOf('@');
        return atIndex >= 0 && atIndex < email.Length - 1 ? email[(atIndex + 1)..] : "unknown";
    }
}
