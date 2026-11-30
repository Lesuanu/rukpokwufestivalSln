namespace rukpokwufestivalapi.Features.Authentication.Login
{
    using Amazon.DynamoDBv2.Model;
    // Features/Authentication/Login/Handler.cs
    using global::Application.Features.Authentication;

    namespace Application.Features.Authentication.Login
    {
        public interface ILoginHandler
        {
            Task<LoginResponse> HandleAsync(LoginRequest request);
        }

        public class LoginHandler : ILoginHandler
        {
            private readonly IAuthService _authService;

            public LoginHandler(IAuthService authService)
            {
                _authService = authService;
            }

            public async Task<LoginResponse> HandleAsync(LoginRequest request)
            {
                try
                {
                    var authRequest = new AuthServiceLoginRequest
                    {
                        Email = request.Email,
                        Password = request.Password
                    };

                    var result = await _authService.LoginAsync(authRequest);

                    return new LoginResponse
                    {
                        Token = result.Token,
                        RefreshToken = result.RefreshToken,
                        Email = result.Email,
                        FirstName = result.FirstName,
                        LastName = result.LastName,
                        Role = result.Role,
                        ExpiresAt = result.ExpiresAt,
                        Success = true
                    };
                }
                catch (UnauthorizedAccessException ex)
                {
                    return new LoginResponse
                    {
                        Success = false,
                        ErrorMessage = ex.Message
                    };
                }
            }
        }
    }
}
