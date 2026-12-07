using Chess.Domain.Identity;

namespace Chess.Application.Abstractions;

public interface IPasswordService
{
    string Hash(UserAccount user, string password);

    bool Verify(UserAccount user, string passwordHash, string suppliedPassword);
}
