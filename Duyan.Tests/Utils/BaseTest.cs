using Microsoft.Playwright;

namespace Duyan.Tests.Utils;

public abstract class BaseTest
{
    protected IPlaywright Playwright = null!;
    protected IBrowser Browser = null!;
    protected IBrowserContext Context = null!;
    protected IPage Page = null!;

    [SetUp]
    public async Task SetUp()
    {
        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();

        Browser = await Playwright.Chromium.LaunchAsync(new()
        {
            Headless = true,
            ExecutablePath = ResolveBrowserExecutable()
        });

        Context = await Browser.NewContextAsync(new()
        {
            IgnoreHTTPSErrors = true
        });

        Page = await Context.NewPageAsync();
    }

    protected async Task LoginAsAdminAsync()
    {
        var login = new Pages.LoginPage(Page);
        await login.SignInAsync(
            TestSettings.AdminUsername,
            TestSettings.AdminPassword);
        await AssertLoginRedirectAsync("/PlatformAdmin/Dashboard", "platform admin");
    }

    protected async Task LoginAsManagerAsync()
    {
        var login = new Pages.LoginPage(Page);
        await login.SignInAsync(
            TestSettings.ManagerUsername,
            TestSettings.ManagerPassword);
        await AssertLoginRedirectAsync("/HotelManager/Dashboard", "hotel manager");
    }

    private async Task AssertLoginRedirectAsync(string expectedPath, string accountType)
    {
        if (Page.Url.Contains(expectedPath, StringComparison.OrdinalIgnoreCase))
            return;

        var messages = await Page.Locator("#loginForm .text-danger").AllInnerTextsAsync();
        var message = string.Join(" | ", messages.Select(x => x.Trim()).Where(x => x.Length > 0));
        throw new InvalidOperationException(
            $"The {accountType} login did not redirect to {expectedPath}. " +
            (message.Length == 0 ? "The page showed no validation message." : $"Login message: {message}"));
    }

    protected static string RunId =>
        DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");

    // Keep public booking reservations outside dates already occupied by the seed data.
    protected static DateTime CheckIn => DateTime.Today.AddDays(90);
    protected static DateTime CheckOut => DateTime.Today.AddDays(92);

    protected async Task LoginAsManagerAndOpenDashboardAsync()
    {
        await LoginAsManagerAsync();
        Assert.That(
            Page.Url,
            Does.Contain("/HotelManager/Dashboard"),
            "Manager login did not reach the dashboard. Check the manager credentials and account status.");
    }

    private static string? ResolveBrowserExecutable()
    {
        var configured = Environment.GetEnvironmentVariable("DUYAN_TEST_BROWSER_PATH");
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        var candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Google", "Chrome", "Application", "chrome.exe")
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    [TearDown]
    public async Task TearDown()
    {
        if (Context != null)
            await Context.CloseAsync();

        if (Browser != null)
            await Browser.CloseAsync();

        Playwright?.Dispose();
    }
}
