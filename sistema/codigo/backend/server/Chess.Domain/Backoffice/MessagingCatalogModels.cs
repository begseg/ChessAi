using Chess.Domain.Common;

namespace Chess.Domain.Backoffice;

public sealed class Announcement
{
    private Announcement() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; } = string.Empty;
    public string ShortDescription { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? ImagePath { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset EndsAtUtc { get; private set; }
    public PublicationStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string? PublicImagePath => IsManagedImage(ImagePath) ? ImagePath : null;
    public static Announcement Create(string title, string shortDescription, string description, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, PublicationStatus status, DateTimeOffset now)
    {
        var item = new Announcement { CreatedAtUtc = now };
        item.Update(title, shortDescription, description, startsAtUtc, endsAtUtc, status, now);
        return item;
    }
    public void Update(string title, string shortDescription, string description, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, PublicationStatus status, DateTimeOffset now)
    {
        if (endsAtUtc < startsAtUtc) throw new DomainException("announcement.invalid_window", "Announcement end must be after its start.");
        Title = ManagedEntity.Required(title, 200); ShortDescription = ManagedEntity.Required(shortDescription, 500); Description = ManagedEntity.Required(description, 4000);
        StartsAtUtc = startsAtUtc; EndsAtUtc = endsAtUtc; Status = status; UpdatedAtUtc = now;
    }
    public void SetImage(string? path) => ImagePath = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
    private bool IsManagedImage(string? path) => path?.StartsWith($"/uploads/messages/announcements/{Id:D}/image.", StringComparison.Ordinal) == true;
}

public sealed class Broadcast
{
    private Broadcast() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string LinkUrl { get; private set; } = string.Empty;
    public string? ImagePath { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset? EndsAtUtc { get; private set; }
    public PublicationStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public string? PublicImagePath => IsManagedImage(ImagePath) ? ImagePath : null;
    public static Broadcast Create(string title, string description, string linkUrl, DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc, PublicationStatus status, DateTimeOffset now)
    {
        var item = new Broadcast { CreatedAtUtc = now };
        item.Update(title, description, linkUrl, startsAtUtc, endsAtUtc, status, now);
        return item;
    }
    public void Update(string title, string description, string linkUrl, DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc, PublicationStatus status, DateTimeOffset now)
    {
        if (endsAtUtc.HasValue && endsAtUtc < startsAtUtc) throw new DomainException("broadcast.invalid_window", "Broadcast end must be after its start.");
        if (!Uri.TryCreate(linkUrl?.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(uri.UserInfo)) throw new DomainException("broadcast.invalid_link", "Broadcast link must be a safe HTTP or HTTPS URL.");
        Title = ManagedEntity.Required(title, 200); Description = (description ?? string.Empty).Trim(); if (Description.Length > 4000) throw new DomainException("broadcast.description_too_long", "Broadcast description is too long.");
        LinkUrl = uri.AbsoluteUri; StartsAtUtc = startsAtUtc; EndsAtUtc = endsAtUtc; Status = status; UpdatedAtUtc = now;
    }
    public void SetImage(string? path) => ImagePath = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
    private bool IsManagedImage(string? path) => path?.StartsWith($"/uploads/messages/broadcasts/{Id:D}/image.", StringComparison.Ordinal) == true;
}
