using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;
internal sealed class AdministrativeContactService(ChessDbContext db, IClock clock) : IAdministrativeContactService
{
    public async Task<IReadOnlyCollection<AdministrativeContactDto>> ListAsync(CancellationToken ct) => (await db.AdministrativeContacts.AsNoTracking().OrderByDescending(x => x.IsPreferred).ThenBy(x => x.LastName).ThenBy(x => x.FirstName).ToListAsync(ct)).Select(Map).ToArray();
    public async Task<AdministrativeContactDto> GetAsync(Guid id, CancellationToken ct) => Map(await db.AdministrativeContacts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("contact.not_found", "Contact was not found."));
    public async Task<AdministrativeContactDto> CreateAsync(SaveAdministrativeContactRequest request, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var becomesPreferred = request.IsActive && (request.IsPreferred || !await db.AdministrativeContacts.AnyAsync(x => x.IsActive && x.IsPreferred, ct));
        var item = AdministrativeContact.Create(request.FirstName, request.LastName, request.MobilePhone, request.Email, request.IsActive, false, now);
        db.AdministrativeContacts.Add(item);
        await SaveWithPreferredContactAsync(item.Id, becomesPreferred, now, ct);
        return Map(item);
    }

    public async Task<AdministrativeContactDto> UpdateAsync(Guid id, SaveAdministrativeContactRequest request, CancellationToken ct)
    {
        var item = await db.AdministrativeContacts.SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new DomainException("contact.not_found", "Contact was not found.");
        var now = clock.UtcNow;
        var becomesPreferred = request.IsActive && request.IsPreferred;
        item.Update(request.FirstName, request.LastName, request.MobilePhone, request.Email, request.IsActive, false, now);
        await SaveWithPreferredContactAsync(item.Id, becomesPreferred, now, ct);
        return Map(item);
    }

    private async Task SaveWithPreferredContactAsync(Guid id, bool becomesPreferred, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (becomesPreferred)
        {
            var otherPreferred = await db.AdministrativeContacts.Where(x => x.Id != id && x.IsPreferred).ToListAsync(ct);
            foreach (var contact in otherPreferred) contact.ClearPreferred(now);
            await db.SaveChangesAsync(ct);
            var target = await db.AdministrativeContacts.SingleAsync(x => x.Id == id, ct);
            target.SetPreferred(now);
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static AdministrativeContactDto Map(AdministrativeContact x) => new(x.Id, x.FirstName, x.LastName, x.MobilePhone, x.Email, x.IsActive, x.IsPreferred, x.CreatedAtUtc, x.UpdatedAtUtc);
}
