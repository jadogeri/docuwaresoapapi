namespace OPAOWebService.Server.Infrastructure.Security.Interfaces
{
    public interface ITokenService
    {
        string GenerateToken(string userId, string email);
    }
}