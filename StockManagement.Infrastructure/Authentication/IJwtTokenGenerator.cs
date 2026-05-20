using StockManagement.Domain.Entities.Identity;

namespace StockManagement.Infrastructure.Authentication;

public interface IJwtTokenGenerator
{
    TokenResult GenerateToken(ApplicationUser user, IEnumerable<string> roles);
}
