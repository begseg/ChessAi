using Chess.Domain.Identity;
namespace Chess.Domain.Tests.Identity;
public sealed class AuditEventTests { [Fact] public void Create_StoresSafeMetadataOnly() { var audit = AuditEvent.Create(Guid.NewGuid(), "post", "/api/v1/session/profile", 200, "trace", DateTimeOffset.UtcNow); Assert.Equal("POST", audit.Method); Assert.Equal(200, audit.StatusCode); } }
