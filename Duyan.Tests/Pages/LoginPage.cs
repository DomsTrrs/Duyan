using Duyan.Tests.Utils;
using Microsoft.Playwright;

namespace Duyan.Tests.Pages;

public sealed class LoginPage
{
    private readonly IPage _page;

    public LoginPage(IPage page) => _page = page;

    private ILocator LoginForm => _page.Locator("#loginForm");

    public async Task OpenAsync()
    {
        await _page.GotoAsync($"{TestSettings.BaseUrl}/Account/Login");

        if (!await LoginForm.IsVisibleAsync())
        {
            await _page.GetByRole(
                AriaRole.Button,
                new() { Name = "Staff or Manager? (Login)" }).ClickAsync();

            await LoginForm.WaitForAsync(
                new() { State = WaitForSelectorState.Visible });
        }

        await _page.Locator("body[data-state='login']")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await _page.Locator(".pane[data-pane='login'].is-active")
            .WaitForAsync(new() { State = WaitForSelectorState.Visible });
    }

    public async Task SignInAsync(string username, string password)
    {
        await OpenAsync();
        var usernameInput = LoginForm.Locator("#Username");
        var passwordInput = LoginForm.Locator("#Password");

        await usernameInput.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await passwordInput.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        // Login.js focuses the active pane after its 900 ms transition. Wait for
        // that focus timer to finish before filling so it cannot race the input.
        await _page.WaitForTimeoutAsync(1000);

        var fieldsReady = false;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await usernameInput.FillAsync(username);
            await passwordInput.FillAsync(password);

            var enteredUsername = await usernameInput.InputValueAsync();
            var enteredPassword = await passwordInput.InputValueAsync();
            if (string.Equals(enteredUsername, username, StringComparison.Ordinal)
                && string.Equals(enteredPassword, password, StringComparison.Ordinal))
            {
                fieldsReady = true;
                break;
            }

            await _page.WaitForTimeoutAsync(150);
        }

        if (!fieldsReady)
        {
            var submittedUsername = await usernameInput.InputValueAsync();
            var submittedPassword = await passwordInput.InputValueAsync();
            throw new InvalidOperationException(
                $"Login inputs changed before submit (username length {submittedUsername.Length}, " +
                $"password length {submittedPassword.Length}, expected password length {password.Length}).");
        }

        await LoginForm.GetByRole(
            AriaRole.Button,
            new() { Name = "Sign in" }).ClickAsync();

        // login.js sends the form with fetch() and starts a browser navigation
        // only after the response arrives. DOMContentLoaded is already complete
        // before the click, so wait for either that navigation or an error.
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return;

        try
        {
            await _page.WaitForFunctionAsync(
                "() => !location.pathname.toLowerCase().includes('/account/login') || " +
                "!!document.querySelector('#loginForm .validation-summary-errors li')",
                null,
                new() { Timeout = 30_000 });
        }
        catch (TimeoutException ex)
        {
            var body = await _page.Locator("body").InnerTextAsync();
            var details = body[..Math.Min(body.Length, 600)].ReplaceLineEndings(" ");
            throw new InvalidOperationException(
                $"Login stayed at {_page.Url} without a validation message. Page text: {details}", ex);
        }
    }

    public async Task<bool> IsOpenAsync() =>
        await _page.Locator("#loginForm").IsVisibleAsync();
}
