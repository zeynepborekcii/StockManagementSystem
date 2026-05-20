using System.Security.Claims;
using StockManagement.Application.Common.Security;

namespace StockManagement.API.Security;

public interface IOperationalAccessScopeProvider
{
    Task<OperationalAccessScope> ResolveAsync(ClaimsPrincipal principal, CancellationToken cancellationToken = default);
}
