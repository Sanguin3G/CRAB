using Crab.MockCrm.Contracts;

namespace Crab.MockCrm.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerListItemResponse>> SearchAsync(
        string? query,
        int? maturingWithinDays,
        int limit,
        CancellationToken cancellationToken = default);

    Task<CustomerDetailsResponse?> GetByIdAsync(
        string customerId,
        CancellationToken cancellationToken = default);
}
