namespace StockManagement.Infrastructure.Email;

public sealed class MailSettings
{
    public const string SectionName = "MailSettings";

    public string SmtpHost { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public string SmtpUser { get; set; } = string.Empty;

    public string SmtpPassword { get; set; } = string.Empty;

    public string FromEmail { get; set; } = string.Empty;

    public string FromName { get; set; } = "Stock Management System";

    public string FrontendBaseUrl { get; set; } = "http://localhost:4200";

    public IReadOnlyCollection<string> GetMissingRequiredFields()
    {
        var missingFields = new List<string>();

        if (string.IsNullOrWhiteSpace(SmtpHost))
        {
            missingFields.Add(nameof(SmtpHost));
        }

        if (SmtpPort <= 0)
        {
            missingFields.Add(nameof(SmtpPort));
        }

        if (string.IsNullOrWhiteSpace(SmtpUser))
        {
            missingFields.Add(nameof(SmtpUser));
        }

        if (string.IsNullOrWhiteSpace(SmtpPassword))
        {
            missingFields.Add(nameof(SmtpPassword));
        }

        if (string.IsNullOrWhiteSpace(FromEmail))
        {
            missingFields.Add(nameof(FromEmail));
        }

        return missingFields;
    }
}
