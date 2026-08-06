namespace Crab.MockCrm.Services;

public interface IMockCrmHealthService
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);
}
