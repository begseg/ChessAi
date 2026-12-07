namespace Chess.Domain.Identity;

public sealed class UserRoleAssignment
{
    private UserRoleAssignment()
    {
    }

    private UserRoleAssignment(Guid id, Guid userId, SystemRole role, DateTimeOffset assignedAtUtc)
    {
        Id = id;
        UserId = userId;
        Role = role;
        AssignedAtUtc = assignedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public SystemRole Role { get; private set; }

    public DateTimeOffset AssignedAtUtc { get; private set; }

    public static UserRoleAssignment Create(Guid userId, SystemRole role, DateTimeOffset now) =>
        new(Guid.NewGuid(), userId, role, now);
}
