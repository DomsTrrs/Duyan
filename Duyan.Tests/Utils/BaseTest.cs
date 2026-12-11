
using Microsoft.Playwright;
using NUnit.Framework;

namespace Duyan.Tests.Utils
{
    public class BaseTest
    {
        protected IPlaywright Playwright { get; private set; }
        protected IBrowser Browser { get; private set; }
        protected IBrowserContext Context { get; private set; }
        protected IPage Page { get; private set; }

        [SetUp]
        [Order(1)]
        public async Task SetUp()
        {
            // Initialize Playwright
            Playwright = await Microsoft.Playwright.Playwright.CreateAsync();

            // Launch Chromium
            Browser = await Playwright.Chromium.LaunchAsync(
                new BrowserTypeLaunchOptions
                {
                    Headless = true
                });

            // Create browser context
            Context = await Browser.NewContextAsync(
                new BrowserNewContextOptions
                {
                    IgnoreHTTPSErrors = true
                });

            // Open a new browser page
            Page = await Context.NewPageAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            // Close browser context
            if (Context != null)
                await Context.CloseAsync();

            // Close browser
            if (Browser != null)
                await Browser.CloseAsync();

            // Dispose Playwright
            Playwright?.Dispose();
        }
    }
}
