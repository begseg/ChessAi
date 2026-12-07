using Chess.Application.Identity;

namespace Chess.Domain.Tests.Identity;

public sealed class PasswordPolicyTests
{
    [Theory]
    [InlineData("A123!!")]
    [InlineData("ChessA123!!")]
    public void Accepts_TheChessReferencePasswordPolicy(string password)
    {
        Assert.True(PasswordPolicy.IsSatisfiedBy(password));
    }

    [Theory]
    [InlineData("A12!!")]
    [InlineData("abc123!!")]
    [InlineData("A12!!abc")]
    [InlineData("A123!abc")]
    public void Rejects_PasswordsOutsideTheChessReferencePolicy(string password)
    {
        Assert.False(PasswordPolicy.IsSatisfiedBy(password));
    }
}
