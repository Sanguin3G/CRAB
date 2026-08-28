using System.Runtime.CompilerServices;

namespace Crab.Api.Tests;

internal static class TestConfiguration
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        Environment.SetEnvironmentVariable(
            "DemoAuth__SigningKey",
            "testing-only-crab-demo-signing-key-please-do-not-use");
    }
}
