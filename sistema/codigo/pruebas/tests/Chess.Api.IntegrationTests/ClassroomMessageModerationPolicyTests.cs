using Chess.Domain.Common;
using Chess.Infrastructure.Integrations;
using Microsoft.Extensions.Options;

namespace Chess.Api.IntegrationTests;

public sealed class ClassroomMessageModerationPolicyTests
{
    [Fact]
    public void BlockedTerms_AreRejectedWithoutChangingValidMessages()
    {
        var policy = new ClassroomMessageModerationPolicy(Options.Create(new ClassroomMessageModerationOptions { BlockedTerms = ["phishing"] }));
        policy.EnsureAllowed("Revisen el ejercicio de hoy.");
        var exception = Assert.Throws<DomainException>(() => policy.EnsureAllowed("Enlace de PHISHING"));
        Assert.Equal("classroom_message.moderated", exception.Code);
    }
}
