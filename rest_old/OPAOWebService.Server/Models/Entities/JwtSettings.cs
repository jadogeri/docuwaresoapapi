namespace OPAOWebService.Server.Models.Entities
{
    public class JwtSettings
    {
        public string SecretKey { get; set; } = "a1b2c3d4e5f6g7h8j9k0l1m2n3o4p5q6r7s8t9u0v1w2x3y4z5A6B7C8D9E0F1G2";
        public string Issuer { get; set; } = "OPAOWebService";
        public string Audience { get; set; } = "OPAOApplication";
        public double ExpiryDays { get; set; } = 7;
    }

}
