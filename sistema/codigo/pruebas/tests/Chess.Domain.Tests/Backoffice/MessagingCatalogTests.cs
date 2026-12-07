using Chess.Domain.Backoffice;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Backoffice;

public sealed class MessagingCatalogTests
{
    [Fact]
    public void Keeps_an_announcement_within_a_valid_publication_window()
    {
        var now = DateTimeOffset.UtcNow;
        var announcement = Announcement.Create("Torneo abierto", "Inscríbete hoy", "Detalles del torneo", now, now.AddDays(1), PublicationStatus.Active, now);
        announcement.SetImage($"/uploads/messages/announcements/{announcement.Id:D}/image.webp");

        Assert.Equal(PublicationStatus.Active, announcement.Status);
        Assert.Equal($"/uploads/messages/announcements/{announcement.Id:D}/image.webp", announcement.PublicImagePath);
        Assert.Throws<DomainException>(() => announcement.Update("Torneo", "Corto", "Detalle", now, now.AddMinutes(-1), PublicationStatus.Active, now));
    }

    [Fact]
    public void Accepts_only_safe_http_links_for_broadcasts()
    {
        var now = DateTimeOffset.UtcNow;
        var broadcast = Broadcast.Create("Final en vivo", "Sigue la partida", "https://stream.example.test/final", now, null, PublicationStatus.Draft, now);

        Assert.Equal("https://stream.example.test/final", broadcast.LinkUrl);
        Assert.Throws<DomainException>(() => Broadcast.Create("Final", "", "javascript:alert(1)", now, null, PublicationStatus.Active, now));
    }
}
