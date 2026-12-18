namespace OPAOWebService.Server.Infrastructure.Security.Interfaces
{
    public interface IArgon2Service
    {
        byte[] CreateHash(string password, byte[] salt);
        bool VerifyHash(string password, byte[] salt, byte[] storedHash);
        byte[] GenerateSalt();
    }
}
