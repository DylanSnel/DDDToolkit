using System.Security.Cryptography;
using System.Text;
using DTS.DDD.AspNetCore.Bff.EntityFramework.Tests.Infrastructure;
using FluentAssertions;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework.Tests;

/// <summary>The store on Postgres, without row level security: Ada and Rhea sign in at Harbor Works.</summary>
public sealed class SessionStoreTests(SessionPostgres postgres)
{
    private static readonly DateTimeOffset SignedIn = new(2026, 12, 18, 9, 0, 0, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>The key of a cookie value: the SHA-256 hash as lowercase hex, as the BFF computes it.</summary>
    public static string KeyOf(string cookie) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(cookie)));

    public static BffSession Session(string cookie, string userId, DateTimeOffset? expiresAt = null, string suffix = "1")
        => new(
            KeyOf(cookie),
            userId,
            new BffTokens($"access-of-{userId}-{suffix}", $"refresh-of-{userId}-{suffix}", expiresAt ?? SignedIn.AddHours(1)),
            SignedIn,
            SignedIn);

    [Fact]
    public async Task A_created_session_is_found_with_its_tokens_and_deleted_by_its_key()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var ada = Session("ada-laptop", "ada");

        await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));

        var found = await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation));
        found.Should().Be(ada);

        await host.InScopeAsync(store => store.DeleteAsync(ada.Key, Cancellation));
        (await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation))).Should().BeNull();

        await host.InScopeAsync(store => store.DeleteAsync(ada.Key, Cancellation));   // a second delete does nothing
    }

    [Fact]
    public async Task Delete_for_user_deletes_every_session_of_that_user_and_no_other()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var adaLaptop = Session("ada-laptop", "ada");
        var adaPhone = Session("ada-phone", "ada");
        var rhea = Session("rhea-laptop", "rhea");
        foreach (var session in (BffSession[])[adaLaptop, adaPhone, rhea])
        {
            await host.InScopeAsync(store => store.CreateAsync(session, Cancellation));
        }

        await host.InScopeAsync(store => store.DeleteForUserAsync("ada", Cancellation));

        (await host.InScopeAsync(store => store.FindAsync(adaLaptop.Key, Cancellation))).Should().BeNull();
        (await host.InScopeAsync(store => store.FindAsync(adaPhone.Key, Cancellation))).Should().BeNull();
        (await host.InScopeAsync(store => store.FindAsync(rhea.Key, Cancellation))).Should().Be(rhea);
    }

    [Fact]
    public async Task The_table_holds_no_token_in_plain_text()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var ada = Session("ada-laptop", "ada");
        await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));

        var row = (string)(await host.ScalarAsync("SELECT row_to_json(s)::text FROM \"Bff\".\"Sessions\" s", Cancellation))!;

        row.Should().Contain(ada.Key).And.Contain("\"UserId\":\"ada\"");
        row.Should().NotContain(ada.Tokens.AccessToken).And.NotContain(ada.Tokens.RefreshToken).And.NotContain("access-of").And.NotContain("refresh-of");
    }

    [Fact]
    public async Task Tokens_copied_to_another_row_do_not_decrypt()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var ada = Session("ada-laptop", "ada");
        var leo = Session("leo-laptop", "leo");
        await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));
        await host.InScopeAsync(store => store.CreateAsync(leo, Cancellation));

        await host.ExecuteAsync(
            $"UPDATE \"Bff\".\"Sessions\" SET \"Tokens\" = (SELECT \"Tokens\" FROM \"Bff\".\"Sessions\" WHERE \"Key\" = '{ada.Key}') WHERE \"Key\" = '{leo.Key}'",
            Cancellation);

        var find = () => host.InScopeAsync(store => store.FindAsync(leo.Key, Cancellation));
        await find.Should().ThrowAsync<CryptographicException>();
    }

    [Fact]
    public async Task A_key_that_is_no_sha256_hash_is_refused()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var create = () => host.InScopeAsync(store => store.CreateAsync(Session("ada-laptop", "ada") with { Key = "ada-laptop" }, Cancellation));

        await create.Should().ThrowAsync<ArgumentException>().WithMessage("*SHA-256*");
    }

    [Fact]
    public async Task Ten_parallel_refreshes_call_the_provider_once_and_all_return_the_new_tokens()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var ada = Session("ada-laptop", "ada", expiresAt: SignedIn.AddSeconds(30));
        await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));

        var calls = 0;
        var fresh = new BffTokens("access-of-ada-2", "refresh-of-ada-2", SignedIn.AddHours(2));
        async Task<BffTokens> Refresh(BffSession session, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref calls);
            session.Tokens.RefreshToken.Should().Be("refresh-of-ada-1");
            await Task.Delay(200, cancellationToken);
            return fresh;
        }

        var refreshBefore = SignedIn.AddSeconds(60);
        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ =>
            Task.Run(() => host.InScopeAsync(store => store.RefreshAsync(ada.Key, refreshBefore, Refresh, Cancellation)), Cancellation)));

        calls.Should().Be(1);
        results.Should().AllSatisfy(result => result!.Tokens.Should().Be(fresh));
        (await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation)))!.Tokens.Should().Be(fresh);
    }

    [Fact]
    public async Task A_refresh_of_a_session_that_is_gone_returns_null_and_calls_nothing()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);

        var result = await host.InScopeAsync(store => store.RefreshAsync(
            KeyOf("tove-laptop"),
            SignedIn,
            (_, _) => throw new InvalidOperationException("The provider is not called for a session that does not exist."),
            Cancellation));

        result.Should().BeNull();
    }

    [Fact]
    public async Task A_refused_refresh_rethrows_and_keeps_the_row()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var ada = Session("ada-laptop", "ada", expiresAt: SignedIn.AddSeconds(30));
        await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));

        var refresh = () => host.InScopeAsync(store => store.RefreshAsync(
            ada.Key,
            SignedIn.AddSeconds(60),
            (_, _) => throw new HttpRequestException("invalid_grant"),
            Cancellation));

        await refresh.Should().ThrowAsync<HttpRequestException>().WithMessage("invalid_grant");
        (await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation))).Should().Be(ada);

        // The lock is released: a refresh after the refusal goes through.
        var fresh = new BffTokens("access-of-ada-2", "refresh-of-ada-2", SignedIn.AddHours(2));
        var result = await host.InScopeAsync(store => store.RefreshAsync(ada.Key, SignedIn.AddSeconds(60), (_, _) => Task.FromResult(fresh), Cancellation));
        result!.Tokens.Should().Be(fresh);
    }

    [Fact]
    public async Task Touch_writes_last_seen_only_when_the_stored_value_is_older_than_the_interval()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation);
        var ada = Session("ada-laptop", "ada");
        await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));

        async Task<DateTimeOffset> LastSeen() => (await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation)))!.LastSeenAt;

        await host.InScopeAsync(store => store.TouchAsync(ada.Key, SignedIn.AddMinutes(4), Cancellation));
        (await LastSeen()).Should().Be(SignedIn, "4 minutes after the last write is within the 5 minutes");

        await host.InScopeAsync(store => store.TouchAsync(ada.Key, SignedIn.AddMinutes(6), Cancellation));
        (await LastSeen()).Should().Be(SignedIn.AddMinutes(6));

        await host.InScopeAsync(store => store.TouchAsync(ada.Key, SignedIn.AddMinutes(10), Cancellation));
        (await LastSeen()).Should().Be(SignedIn.AddMinutes(6), "the interval counts from the last write");
    }

    [Fact]
    public async Task Touch_with_a_zero_interval_writes_every_time()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation, configure: store => store.TouchInterval = TimeSpan.Zero);
        var ada = Session("ada-laptop", "ada");
        await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));

        await host.InScopeAsync(store => store.TouchAsync(ada.Key, SignedIn.AddSeconds(1), Cancellation));

        (await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation)))!.LastSeenAt.Should().Be(SignedIn.AddSeconds(1));
    }
}
