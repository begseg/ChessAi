namespace Chess.Application.Abstractions;

/// <summary>Authoritative availability checks for game catalogs configured by BackOffice.</summary>
public interface IGameConfigurationPolicy
{
    Task EnsureActiveVariantAsync(string variant, CancellationToken cancellationToken);
    Task EnsureActiveTimeControlAsync(string timeControl, CancellationToken cancellationToken);
}
