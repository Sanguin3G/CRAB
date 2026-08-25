using System.Globalization;
using System.Text;
using Crab.MockCrm.Contracts;
using Crab.MockCrm.Data;
using Microsoft.EntityFrameworkCore;

namespace Crab.MockCrm.Services;

public sealed class CustomerService(MockCrmDbContext dbContext, TimeProvider timeProvider) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerListItemResponse>> SearchAsync(
        string? query,
        int? maturingWithinDays,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var normalizedQuery = query?
            .Trim()
            .TrimEnd('.', '?', '!', '。', '？', '！')
            .Trim();
        var customers = dbContext.Customers.AsNoTracking().AsQueryable();

        if (maturingWithinDays.HasValue)
        {
            var latestDate = today.AddDays(maturingWithinDays.Value);
            customers = customers.Where(customer => customer.ProductHoldings.Any(holding =>
                holding.Status == "Active" &&
                holding.MaturityDate.HasValue &&
                holding.MaturityDate.Value >= today &&
                holding.MaturityDate.Value <= latestDate));
        }

        var projectedCustomers = customers
            .Select(customer => new
            {
                customer.Id,
                customer.FullName,
                customer.Segment,
                customer.MaskedEmail,
                customer.MaskedPhone,
                NearestMaturityDate = customer.ProductHoldings
                    .Where(holding =>
                        holding.Status == "Active" &&
                        holding.MaturityDate.HasValue &&
                        holding.MaturityDate.Value >= today)
                    .OrderBy(holding => holding.MaturityDate)
                    .Select(holding => holding.MaturityDate)
                    .FirstOrDefault()
            });

        var rows = await projectedCustomers
            .OrderBy(result => result.NearestMaturityDate ?? DateOnly.MaxValue)
            .ThenBy(result => result.FullName)
            .ThenBy(result => result.Id)
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(normalizedQuery))
        {
            var normalizedSearchQuery = NormalizeForSearch(normalizedQuery);
            rows = rows
                .Where(result =>
                    MatchesSearch(normalizedSearchQuery, result.Id) ||
                    MatchesSearch(normalizedSearchQuery, result.FullName))
                .ToList();
        }

        return rows
            .Take(limit)
            .Select(result => new CustomerListItemResponse(
                result.Id,
                result.FullName,
                result.Segment,
                result.MaskedEmail,
                result.MaskedPhone,
                result.NearestMaturityDate))
            .ToArray();
    }

    private static bool MatchesSearch(string normalizedQuery, string candidate)
    {
        var normalizedCandidate = NormalizeForSearch(candidate);
        return normalizedCandidate.Contains(normalizedQuery, StringComparison.Ordinal) ||
               normalizedQuery.Contains(normalizedCandidate, StringComparison.Ordinal);
    }

    private static string NormalizeForSearch(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character is '\u0111' or '\u0110' ? 'd' : character);
            }
        }

        return builder.ToString().ToUpperInvariant();
    }

    public async Task<CustomerDetailsResponse?> GetByIdAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var customer = await dbContext.Customers
            .AsNoTracking()
            .Include(item => item.ProductHoldings)
            .SingleOrDefaultAsync(item => item.Id == customerId, cancellationToken);

        if (customer is null)
        {
            return null;
        }

        var holdings = customer.ProductHoldings
            .OrderBy(holding => holding.Status == "Active" ? 0 : 1)
            .ThenBy(holding => holding.MaturityDate ?? DateOnly.MaxValue)
            .ThenBy(holding => holding.ProductName)
            .Select(holding => new ProductHoldingResponse(
                holding.Id,
                holding.ProductCode,
                holding.ProductName,
                holding.ProductType,
                holding.StartDate,
                holding.MaturityDate,
                holding.Status))
            .ToArray();

        return new CustomerDetailsResponse(
            customer.Id,
            customer.FullName,
            customer.Segment,
            customer.MaskedEmail,
            customer.MaskedPhone,
            customer.AssignedRmId,
            holdings);
    }

    public async Task<IReadOnlyList<InteractionResponse>?> GetInteractionsAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Customers.AsNoTracking().AnyAsync(
                customer => customer.Id == customerId,
                cancellationToken))
        {
            return null;
        }

        return await dbContext.Interactions
            .AsNoTracking()
            .Where(interaction => interaction.CustomerId == customerId)
            .OrderByDescending(interaction => interaction.OccurredAt)
            .ThenBy(interaction => interaction.Id)
            .Select(interaction => new InteractionResponse(
                interaction.Id,
                new DateTimeOffset(DateTime.SpecifyKind(interaction.OccurredAt, DateTimeKind.Utc)),
                interaction.Channel,
                interaction.Subject,
                interaction.Summary,
                interaction.Outcome))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OpportunityResponse>?> GetOpportunitiesAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Customers.AsNoTracking().AnyAsync(
                customer => customer.Id == customerId,
                cancellationToken))
        {
            return null;
        }

        return await dbContext.Opportunities
            .AsNoTracking()
            .Where(opportunity => opportunity.CustomerId == customerId)
            .OrderBy(opportunity => opportunity.ExpectedCloseDate ?? DateOnly.MaxValue)
            .ThenBy(opportunity => opportunity.Title)
            .ThenBy(opportunity => opportunity.Id)
            .Select(opportunity => new OpportunityResponse(
                opportunity.Id,
                opportunity.Title,
                opportunity.ProductType,
                opportunity.Stage,
                opportunity.EstimatedValue,
                opportunity.CurrencyCode,
                opportunity.ExpectedCloseDate,
                opportunity.NextStep))
            .ToArrayAsync(cancellationToken);
    }
}
