using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class ClassroomMessageTests
{
    [Fact]
    public void Create_TrimsValidPlainTextMessage()
    {
        var commandId = Guid.NewGuid();
        var message = ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "  Hola, equipo.  ", DateTimeOffset.UtcNow, commandId);

        Assert.Equal("Hola, equipo.", message.Body);
        Assert.Equal(commandId, message.CommandId);
    }

    [Fact]
    public void Create_RejectsEmptyOrOversizedMessage()
    {
        Assert.Throws<DomainException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), " ", DateTimeOffset.UtcNow));
        Assert.Throws<DomainException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), new string('x', 1201), DateTimeOffset.UtcNow));
        Assert.Throws<DomainException>(() => ClassroomMessage.Create(Guid.NewGuid(), Guid.NewGuid(), "Hola", DateTimeOffset.UtcNow, Guid.Empty));
    }
}
