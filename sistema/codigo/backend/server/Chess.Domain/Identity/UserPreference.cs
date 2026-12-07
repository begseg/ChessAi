using Chess.Domain.Common;

namespace Chess.Domain.Identity;

public enum BoardOrientationPreference { White, Black }
public enum BoardCoordinatePreference { None, Inner, Outer, Full }

public sealed class UserPreference
{
    private UserPreference() { }
    public Guid UserId { get; private set; }
    public BoardOrientationPreference BoardOrientation { get; private set; }
    public bool ReducedMotion { get; private set; }
    public Guid? BoardThemeId { get; private set; }
    public Guid? BoardBorderThemeId { get; private set; }
    public Guid? PieceCollectionId { get; private set; }
    public Guid? PieceVariantId { get; private set; }
    public decimal PieceSize { get; private set; } = 1m;
    public BoardCoordinatePreference BoardCoordinates { get; private set; } = BoardCoordinatePreference.Outer;
    public bool AutoQueenPromotion { get; private set; }
    public bool ShowOpponentConfiguration { get; private set; } = true;
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static UserPreference Create(Guid userId, DateTimeOffset now) => userId == Guid.Empty
        ? throw new DomainException("identity.invalid_session", "The current session is invalid.")
        : new UserPreference { UserId = userId, BoardOrientation = BoardOrientationPreference.White, UpdatedAtUtc = now };

    public void Update(BoardOrientationPreference boardOrientation, bool reducedMotion, DateTimeOffset now)
    {
        BoardOrientation = boardOrientation;
        ReducedMotion = reducedMotion;
        UpdatedAtUtc = now;
    }

    public void UpdateAppearance(Guid? boardThemeId, Guid? boardBorderThemeId, Guid? pieceCollectionId, Guid? pieceVariantId, decimal pieceSize, BoardCoordinatePreference boardCoordinates, bool autoQueenPromotion, bool showOpponentConfiguration, DateTimeOffset now)
    {
        if (pieceSize is < 0.6m or > 1.5m) throw new DomainException("identity.invalid_preferences", "The supplied preferences are invalid.");
        BoardThemeId = boardThemeId; BoardBorderThemeId = boardBorderThemeId; PieceCollectionId = pieceCollectionId; PieceVariantId = pieceVariantId;
        PieceSize = pieceSize; BoardCoordinates = boardCoordinates; AutoQueenPromotion = autoQueenPromotion; ShowOpponentConfiguration = showOpponentConfiguration; UpdatedAtUtc = now;
    }
}
