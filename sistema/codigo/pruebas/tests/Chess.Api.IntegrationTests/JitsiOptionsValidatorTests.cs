using Chess.Infrastructure.Integrations;

namespace Chess.Api.IntegrationTests;

public sealed class JitsiOptionsValidatorTests
{
    [Theory]
    [InlineData("meet.jit.si")]
    [InlineData("jitsi2.lexonlms.com")]
    [InlineData("JITSI.EXAMPLE.TEST")]
    public void AcceptsHostnameOnlyConfiguration(string domain)
    {
        Assert.True(JitsiOptionsValidator.IsValidDomain(domain));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" https://meet.jit.si")]
    [InlineData("https://meet.jit.si")]
    [InlineData("meet.jit.si/room")]
    [InlineData("meet.jit.si:8443")]
    [InlineData("meet.jit.si?room=one")]
    public void RejectsUrlOrAmbiguousProviderConfiguration(string domain)
    {
        Assert.False(JitsiOptionsValidator.IsValidDomain(domain));
    }
}
