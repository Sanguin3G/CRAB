using Crab.MockCrm.Data;
using Microsoft.EntityFrameworkCore;

namespace Crab.MockCrm.Services;

public sealed class MockCrmHealthService(MockCrmDbContext dbContext) : IMockCrmHealthService
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
        dbContext.Database.CanConnectAsync(cancellationToken);
}
