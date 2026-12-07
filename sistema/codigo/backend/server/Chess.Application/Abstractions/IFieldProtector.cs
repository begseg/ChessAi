namespace Chess.Application.Abstractions;

public interface IFieldProtector
{
    string Protect(string value);
    string Unprotect(string value);
}
