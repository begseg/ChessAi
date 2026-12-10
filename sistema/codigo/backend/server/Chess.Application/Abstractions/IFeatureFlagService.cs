namespace Chess.Application.Abstractions;

public interface IFeatureFlagService
{
    bool IsEnabled(string flagName, Guid? userId = null);
    IReadOnlyDictionary<string, bool> EvaluateKnownFlags(Guid? userId = null);
}

public static class FeatureFlagNames
{
    public const string TransactionalEmailNotifications = "notifications.transactional-email";
    public const string TelegramNotifications = "notifications.telegram";
    public const string ConnectedPlayerBots = "bots.connected-players";

    public static readonly IReadOnlyList<string> All =
    [
        TransactionalEmailNotifications,
        TelegramNotifications,
        ConnectedPlayerBots
    ];
}
