namespace rukpokwufestivalapi.Infrastructure.Authentication
{
    public class JwtSettings
    {
        private string _secret = string.Empty;

        public string Secret
        {
            get => _secret;
            set => _secret = value;
        }

        public string Issuer { get; set; } = "FestivalApp";
        public string Audience { get; set; } = "FestivalAppUsers";
        public int ExpiryMinutes { get; set; } = 60;

        // ✅ Get secret with fallback
        public string GetSecret()
        {
            if (string.IsNullOrEmpty(_secret) || _secret.Length < 32)
            {
                return "YourSuperSecretKeyThatIsAtLeast32CharactersLong";
            }
            return _secret;
        }
    }

}
