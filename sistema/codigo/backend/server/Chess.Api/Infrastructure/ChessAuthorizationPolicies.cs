using Chess.Domain.Identity;
using Microsoft.AspNetCore.Authorization;

namespace Chess.Api.Infrastructure;

/// <summary>
/// Canonical API authorization policy names and role scopes.
/// Controllers use this registry so route metadata cannot drift from startup configuration.
/// </summary>
internal static class ChessAuthorizationPolicies
{
    public const string Backoffice = "Backoffice";
    public const string MigrationAdministration = "MigrationAdministration";
    public const string AuditAdministration = "AuditAdministration";
    public const string SystemAdministration = "SystemAdministration";
    public const string TechnicalOperations = "TechnicalOperations";
    public const string UserDirectoryRead = "UserDirectoryRead";
    public const string UserAdministration = "UserAdministration";

    public static AuthorizationBuilder AddChessAuthorizationPolicies(this AuthorizationBuilder builder) => builder
        .AddPolicy(Backoffice, policy => policy.RequireRole(SystemRole.Administrator.ToString(), SystemRole.Architect.ToString(), SystemRole.AcademyOwner.ToString()))
        .AddPolicy(MigrationAdministration, policy => policy.RequireRole(SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()))
        .AddPolicy(AuditAdministration, policy => policy.RequireRole(SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()))
        .AddPolicy(SystemAdministration, policy => policy.RequireRole(SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()))
        .AddPolicy(TechnicalOperations, policy => policy.RequireRole(SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()))
        // Legacy users_select was independent from the transactional user maintenance rights.
        .AddPolicy(UserDirectoryRead, policy => policy.RequireRole(SystemRole.Administrator.ToString(), SystemRole.Architect.ToString(), SystemRole.OperationsAssistant.ToString()))
        .AddPolicy(UserAdministration, policy => policy.RequireRole(SystemRole.Administrator.ToString(), SystemRole.Architect.ToString()));
}
