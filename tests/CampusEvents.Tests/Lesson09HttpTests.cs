using System.Collections.Concurrent;
using System.Net;
using CampusEvents.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CampusEvents.Tests;

public partial class OrganizerEventHttpTests
{
    [Fact]
    public async Task AccountRateLimit_ProtectsLoginAndRegistration()
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        using var originalHost = CreateHost(database, FixedClock());

        using var host = originalHost.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IStartupFilter, Lesson09TestPartition>();
            });
        });

        using var browser = Browser(host);

        var loginToken = await FormTokenAsync(browser, "/Account/Login");

        var loginFields = new Dictionary<string, string>
        {
            ["Email"] = "unknown@example.test",
            ["Password"] = "FictionalPassword123!",
            ["__RequestVerificationToken"] = loginToken
        };

        for (int i = 0; i < 5; i++)
        {
            using var response = await SendFormAsync(
                browser, "/Account/Login", loginFields);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejectedLogin = await SendFormAsync(
            browser, "/Account/Login", loginFields);

        Assert.Equal((HttpStatusCode)429, rejectedLogin.StatusCode);

        Assert.Contains(
            "Too many attempts",
            await rejectedLogin.Content.ReadAsStringAsync());

        Assert.True(rejectedLogin.Headers.Contains("Retry-After"));

        var registerToken = await FormTokenAsync(browser, "/Account/Register");

        var invalidFields = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = registerToken
        };

        for (int i = 0; i < 5; i++)
        {
            using var response = await SendFormAsync(
                browser, "/Account/Register", invalidFields);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var registerFields = new Dictionary<string, string>
        {
            ["DisplayName"] = "Rate Limit Test",
            ["Email"] = "ratelimit@example.test",
            ["Password"] = "FictionalPassword123!",
            ["ConfirmPassword"] = "FictionalPassword123!",
            ["__RequestVerificationToken"] = registerToken
        };

        using var rejectedRegistration = await SendFormAsync(
            browser, "/Account/Register", registerFields);

        Assert.Equal((HttpStatusCode)429, rejectedRegistration.StatusCode);

        await using (var verify = database.CreateContext())
        {
            Assert.False(await verify.Users.AnyAsync(
                user => user.Email == "ratelimit@example.test"));
        }

        using var secondBrowser = Browser(host);

        secondBrowser.DefaultRequestHeaders.Add(
            "X-Lesson09-Test-Partition", "second");

        loginFields["__RequestVerificationToken"] =
            await FormTokenAsync(secondBrowser, "/Account/Login");

        using var allowed = await SendFormAsync(
            secondBrowser, "/Account/Login", loginFields);

        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task UnexpectedError_ReturnsGenericResponseWith500()
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        using var originalHost = CreateHost(database, FixedClock());

        using var host = originalHost.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddControllersWithViews()
                    .AddApplicationPart(typeof(Lesson09FaultController).Assembly);
            });
        });

        using var browser = Browser(host);

        using var response = await browser.GetAsync("/Home/Error");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Something went wrong", html);
        Assert.Contains("Return to Events", html);

        using var fault = await browser.GetAsync("/__lesson09/fault");
        var faultHtml = await fault.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, fault.StatusCode);
        Assert.Contains("Something went wrong", faultHtml);
        Assert.DoesNotContain("Lesson09PrivateFaultMarker", faultHtml);
    }

    [Fact]
    public async Task HttpLogging_RecordsMetadataWithoutSensitiveValues()
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();
        using var originalHost = CreateHost(database, FixedClock());
        using var logs = new Lesson09LogProvider();

        using var host = originalHost.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging =>
            {
                logging.AddProvider(logs);

                logging.AddFilter(
                    "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware",
                    LogLevel.Information);
            });

            builder.ConfigureTestServices(services =>
            {
                services.AddControllersWithViews()
                    .AddApplicationPart(typeof(Lesson09FaultController).Assembly);
            });
        });

        using var browser = Browser(host);

        using var catalog = await browser.GetAsync(
            "/Events?search=PrivateQueryMarker09");

        Assert.Equal(HttpStatusCode.OK, catalog.StatusCode);

        var token = await FormTokenAsync(browser, "/Account/Login");

        var fields = new Dictionary<string, string>
        {
            ["Email"] = "fictional@example.test",
            ["Password"] = "PrivatePasswordMarker09!",
            ["__RequestVerificationToken"] = token
        };

        for (int i = 0; i < 5; i++)
        {
            using var response = await SendFormAsync(
                browser, "/Account/Login", fields);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var limited = await SendFormAsync(
            browser, "/Account/Login", fields);

        Assert.Equal((HttpStatusCode)429, limited.StatusCode);

        using var fault = await browser.GetAsync("/__lesson09/fault");

        Assert.Equal(HttpStatusCode.InternalServerError, fault.StatusCode);

        var output = string.Join("\n", logs.Messages);

        Assert.Contains("GET", output);
        Assert.Contains("POST", output);
        Assert.Contains("/Events", output);
        Assert.Contains("/Account/Login", output);
        Assert.Contains("200", output);
        Assert.Contains("429", output);
        Assert.Contains("500", output);
        Assert.Contains("Duration", output);

        Assert.DoesNotContain("PrivateQueryMarker09", output);
        Assert.DoesNotContain("PrivatePasswordMarker09!", output);
        Assert.DoesNotContain("fictional@example.test", output);
        Assert.DoesNotContain(token, output);
        Assert.DoesNotContain("Lesson09PrivateFaultMarker", output);
    }
}

public sealed class Lesson09TestPartition : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(
        Action<IApplicationBuilder> next)
    {
        return app =>
        {
            app.Use(nextMiddleware => async context =>
            {
                context.Connection.RemoteIpAddress =
                    context.Request.Headers["X-Lesson09-Test-Partition"]
                        .ToString() == "second"
                        ? IPAddress.Parse("192.0.2.2")
                        : IPAddress.Parse("192.0.2.1");

                await nextMiddleware(context);
            });

            next(app);
        };
    }
}

public class Lesson09FaultController : Controller
{
    [HttpGet("/__lesson09/fault")]
    public IActionResult Fault()
    {
        throw new InvalidOperationException(
            "Lesson09PrivateFaultMarker");
    }
}

public sealed class Lesson09LogProvider : ILoggerProvider
{
    public ConcurrentQueue<string> Messages { get; } = new();

    public ILogger CreateLogger(string categoryName)
    {
        return new CapturingLogger(categoryName, Messages);
    }

    public void Dispose()
    {
    }

    private sealed class CapturingLogger : ILogger
    {
        private readonly string _category;
        private readonly ConcurrentQueue<string> _messages;

        public CapturingLogger(
            string category,
            ConcurrentQueue<string> messages)
        {
            _category = category;
            _messages = messages;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel)
        {
            return _category ==
                "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware"
                && logLevel >= LogLevel.Information;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                _messages.Enqueue(formatter(state, exception));
            }
        }
    }
}