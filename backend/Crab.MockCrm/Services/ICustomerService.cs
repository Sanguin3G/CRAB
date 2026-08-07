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

    Task<IReadOnlyList<InteractionResponse>?> GetInteractionsAsync(
        string customerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpportunityResponse>?> GetOpportunitiesAsync(
        string customerId,
        CancellationToken cancellationToken = default);
}
