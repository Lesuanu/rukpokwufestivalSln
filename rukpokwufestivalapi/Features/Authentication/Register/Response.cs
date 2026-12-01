namespace Application.Features.Authentication.Register
{
    public class RegisterResponse
    {
        public bool Success { get; set; }
        public string? Token { get; set; }
        public string? RefreshToken { get; set; }
        public string? Email { get; set; }
        public string? ErrorMessage { get; set; }
    }
}