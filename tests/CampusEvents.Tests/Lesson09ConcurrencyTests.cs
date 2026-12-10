using System.Data.Common;
using System.Net;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusEvents.Tests;

public partial class OrganizerEventHttpTests
{
    [Theory]
    [InlineData("Publish", true)]
    [InlineData("Publish", false)]
    [InlineData("OrganizerCancel", true)]
    [InlineData("OrganizerCancel", false)]
    [InlineData("AdminCancel", true)]
    [InlineData("AdminCancel", false)]
    [InlineData("RegistrationCancel", true)]
    [InlineData("RegistrationCancel", false)]
    [InlineData("Register", true)]
    [InlineData("Register", false)]
    public async Task ConcurrentEventWrites_RespectLockedState(
        string operation, bool firstOperationFirst)
    {
        await using var database = await IsolatedSqlServerDatabase.CreateAsync();

        var clock = FixedClock();
        var gate = new Lesson09EventLockGate();

        using var originalHost = CreateHost(database, clock);

        using var host = originalHost.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddDbContext<ApplicationDbContext>(
                    options => options.AddInterceptors(gate));
            });
        });

        var (ownerId, _) = await AccountsAsync(host);

        await GrantAdministratorAsync(host, OtherEmail);

        var categoryId = await CategoryAsync(database);

        var id = await EventAsync(
            database,
            categoryId,
            ownerId,
            "Concurrency Test",
            operation == "Publish"
                ? EventStatus.Draft
                : EventStatus.Published);

        int registrationId = 0;

        if (operation == "RegistrationCancel")
        {
            await using var setup = database.CreateContext();

            var participant = await setup.Users.SingleAsync(
                user => user.Email == ParticipantEmail);

            var registration = new Registration
            {
                EventId = id,
                UserId = participant.Id,
                CreatedAt = clock.GetUtcNow().UtcDateTime
            };

            setup.Registrations.Add(registration);
            await setup.SaveChangesAsync();

            registrationId = registration.Id;
        }

        using var organizer = Browser(host);
        using var administrator = Browser(host);
        using var participantBrowser = Browser(host);

        organizer.Timeout = TimeSpan.FromSeconds(25);
        administrator.Timeout = TimeSpan.FromSeconds(25);
        participantBrowser.Timeout = TimeSpan.FromSeconds(25);

        await SignInAsync(organizer, OwnerEmail);
        await SignInAsync(administrator, OtherEmail);
        await SignInAsync(participantBrowser, ParticipantEmail);

        var organizerToken = await FormTokenAsync(
            organizer, "/Events/Manage");

        var editFields = ValidFields(categoryId, organizerToken);

        editFields["StartDateTime"] = "2026-04-10T10:00";
        editFields["EndDateTime"] = "2026-04-10T12:00";

        Task<HttpResponseMessage> Edit()
        {
            return SendFormAsync(
                organizer, $"/Events/Edit/{id}", editFields);
        }

        var adminToken = await FormTokenAsync(
            administrator, "/Admin/Events");

        string participantToken = "";

        if (operation == "RegistrationCancel")
        {
            participantToken = await FormTokenAsync(
                participantBrowser, "/Registrations/Mine");
        }
        else if (operation == "Register")
        {
            participantToken = await FormTokenAsync(
                participantBrowser, $"/Events/Details/{id}");
        }

        Dictionary<string, string> Fields(string token)
        {
            return new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            };
        }

        Task<HttpResponseMessage> OrganizerCancel()
        {
            return SendFormAsync(
                organizer, $"/Events/Cancel/{id}",
                Fields(organizerToken));
        }

        Task<HttpResponseMessage> OtherOperation()
        {
            return operation switch
            {
                "Publish" => SendFormAsync(
                    organizer, $"/Events/Publish/{id}",
                    Fields(organizerToken)),

                "OrganizerCancel" => OrganizerCancel(),

                "AdminCancel" => SendFormAsync(
                    administrator,
                    $"/Admin/CancelEvent/{id}?page=1&pageSize=25",
                    Fields(adminToken)),

                "RegistrationCancel" => SendFormAsync(
                    participantBrowser,
                    $"/Registrations/Cancel/{registrationId}",
                    Fields(participantToken)),

                "Register" => SendFormAsync(
                    participantBrowser,
                    $"/Registrations/Register/{id}",
                    Fields(participantToken)),

                _ => throw new InvalidOperationException()
            };
        }

        Func<Task<HttpResponseMessage>> first =
            operation == "Register" ? OtherOperation : Edit;

        Func<Task<HttpResponseMessage>> second =
            operation == "Register" ? OrganizerCancel : OtherOperation;

        if (!firstOperationFirst)
        {
            (first, second) = (second, first);
        }

        var firstTask = first();
        Task<HttpResponseMessage>? secondTask = null;

        try
        {
            var holder = await gate.FirstLock.Task.WaitAsync(
                TimeSpan.FromSeconds(10));

            secondTask = second();

            var waiter = await gate.SecondAttempt.Task.WaitAsync(
                TimeSpan.FromSeconds(10));

            await ObserveBlockedRequestAsync(
                database.ConnectionString, holder, waiter);
        }
        finally
        {
            gate.Release.TrySetResult(true);

            if (secondTask is not null)
            {
                await Task.WhenAll(firstTask, secondTask);
            }
            else
            {
                await firstTask;
            }
        }

        using var firstResponse = await firstTask;
        using var secondResponse = await secondTask!;

        Assert.Equal(HttpStatusCode.Redirect, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, secondResponse.StatusCode);

        if (operation == "AdminCancel")
        {
            var adminResponse = firstOperationFirst
                ? secondResponse
                : firstResponse;

            Assert.Contains(
                "pageSize=25",
                adminResponse.Headers.Location!.ToString());
        }

        await using var verify = database.CreateContext();

        var persisted = await verify.Events.AsNoTracking()
            .SingleAsync(item => item.Id == id);

        var count = await verify.Registrations.CountAsync(
            item => item.EventId == id);

        Assert.Equal(ownerId, persisted.OrganizerId);
        Assert.True(count <= persisted.Capacity);

        switch (operation)
        {
            case "Publish":
                Assert.Equal(
                    firstOperationFirst
                        ? EventStatus.Draft
                        : EventStatus.Published,
                    persisted.Status);

                Assert.Equal(
                    new DateTime(2026, 4, 10, 10, 0, 0),
                    persisted.StartDateTime);
                break;

            case "OrganizerCancel":
            case "AdminCancel":
                Assert.Equal(
                    firstOperationFirst
                        ? EventStatus.Published
                        : EventStatus.Cancelled,
                    persisted.Status);

                Assert.Equal(
                    firstOperationFirst
                        ? new DateTime(2026, 4, 10, 10, 0, 0)
                        : new DateTime(2026, 5, 1, 10, 0, 0),
                    persisted.StartDateTime);
                break;

            case "RegistrationCancel":
                Assert.Equal(firstOperationFirst ? 1 : 0, count);

                Assert.Equal(
                    new DateTime(2026, 4, 10, 10, 0, 0),
                    persisted.StartDateTime);
                break;

            case "Register":
                Assert.Equal(EventStatus.Cancelled, persisted.Status);
                Assert.Equal(firstOperationFirst ? 1 : 0, count);
                break;
        }
    }

    private static async Task ObserveBlockedRequestAsync(
        string connectionString, int holder, int waiter)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));

        while (!timeout.IsCancellationRequested)
        {
            await using var command = connection.CreateCommand();

            command.CommandText = @"
                SELECT COUNT(*)
                FROM sys.dm_exec_requests
                WHERE session_id = @waiter
                  AND blocking_session_id = @holder";

            command.Parameters.AddWithValue("@waiter", waiter);
            command.Parameters.AddWithValue("@holder", holder);

            var result = await command.ExecuteScalarAsync(timeout.Token);

            if (Convert.ToInt32(result) > 0)
            {
                return;
            }

            try
            {
                await Task.Delay(50, timeout.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

       Assert.Fail("Expected SQL Server to report the blocked Event write.");
    }
}

public sealed class Lesson09EventLockGate : DbCommandInterceptor
{
    private int _attempts;
    private int _holderSession;

    public TaskCompletionSource<int> FirstLock { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource<int> SecondAttempt { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource<bool> Release { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static bool IsEventLock(DbCommand command)
    {
        return command.CommandText.Contains(
            "UPDLOCK", StringComparison.OrdinalIgnoreCase)
            && command.CommandText.Contains(
            "HOLDLOCK", StringComparison.OrdinalIgnoreCase);
    }

    public override ValueTask<InterceptionResult<DbDataReader>>
        ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        if (IsEventLock(command)
            && command.Connection is SqlConnection connection)
        {
            var attempt = Interlocked.Increment(ref _attempts);

            if (attempt == 1)
            {
                _holderSession = connection.ServerProcessId;
            }
            else if (attempt == 2)
            {
                SecondAttempt.TrySetResult(connection.ServerProcessId);
            }
        }

        return base.ReaderExecutingAsync(
            command, eventData, result, cancellationToken);
    }

    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        if (IsEventLock(command)
            && command.Connection is SqlConnection connection
            && connection.ServerProcessId == _holderSession
            && FirstLock.TrySetResult(_holderSession))
        {
            await Release.Task.WaitAsync(
                TimeSpan.FromSeconds(20), cancellationToken);
        }

        return result;
    }
}