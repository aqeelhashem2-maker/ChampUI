using Microsoft.Playwright;
using Xunit;
using static Microsoft.Playwright.Assertions;

namespace ChampUI.BrowserTests;

[Collection("PlaywrightCollection")]
public sealed class UiTimePickerBrowserTests
{
    private const string FixtureUrl = "http://localhost:5000/time-picker-acceptance";

    [Fact]
    public Task Initial_value_change_clear_and_midnight_are_interactive() => RunAsync("values", async session =>
    {
        var page = session.Page;
        var input = page.GetByLabel("Appointment time");
        await Expect(page.GetByTestId("interactive-ready")).ToHaveTextAsync("ready");
        await Expect(input).ToHaveAttributeAsync("type", "time");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^09:30(?::00)?$"));
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("09:30:00");

        await input.FillAsync("10:15");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:15:00");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^10:15(?::00)?$"));

        await input.FillAsync("");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("null");
        await Expect(input).ToHaveValueAsync("");

        var unbounded = page.GetByLabel("Unbounded time");
        await unbounded.FillAsync("00:00");
        await Expect(page.GetByTestId("unbounded-time")).ToHaveTextAsync("00:00:00");
        await unbounded.FillAsync("");
        await Expect(page.GetByTestId("unbounded-time")).ToHaveTextAsync("null");
    });

    [Fact]
    public Task Boundaries_step_and_component_rejection_are_enforced() => RunAsync("constraints", async session =>
    {
        var page = session.Page;
        var input = page.GetByLabel("Appointment time");
        await Expect(page.GetByTestId("interactive-ready")).ToHaveTextAsync("ready");

        await input.FillAsync("09:00");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("09:00:00");
        await input.FillAsync("10:30");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:30:00");

        await input.FillAsync("10:45");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:30:00");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^10:30(?::00)?$"));

        await input.FillAsync("10:22");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:30:00");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^10:30(?::00)?$"));
    });

    [Fact]
    public Task Rejected_selection_restores_parent_value_after_callback_completes() => RunAsync("rejected-selection", async session =>
    {
        var page = session.Page;
        var input = page.GetByLabel("Appointment time");
        await Expect(page.GetByTestId("interactive-ready")).ToHaveTextAsync("ready");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^09:30(?::00)?$"));
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("09:30:00");

        await page.GetByTestId("reject-next").ClickAsync();
        await input.FillAsync("10:15");

        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^09:30(?::00)?$"));
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("09:30:00");
    });

    [Fact]
    public Task Delayed_callback_completion_does_not_restore_an_obsolete_value() => RunAsync("async-race", async session =>
    {
        var page = session.Page;
        await Expect(page.GetByTestId("interactive-ready")).ToHaveTextAsync("ready");

        // Move away from the initial value, then select 09:30 while a controlled
        // callback is held open. The callback commits its model value before waiting.
        await page.GetByTestId("set-authoritative-time").ClickAsync();
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:00:00");
        await page.GetByTestId("delay-next").ClickAsync();
        var input = page.GetByLabel("Appointment time");
        await input.FillAsync("09:30");
        await Expect(page.GetByTestId("delay-active")).ToHaveTextAsync("true");

        await input.FillAsync("10:15");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:15:00");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^10:15(?::00)?$"));

        await page.GetByTestId("complete-delay").ClickAsync();
        await Expect(page.GetByTestId("delay-active")).ToHaveTextAsync("false");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:15:00");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^10:15(?::00)?$"));
    });

    [Fact]
    public Task Parent_rerenders_accessibility_keyboard_and_read_only_states_work() => RunAsync("accessibility", async session =>
    {
        var page = session.Page;
        await Expect(page.GetByTestId("interactive-ready")).ToHaveTextAsync("ready");
        var input = page.GetByLabel("Appointment time");

        await input.FillAsync("10:15");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:15:00");
        await page.GetByTestId("trigger-rerender").ClickAsync();
        await Expect(page.GetByTestId("rerender-count")).ToHaveTextAsync("1");
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:15:00");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^10:15(?::00)?$"));
        await page.GetByTestId("set-authoritative-time").ClickAsync();
        await Expect(page.GetByTestId("bound-time")).ToHaveTextAsync("10:00:00");
        await Expect(input).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^10:00(?::00)?$"));

        var before = page.Locator("#focus-before-time");
        await before.FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        Assert.True(await input.EvaluateAsync<bool>("element => element === document.activeElement"), "Tab should move focus from the preceding control to UiTimePicker.");
        Assert.NotEqual("none", await input.EvaluateAsync<string>("element => getComputedStyle(element).outlineStyle"));
        await input.FillAsync("10:15");
        Assert.True(await input.EvaluateAsync<bool>("element => element === document.activeElement"), "The time input should retain focus during its Blazor update.");

        await page.GetByTestId("toggle-error").ClickAsync();
        await Expect(input).ToHaveAttributeAsync("aria-invalid", "true");
        var describedBy = await input.GetAttributeAsync("aria-describedby");
        Assert.False(string.IsNullOrWhiteSpace(describedBy));
        await Expect(page.Locator($"#{describedBy}")).ToHaveTextAsync("Choose a valid appointment time.");

        var readOnly = page.GetByLabel("Read-only time");
        Assert.True(await readOnly.IsEnabledAsync());
        Assert.False(await readOnly.IsEditableAsync());
        var disabled = page.GetByLabel("Disabled time");
        Assert.True(await disabled.IsDisabledAsync());
    });

    [Fact]
    public Task Arabic_rtl_themes_mobile_layout_and_browser_console_are_clean() => RunAsync("localization-mobile", async session =>
    {
        var page = session.Page;
        await Expect(page.GetByTestId("interactive-ready")).ToHaveTextAsync("ready");
        var shell = page.Locator(".ui-shell");
        await Expect(shell).ToHaveAttributeAsync("dir", "ltr");
        await Expect(shell).ToHaveAttributeAsync("lang", "en");

        var initialTheme = await shell.GetAttributeAsync("data-theme");
        Assert.Contains(initialTheme, new[] { "light", "dark" });
        await page.GetByRole(AriaRole.Button, new() { Name = "Switch theme" }).ClickAsync();
        await Expect(shell).ToHaveAttributeAsync("data-theme", initialTheme == "light" ? "dark" : "light");

        await page.GetByRole(AriaRole.Button, new() { Name = "العربية" }).ClickAsync();
        await Expect(shell).ToHaveAttributeAsync("dir", "rtl");
        await Expect(shell).ToHaveAttributeAsync("lang", "ar");
        await Expect(page.GetByText("معرض مكوّنات ChampUI باللغة العربية")).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "تبديل المظهر" }).ClickAsync();
        await Expect(shell).ToHaveAttributeAsync("data-theme", initialTheme!);

        await page.GetByRole(AriaRole.Button, new() { Name = "English" }).ClickAsync();
        await Expect(shell).ToHaveAttributeAsync("dir", "ltr");
        await Expect(shell).ToHaveAttributeAsync("lang", "en");

        await page.SetViewportSizeAsync(390, 844);
        var hasHorizontalOverflow = await page.EvaluateAsync<bool>("document.documentElement.scrollWidth > window.innerWidth");
        Assert.False(hasHorizontalOverflow, "The acceptance page should not overflow horizontally at 390px.");
    });

    private static async Task RunAsync(string scenario, Func<BrowserSession, Task> test)
    {
        await using var session = await BrowserSession.OpenAsync();
        try
        {
            await session.Page.RouteAsync("**/favicon.ico", route => route.FulfillAsync(new() { Status = 204, Body = "" }));
            await session.Page.GotoAsync(FixtureUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await Expect(session.Page.GetByTestId("interactive-ready")).ToHaveTextAsync("ready", new() { Timeout = 15000 });
            await test(session);
            Assert.Empty(session.Errors);
        }
        catch
        {
            var screenshot = Path.Combine(Path.GetTempPath(), $"champui-uitimepicker-{scenario}.png");
            await session.Page.ScreenshotAsync(new() { Path = screenshot, FullPage = true });
            Console.Error.WriteLine($"UiTimePicker browser failure evidence: {screenshot}");
            foreach (var error in session.Errors) Console.Error.WriteLine($"Browser error: {error}");
            throw;
        }
    }

    private sealed class BrowserSession : IAsyncDisposable
    {
        private readonly IPlaywright _playwright;
        private readonly IBrowser _browser;
        public IPage Page { get; }
        public List<string> Errors { get; } = [];

        private BrowserSession(IPlaywright playwright, IBrowser browser, IPage page)
        {
            _playwright = playwright;
            _browser = browser;
            Page = page;
            Page.PageError += (_, error) => Errors.Add($"pageerror: {error}");
            Page.Console += (_, message) =>
            {
                if (message.Type == "error") Errors.Add($"console: {message.Text}");
            };
        }

        public static async Task<BrowserSession> OpenAsync()
        {
            var playwright = await Playwright.CreateAsync();
            var executable = Environment.GetEnvironmentVariable("CHAMPUI_CHROMIUM_EXECUTABLE");
            try
            {
                var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                {
                    Headless = true,
                    ExecutablePath = string.IsNullOrWhiteSpace(executable) ? null : executable,
                    Timeout = 30000
                });
                var page = await browser.NewPageAsync();
                return new BrowserSession(playwright, browser, page);
            }
            catch
            {
                playwright.Dispose();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await Page.CloseAsync();
            await _browser.CloseAsync();
            await _browser.DisposeAsync();
            _playwright.Dispose();
        }
    }
}
