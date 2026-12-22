using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Administration;
using ERFWeb.Application.Features.Approvals;
using ERFWeb.Application.Features.Crm;
using ERFWeb.Application.Features.Authentication;
using ERFWeb.Application.Features.Delegations;
using ERFWeb.Application.Features.Entitlements;
using ERFWeb.Application.Features.Expenses;
using ERFWeb.Application.Features.Lookups;
using ERFWeb.Application.Features.MdmpiApp;
using ERFWeb.Application.Features.Notifications;
using ERFWeb.Application.Features.Reporting;
using ERFWeb.Application.Features.Support;
using ERFWeb.Application.Features.Testing;
using ERFWeb.Application.Features.Verification;
using ERFWeb.Infrastructure.Administration;
using ERFWeb.Infrastructure.Approvals;
using ERFWeb.Infrastructure.Authentication;
using ERFWeb.Infrastructure.Authorization;
using ERFWeb.Infrastructure.Crm;
using ERFWeb.Infrastructure.Entitlements;
using ERFWeb.Infrastructure.Expenses;
using ERFWeb.Infrastructure.Lookups;
using ERFWeb.Infrastructure.MdmpiApp;
using ERFWeb.Infrastructure.Notifications;
using ERFWeb.Infrastructure.Persistence;
using ERFWeb.Infrastructure.Reporting;
using ERFWeb.Infrastructure.Services;
using ERFWeb.Infrastructure.Support;
using ERFWeb.Infrastructure.Testing;
using ERFWeb.Infrastructure.Verification;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace ERFWeb.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the EF Core context (Npgsql + snake_case) and infrastructure services.</summary>
    public static IServiceCollection AddErfWebInfrastructure(this IServiceCollection services, string connectionString, string? mdmpiAppConnectionString = null)
    {
        // EnableRetryOnFailure makes the transaction runner replay a whole unit of work when
        // PostgreSQL reports a transient error — including serialization failures (40001) that two
        // concurrent serializable transactions produce when they both bump the same counter row.
        services.AddDbContext<ErfDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure(maxRetryCount: 3))
                .UseSnakeCaseNamingConvention());

        // Cross-cutting
        services.AddScoped<IClock, SystemClock>();
        services.AddScoped<IDatabaseHealthCheck, DatabaseHealthCheck>();
        services.AddScoped<ITransactionRunner, EfTransactionRunner>();
        services.AddScoped<IWorkflowAuditWriter, WorkflowAuditWriter>();
        services.AddScoped<IUserAuthenticator, UserAuthenticator>();
        // Logs every workflow event, texts through Lasius (SmsApprovalNotifier) and emails the R47
        // over SMTP (EmailApprovalNotifier), each layer wrapping the one before.
        services.AddScoped<LoggingApprovalNotifier>();
        services.AddScoped<SmsApprovalNotifier>();
        services.AddScoped<IApprovalNotifier, EmailApprovalNotifier>();

        // Reporting (Phase 1)
        services.AddOptions<R47ReportOptions>();
        services.AddScoped<IExpenseReportDocumentLoader, ExpenseReportDocumentLoader>();
        services.AddSingleton<IExpenseReportPdfRenderer, R47PdfRenderer>();
        services.AddScoped<IReportAccessPolicy, ReportAccessPolicy>();

        // Authoring & filing (Phase 2)
        services.AddOptions<AttachmentOptions>();
        services.AddOptions<ReferenceNumberOptions>();
        services.AddScoped<IReferenceNumberGenerator, ReferenceNumberGenerator>();
        services.AddScoped<ReportEditGate>();
        services.AddScoped<ExpenseReportDetailLoader>();
        services.AddScoped<IExpenseReportService, ExpenseReportService>();
        services.AddScoped<IExpenseLineService, ExpenseLineService>();
        services.AddScoped<ICashAdvanceService, CashAdvanceService>();
        services.AddScoped<IReceiptAttachmentService, ReceiptAttachmentService>();
        services.AddScoped<IReportFilingService, ReportFilingService>();
        services.AddScoped<ILookupService, LookupService>();

        // Administration & accounts (Phase 1)
        services.AddScoped<UserDetailReader>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<ISignatureApprovalService, SignatureApprovalService>();
        services.AddScoped<IRoleGrantService, RoleGrantService>();
        services.AddScoped<IMasterDataService, MasterDataService>();
        services.AddScoped<IFareModeAdminService, FareModeAdminService>();
        services.AddScoped<ISystemSettingsService, SystemSettingsService>();
        services.AddScoped<IR47DesignService, R47DesignService>();
        services.AddScoped<IAdminAuditService, AdminAuditService>();

        // Scope & rates, Level 2 only (Phase 2)
        services.AddScoped<EntitlementContext>();
        services.AddScoped<IApprovalRouter, ApprovalRouter>();
        services.AddScoped<IScopeService, ScopeService>();
        services.AddScoped<IRateService, RateService>();
        services.AddScoped<IEntitlementChangeNotifier, LoggingEntitlementChangeNotifier>();

        // Two-level approval & Finance (Phase 5)
        services.AddScoped<IApprovalService, ApprovalService>();
        services.AddScoped<IDelegationLookup, DelegationLookup>();
        services.AddScoped<IDelegationService, DelegationService>();
        services.AddScoped<IFinanceService, FinanceService>();
        services.AddScoped<CreditScheduleService>();
        services.AddScoped<ICreditScheduleService>(sp => sp.GetRequiredService<CreditScheduleService>());
        services.AddScoped<ICreditScheduleReader>(sp => sp.GetRequiredService<CreditScheduleService>());
        services.AddScoped<VerificationReader>();
        services.AddScoped<IVerificationService, VerificationService>();

        // Summaries and exports (Phase 7)
        services.AddScoped<IExpenseSummaryService, ExpenseSummaryService>();
        services.AddScoped<ICostCenterBudgetService, CostCenterBudgetService>();
        services.AddScoped<IDailyMealClaimService, DailyMealClaimService>();
        services.AddSingleton<ExportRenderer>();
        services.AddScoped<IExportService, ExportService>();

        // Notification SMS through the Lasius gateway; the URL and API key come from appsettings.json.
        services.AddOptions<LasiusOptions>();
        // On a test install (App:Mode Test) both gateways send to the App:TestRecipient account only.
        services.AddHttpClient<LasiusSmsGateway>((sp, client) =>
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, sp.GetRequiredService<IOptions<LasiusOptions>>().Value.TimeoutSeconds)));
        services.AddScoped<TestModeRecipients>();
        services.AddScoped<ISmsGateway, TestModeSmsGateway>();
        services.AddScoped<ISmsService, SmsService>();

        // CRM employee and activity lookups (read-only); the base URL and API key come from appsettings.json.
        services.AddOptions<CrmOptions>();
        services.AddHttpClient<ICrmEmployeeDirectory, CrmEmployeeDirectory>((sp, client) =>
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, sp.GetRequiredService<IOptions<CrmOptions>>().Value.TimeoutSeconds)));
        services.AddHttpClient<ICrmActivityDirectory, CrmActivityDirectory>((sp, client) =>
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, sp.GetRequiredService<IOptions<CrmOptions>>().Value.TimeoutSeconds)));
        services.AddScoped<CrmActivityClaimCheck>();
        services.AddScoped<WorkWithMealCheck>();
        services.AddScoped<DuplicateMealCheck>();
        services.AddScoped<ICrmActivityPickService, CrmActivityPickService>();
        services.AddScoped<ICrmCalendarService, CrmCalendarService>();

        // MDMPI.App Collection activity (Field calendar): mdmpi_app_db, read-only, optional. MDMPI.App names columns
        // in lower case without underscores; no retry, so an unreachable database answers quickly. Not configured,
        // the context has no connection and CollectionActivityDirectory answers before using it.
        var mdmpiApp = new MdmpiAppOptions(mdmpiAppConnectionString);
        services.AddSingleton(mdmpiApp);
        services.AddDbContext<MdmpiAppDbContext>(options =>
            (mdmpiApp.IsConfigured
                ? options.UseNpgsql(mdmpiApp.ConnectionString, npgsql => npgsql.CommandTimeout(10))
                : options.UseNpgsql())
                .UseLowerCaseNamingConvention()
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
        services.AddScoped<ICollectionActivityDirectory, CollectionActivityDirectory>();

        // MDMPI.App's Firebase users (name, mobile, email to prefill the user form): optional, read-only service account.
        services.AddOptions<MdmpiAppFirebaseOptions>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(GoogleServiceAccountTokenSource.HttpClientName);
        services.AddSingleton<IGoogleAccessTokenSource, GoogleServiceAccountTokenSource>();
        services.AddHttpClient<IMdmpiAppUserDirectory, FirebaseUserDirectory>((sp, client) =>
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, sp.GetRequiredService<IOptions<MdmpiAppFirebaseOptions>>().Value.TimeoutSeconds)));

        // Report email over SMTP (MailKit); host, sender and login come from appsettings.json.
        services.AddOptions<SmtpOptions>();
        services.AddSingleton<MailKitEmailGateway>();
        services.AddScoped<IEmailGateway, TestModeEmailGateway>();
        services.AddScoped<IReportEmailService, ReportEmailService>();

        // Daily SLA reminders (Phase 8.4); the API's ApprovalReminderJob runs it when Reminders:Enabled is true.
        services.AddOptions<ReminderOptions>();
        services.AddScoped<IApprovalReminderService, ApprovalReminderService>();
        services.AddScoped<IReminderStatusService, ReminderStatusService>();
        services.AddScoped<IFinancePendingNoticeService, FinancePendingNoticeService>();

        // Contact IMS: concerns to the Rules page recipients by SMS and email.
        services.AddScoped<SupportConcernNotifier>();
        services.AddOptions<FwmsTtpOptions>();
        services.AddHttpClient<FwmsTtpClient>((sp, client) =>
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, sp.GetRequiredService<IOptions<FwmsTtpOptions>>().Value.TimeoutSeconds)));
        services.AddScoped<FwmsTtpSender>();
        services.AddScoped<ISupportConcernService, SupportConcernService>();

        services.AddScoped<IAdminEntryService, AdminEntryService>();

        // Test-only deletes of test data; refused unless App:Mode is Test.
        services.AddOptions<AppModeOptions>();
        services.AddScoped<ITestDataService, TestDataService>();

        return services;
    }
}
