using Microsoft.Playwright;

namespace Duyan.Tests.Pages
{
    public class LoginPage
    {
        private readonly IPage _page;

        private ILocator LoginForm => _page.Locator("#loginForm");

        private ILocator OpenLoginButton =>
            _page.GetByRole(
                AriaRole.Button,
                new() { Name = "Staff or Manager? (Login)" });

        private ILocator UsernameInput => LoginForm.Locator("#Username");
        private ILocator PasswordInput => LoginForm.Locator("#Password");

        private ILocator SignInButton =>
            LoginForm.Locator("button[type='submit']");

        public LoginPage(IPage page)
        {
            _page = page;
        }

        public async Task OpenLoginAsync()
        {
            if (!await LoginForm.IsVisibleAsync())
            {
                await OpenLoginButton.WaitForAsync(
                    new() { State = WaitForSelectorState.Visible });

                await OpenLoginButton.ClickAsync();

                await LoginForm.WaitForAsync(
                    new() { State = WaitForSelectorState.Visible });
            }
        }

        public async Task EnterUsernameAsync(string username)
        {
            await UsernameInput.FillAsync(username);
        }

        public async Task EnterPasswordAsync(string password)
        {
            await PasswordInput.FillAsync(password);
        }

        public async Task ClickSignInAsync()
        {
            await SignInButton.ClickAsync();
        }

        public async Task LoginAsync(string username, string password)
        {
            await OpenLoginAsync();
            await EnterUsernameAsync(username);
            await EnterPasswordAsync(password);
            await ClickSignInAsync();
        }
    }
}