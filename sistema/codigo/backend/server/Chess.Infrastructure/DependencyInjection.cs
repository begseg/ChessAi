using Chess.Application.Abstractions;
using Chess.Application.Games;
using Chess.Infrastructure.Games;
using Chess.Infrastructure.Integrations;
using Chess.Infrastructure.Persistence;
using Chess.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddChessInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDataProtection().SetApplicationName("ChessModern.Local");
        services.AddDbContext<ChessDbContext>((serviceProvider, options) =>
        {
            var runtimeConfiguration = serviceProvider.GetRequiredService<IConfiguration>();
            var connectionString = runtimeConfiguration.GetConnectionString("ChessDatabase")
                ?? throw new InvalidOperationException("ConnectionStrings:ChessDatabase is required.");
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ChessDbContext).Assembly.FullName);
                sql.CommandTimeout(600);
            });
            if (runtimeConfiguration.GetValue<bool>("Diagnostics:EfCommands"))
            {
                options.LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information);
            }
        });
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<FeatureFlagOptions>(configuration.GetSection(FeatureFlagOptions.SectionName));
        services.AddSingleton<IFeatureFlagService, ConfigurationFeatureFlagService>();
        services.AddSingleton<IValidateOptions<TransactionalEmailOptions>, TransactionalEmailOptionsValidator>();
        services.AddOptions<TransactionalEmailOptions>().Bind(configuration.GetSection(TransactionalEmailOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<ChessAnalysisOptions>, ChessAnalysisOptionsValidator>();
        services.AddOptions<ChessAnalysisOptions>().Bind(configuration.GetSection(ChessAnalysisOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<JitsiOptions>, JitsiOptionsValidator>();
        services.AddOptions<JitsiOptions>().Bind(configuration.GetSection(JitsiOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<MercadoPagoOptions>, MercadoPagoOptionsValidator>();
        services.AddOptions<MercadoPagoOptions>().Bind(configuration.GetSection(MercadoPagoOptions.SectionName)).ValidateOnStart();
        services.AddHttpClient(nameof(MercadoPagoGateway), client => client.Timeout = TimeSpan.FromSeconds(20));
        services.AddSingleton<IValidateOptions<ClassroomAttendanceOptions>, ClassroomAttendanceOptionsValidator>();
        services.AddOptions<ClassroomAttendanceOptions>().Bind(configuration.GetSection(ClassroomAttendanceOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<ClassroomAttendancePolicy>();
        services.AddSingleton<IValidateOptions<ClassroomMessageModerationOptions>, ClassroomMessageModerationOptionsValidator>();
        services.AddOptions<ClassroomMessageModerationOptions>().Bind(configuration.GetSection(ClassroomMessageModerationOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<ClassroomMessageModerationPolicy>();
        services.AddSingleton<IValidateOptions<ClassroomRecordingRetentionOptions>, ClassroomRecordingRetentionOptionsValidator>();
        services.AddOptions<ClassroomRecordingRetentionOptions>().Bind(configuration.GetSection(ClassroomRecordingRetentionOptions.SectionName)).ValidateOnStart();
        services.AddScoped<IIdentityStore, IdentityStore>();
        services.AddScoped<IGameStore, GameStore>();
        services.AddScoped<IGameChallengeStore, GameChallengeStore>();
        services.AddScoped<IMatchmakingStore, MatchmakingStore>();
        services.AddScoped<IGameConfigurationPolicy, GameConfigurationPolicy>();
        services.AddScoped<IAdminQueryService, AdminQueryService>();
        services.AddScoped<IRecoveryReadinessService, RecoveryReadinessService>();
        services.AddScoped<IAuditQueryService, AuditQueryService>();
        services.AddScoped<IGameArbitrationService, GameArbitrationService>();
        services.AddScoped<IUserAdministrationService, UserAdministrationService>();
        services.AddScoped<IContentCatalogService, ContentCatalogService>();
        services.AddScoped<IMessagingCatalogService, MessagingCatalogService>();
        services.AddScoped<IAdministrativeContactService, AdministrativeContactService>();
        services.AddScoped<ISmtpConfigurationService, SmtpConfigurationService>();
        services.AddScoped<IMercadoPagoConfigurationService, MercadoPagoConfigurationService>();
        services.AddScoped<IBackofficeModulesService, BackofficeModulesService>();
        services.AddScoped<IBotCatalogService, BotCatalogService>();
        services.AddScoped<IAcademyAdministrationService, AcademyAdministrationService>();
        services.AddScoped<IAcademyScopeAccessService, AcademyScopeAccessService>();
        services.AddScoped<IPublicAcademyCatalogService, PublicAcademyCatalogService>();
        services.AddScoped<IStudentLearningService, StudentLearningService>();
        services.AddScoped<IMercadoPagoGateway, MercadoPagoGateway>();
        services.AddScoped<IAcademyPaymentService, AcademyPaymentService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationWriter, NotificationWriter>();
        services.AddScoped<INotificationOutboxDeliveryService, NotificationOutboxDeliveryService>();
        services.AddSingleton<NotificationOutboxMetrics>();
        services.AddScoped<ITeachingService, TeachingService>();
        services.AddScoped<IClassroomRecordingService, ClassroomRecordingService>();
        services.AddScoped<IClassroomRecordingRetentionService, ClassroomRecordingRetentionService>();
        services.AddScoped<IClassroomRecordingRetentionAuditQueryService, ClassroomRecordingRetentionAuditQueryService>();
        services.AddScoped<IClassroomModerationService, ClassroomModerationService>();
        services.AddScoped<ISocialService, SocialService>();
        services.AddScoped<ITournamentService, TournamentService>();
        services.AddScoped<ITournamentOperationsService, TournamentOperationsService>();
        services.AddScoped<ITournamentSchedulingService, TournamentSchedulingService>();
        services.AddScoped<ITournamentChatService, TournamentChatService>();
        services.AddScoped<ITournamentOperationalReadinessService, TournamentOperationalReadinessService>();
        services.AddScoped<ITeachingScopeAccessService, TeachingScopeAccessService>();
        services.AddScoped<IRealtimeResourceAccessService, RealtimeResourceAccessService>();
        services.AddScoped<IArenaTournamentService, ArenaTournamentService>();
        services.AddScoped<IRatingService, RatingService>();
        services.AddScoped<IProfileDashboardService, ProfileDashboardService>();
        services.AddScoped<ITrainingService, TrainingService>();
        services.AddScoped<IStudyService, StudyService>();
        services.AddScoped<ILegacyXmlStagingService, LegacyXmlStagingService>();
        services.AddScoped<ILegacyDataImportService, LegacyDataImportService>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ITransactionalEmailSender, SmtpTransactionalEmailSender>();
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<IFieldProtector, DataProtectionFieldProtector>();
        services.TryAddSingleton<IClassroomConnectionRevoker, NullClassroomConnectionRevoker>();
        services.TryAddSingleton<INotificationConnectionRevoker, NullNotificationConnectionRevoker>();
        services.TryAddSingleton<IGameConnectionRevoker, NullGameConnectionRevoker>();
        services.TryAddSingleton<IBattleRushConnectionRevoker, NullBattleRushConnectionRevoker>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IChessRulesEngine, GeraChessRulesEngine>();
        services.AddSingleton<IChessAnalysisService, ChessAnalysisService>();
        return services;
    }
}
