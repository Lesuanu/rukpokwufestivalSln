using Domain.Entities;
using System.Security.Claims;

namespace rukpokwufestivalapi.Domain.Authentication
{
    public interface IJwtTokenGenerator
    {
        string GenerateToken(ApplicationUser user, IList<string> roles);
        //string GenerateToken(Guid userId, string email, string role);
        ClaimsPrincipal ValidateToken(string token);
    }
}
