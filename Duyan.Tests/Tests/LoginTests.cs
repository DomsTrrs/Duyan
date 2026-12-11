
using Duyan.Tests.Pages;
using Duyan.Tests.Utils;
using NUnit.Framework;

namespace Duyan.Tests.Tests
{
    public class LoginTests : BaseTest
    {
        private LoginPage loginPage;

        // Prepare the login page before every test
        [SetUp]
        [Order(2)]
        public async Task InitializeLoginPage()
        {
            loginPage = new LoginPage(Page);

            await Page.GotoAsync("https://localhost:7250/Account/Login");

            await loginPage.OpenLoginAsync();
        }

        // TEST CASE 1: Verify login page loads
        [Test]
        public async Task LoginPage_ShouldLoadSuccessfully()
        {
            Assert.That(
                await Page.Locator("#loginForm").IsVisibleAsync(),
                Is.True
            );
        }

        // TEST CASE 2: Login using valid credentials
        [Test]
        public async Task Login_WithValidCredentials_ShouldSucceed()
        {
            await loginPage.LoginAsync(
                "Yloiza",
                "123123"
            );

            Assert.That(
                Page.Url,
                Does.Contain("/HotelManager/Dashboard")
            );
        }

        // TEST CASE 3: Login using incorrect password
        [Test]
        public async Task Login_WithInvalidPassword_ShouldFail()
        {
            await loginPage.LoginAsync(
                "YOUR_TEST_USERNAME",
                "WrongPassword123"
            );

            Assert.That(
                await Page.GetByText(
                    "Invalid username or password."
                ).IsVisibleAsync(),
                Is.True
            );
        }

        // TEST CASE 4: Login with empty username and password
        [Test]
        public async Task Login_WithEmptyCredentials_ShouldShowValidation()
        {
            await loginPage.LoginAsync("", "");

            Assert.That(
                await Page.Locator("[data-valmsg-for='Username']").InnerTextAsync(),
                Does.Contain("Username is required.")
            );

            Assert.That(
                await Page.Locator("[data-valmsg-for='Password']").InnerTextAsync(),
                Does.Contain("Password is required.")
            );
        }

        // TEST CASE 5: Login with empty password
        [Test]
        public async Task Login_WithEmptyPassword_ShouldShowValidation()
        {
            await loginPage.LoginAsync(
                "YOUR_TEST_USERNAME",
                ""
            );

            Assert.That(
                await Page.Locator(
                    "[data-valmsg-for='Password']"
                ).InnerTextAsync(),
                Does.Contain("Password is required.")
            );
        }
    }
}
