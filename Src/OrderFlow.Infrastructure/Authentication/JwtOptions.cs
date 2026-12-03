namespace OrderFlow.Infrastructure.Authentication
{
    public class JwtOptions
    {
        public const string SectionName = "Jwt";
        public const int MinSecretKeyLength = 32; // HMAC-SHA256 needs a key of at least 256 bits.
        public string Issuer { get; set; } = default!;
        public string Audience { get; set; } = default!;
        public string SecretKey { get; set; } = default!;
        public int ExpirationMinutes { get; set; } = 15;
        public int RefreshTokenExpirationDays { get; set; } = 7;
        public IReadOnlyList<string> GetErrors()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(Issuer)) errors.Add("Jwt:Issuer is required.");
            if (string.IsNullOrWhiteSpace(Audience)) errors.Add("Jwt:Audience is required.");
            if (string.IsNullOrWhiteSpace(SecretKey) || SecretKey.Length < MinSecretKeyLength)
                errors.Add($"Jwt:SecretKey must be at least {MinSecretKeyLength} characters.");
            if (ExpirationMinutes is < 1 or > 1440)
                errors.Add("Jwt:ExpirationMinutes must be between 1 and 1440 (one day).");
            if (RefreshTokenExpirationDays is < 1 or > 90)
                errors.Add("Jwt:RefreshTokenExpirationDays must be between 1 and 90.");

            return errors;
        }
    }
}
