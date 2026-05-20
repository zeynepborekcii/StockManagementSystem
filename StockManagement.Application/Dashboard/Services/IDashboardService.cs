using StockManagement.Application.Common.Security;
using StockManagement.Application.Dashboard.Dtos;

namespace StockManagement.Application.Dashboard.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);
}
