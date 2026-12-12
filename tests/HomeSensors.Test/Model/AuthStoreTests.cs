using HomeSensors.Model.Auth;
using HomeSensors.Model.Users;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HomeSensors.Test;

public class AuthStoreTests
{
    private const string Issuer = "https://accounts.example.com";

    [Fact]
    public async Task An_email_that_is_not_on_the_list_cannot_sign_in()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var store = new AppUserAuthStore(context, TestDatabase.TimeProvider);

        var user = await store.SignInAsync(new ExternalLogin(Issuer, "sub-1", "stranger@example.com", "Stranger"), CancellationToken.None);

        Assert.Null(user);
    }

    [Fact]
    public async Task First_sign_in_binds_the_provider_identity_and_records_the_name_and_time()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var store = new AppUserAuthStore(context, TestDatabase.TimeProvider);
        await store.EnsureUsersAsync(["Jeff@Example.com"], CancellationToken.None);

        var user = await store.SignInAsync(new ExternalLogin(Issuer, "sub-1", " jeff@example.COM ", "Jeff"), CancellationToken.None);

        Assert.NotNull(user);
        Assert.Equal("jeff@example.com", user.Email);
        Assert.Equal("Jeff", user.DisplayName);

        var saved = await context.AppUsers.AsNoTracking().SingleAsync();
        Assert.Equal(Issuer, saved.ExternalIssuer);
        Assert.Equal("sub-1", saved.ExternalSubject);
        Assert.Equal(TestDatabase.Now, saved.LastSignInOn);
    }

    [Fact]
    public async Task A_different_subject_from_the_same_issuer_is_rejected()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var store = new AppUserAuthStore(context, TestDatabase.TimeProvider);
        await store.EnsureUsersAsync(["jeff@example.com"], CancellationToken.None);
        await store.SignInAsync(new ExternalLogin(Issuer, "sub-1", "jeff@example.com", null), CancellationToken.None);

        var user = await store.SignInAsync(new ExternalLogin(Issuer, "someone-else", "jeff@example.com", null), CancellationToken.None);

        Assert.Null(user);
    }

    [Fact]
    public async Task A_new_issuer_rebinds_the_user_by_email_so_switching_providers_does_not_lock_anyone_out()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var store = new AppUserAuthStore(context, TestDatabase.TimeProvider);
        await store.EnsureUsersAsync(["jeff@example.com"], CancellationToken.None);
        await store.SignInAsync(new ExternalLogin(Issuer, "sub-1", "jeff@example.com", null), CancellationToken.None);

        var user = await store.SignInAsync(new ExternalLogin("https://id.example.org", "other-sub", "jeff@example.com", null), CancellationToken.None);

        Assert.NotNull(user);

        var saved = await context.AppUsers.AsNoTracking().SingleAsync();
        Assert.Equal("https://id.example.org", saved.ExternalIssuer);
        Assert.Equal("other-sub", saved.ExternalSubject);
    }

    [Fact]
    public async Task Ensuring_users_only_adds_the_missing_ones()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var store = new AppUserAuthStore(context, TestDatabase.TimeProvider);
        await store.EnsureUsersAsync(["a@example.com"], CancellationToken.None);

        await store.EnsureUsersAsync(["A@example.com", "b@example.com", " ", "b@example.com"], CancellationToken.None);

        var emails = await context.AppUsers.Select(u => u.Email).OrderBy(e => e).ToListAsync();
        Assert.Equal(["a@example.com", "b@example.com"], emails);
    }

    [Fact]
    public async Task Find_returns_null_once_a_user_is_removed()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var store = new AppUserAuthStore(context, TestDatabase.TimeProvider);
        await store.EnsureUsersAsync(["a@example.com"], CancellationToken.None);

        Assert.NotNull(await store.FindAsync("A@example.com", CancellationToken.None));

        context.AppUsers.RemoveRange(context.AppUsers);
        await context.SaveChangesAsync();

        Assert.Null(await store.FindAsync("a@example.com", CancellationToken.None));
    }
}
