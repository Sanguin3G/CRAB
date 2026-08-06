using Crab.Contracts.Customers;

namespace Crab.Api.Integrations.Crm;

public interface ICrmClient
{
    Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
        string? query,
        int? maturingWithinDays,
        int limit,
        CancellationToken cancellationToken = default);

    Task<CustomerDetails?> GetCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default);
}
