using StockManagement.API.Extensions;
using StockManagement.Application;
using StockManagement.Infrastructure.Extensions;
using StockManagement.Infrastructure;
using QuestPDF.Infrastructure;
using StockManagement.Infrastructure.Email;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;

builder.Services
    .AddPresentation()
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

LogDevelopmentMailSettingsDiagnostics(app);

await app.Services.InitialiseInfrastructureAsync();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    Service = "StockManagement.API",
    Status = "Running"
}));

app.Run();

static void LogDevelopmentMailSettingsDiagnostics(WebApplication app)
{
    if (!app.Environment.IsDevelopment())
    {
        return;
    }

    var mailSettings = app.Configuration
        .GetSection(MailSettings.SectionName)
        .Get<MailSettings>() ?? new MailSettings();
    var missingFields = mailSettings.GetMissingRequiredFields();

    if (missingFields.Count > 0)
    {
        app.Logger.LogWarning(
            "MailSettings is incomplete in Development. Missing: {MissingFields}. Forgot-password responses remain generic, but reset emails will not be sent until Gmail SMTP is configured. Gmail requires 2-Step Verification and SmtpPassword must be a Gmail App Password, not the normal Gmail password.",
            string.Join(", ", missingFields));
    }
}
