namespace Core.Hash;

public interface ISessionToken
{
    string Generate();
    string Hash(string token);
}