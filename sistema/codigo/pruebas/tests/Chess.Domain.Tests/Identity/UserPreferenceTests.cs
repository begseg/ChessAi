using Chess.Domain.Identity;

namespace Chess.Domain.Tests.Identity;

public sealed class UserPreferenceTests
{
    [Fact]
    public void Update_PersistsBoardOrientationAndReducedMotion()
    {
        var preference = UserPreference.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);
        preference.Update(BoardOrientationPreference.Black, true, DateTimeOffset.UtcNow.AddMinutes(1));

        Assert.Equal(BoardOrientationPreference.Black, preference.BoardOrientation);
        Assert.True(preference.ReducedMotion);
    }

    [Fact]
    public void UpdateAppearanceAcceptsLegacyCompleteCoordinatesAndMaximumPieceSize()
    {
        var preference = UserPreference.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);

        preference.UpdateAppearance(null, null, null, null, 1.5m, BoardCoordinatePreference.Full, true, false, DateTimeOffset.UtcNow.AddMinutes(1));

        Assert.Equal(1.5m, preference.PieceSize);
        Assert.Equal(BoardCoordinatePreference.Full, preference.BoardCoordinates);
        Assert.True(preference.AutoQueenPromotion);
        Assert.False(preference.ShowOpponentConfiguration);
    }
}
