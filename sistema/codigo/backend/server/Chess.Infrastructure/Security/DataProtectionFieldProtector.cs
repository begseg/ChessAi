using Chess.Application.Abstractions;
using Microsoft.AspNetCore.DataProtection;

namespace Chess.Infrastructure.Security;

internal sealed class DataProtectionFieldProtector(IDataProtectionProvider provider) : IFieldProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("ChessModern.AcademyPaymentProfile.v1");
    public string Protect(string value) => string.IsNullOrEmpty(value) ? string.Empty : _protector.Protect(value);
    public string Unprotect(string value) => string.IsNullOrEmpty(value) ? string.Empty : _protector.Unprotect(value);
}
