namespace Core.Security.Hashing
{
    public readonly record struct PasswordHashResult(byte[] Hash, byte[] Salt);

    public interface IPasswordHasher
    {
        PasswordHashResult Hash(string password);

        bool Verify(string password, byte[] hash, byte[] salt);
    }
}
