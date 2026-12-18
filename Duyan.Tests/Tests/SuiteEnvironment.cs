using Duyan.Tests.Utils;

namespace Duyan.Tests.Tests;

[SetUpFixture]
public sealed class SuiteEnvironment
{
    public static SuiteHost Host { get; private set; } = null!;

    [OneTimeSetUp]
    public void Start() => Host = new SuiteHost();

    [OneTimeTearDown]
    public void Stop() => Host?.Dispose();
}
