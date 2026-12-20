using HomeSensors.Model.ApiKeys;
using HomeSensors.Model.ApiKeys.Models;
using HomeSensors.Model.ApiKeys.Repositories;
using HomeSensors.Model.Auth;
using HomeSensors.Model.Users.Entities;
using HomeSensors.Model.Users.Models;
using HomeSensors.Model.Users.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HomeSensors.Test;

public class UserAndApiKeyRepositoryTests
{
    [Fact]
    public async Task Saving_a_user_adds_them_with_a_normalized_email()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();

        var result = await new UserRepository(context, new BootstrapUsers([]))
            .SaveAsync(new UserSaveRequest { Email = "  New.Person@Example.com " }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("new.person@example.com", (await context.AppUsers.SingleAsync()).Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("Name <a@example.com>")]
    public async Task Saving_a_user_requires_a_valid_email(string email)
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();

        var result = await new UserRepository(context, new BootstrapUsers([]))
            .SaveAsync(new UserSaveRequest { Email = email }, CancellationToken.None);

        Assert.True(result.IsFailed);
        Assert.Empty(context.AppUsers);
    }

    [Fact]
    public async Task Saving_a_user_with_an_email_that_is_taken_fails()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        context.AppUsers.Add(new AppUser { Email = "a@example.com" });
        await context.SaveChangesAsync();

        var result = await new UserRepository(context, new BootstrapUsers([]))
            .SaveAsync(new UserSaveRequest { Email = "A@example.com" }, CancellationToken.None);

        Assert.True(result.IsFailed);
    }

    [Fact]
    public async Task Changing_a_users_email_drops_the_provider_identity_they_were_bound_to()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var user = context.AppUsers.Add(new AppUser { Email = "a@example.com", ExternalIssuer = "iss", ExternalSubject = "sub", DisplayName = "A" }).Entity;
        await context.SaveChangesAsync();

        var result = await new UserRepository(context, new BootstrapUsers([]))
            .SaveAsync(new UserSaveRequest { Id = user.Id, Email = "b@example.com" }, CancellationToken.None);

        Assert.True(result.IsSuccess);

        var saved = await context.AppUsers.AsNoTracking().SingleAsync();
        Assert.Equal("b@example.com", saved.Email);
        Assert.Null(saved.ExternalIssuer);
        Assert.Null(saved.ExternalSubject);
        Assert.Null(saved.DisplayName);
    }

    [Fact]
    public async Task The_last_user_cannot_be_deleted_but_others_can()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var first = context.AppUsers.Add(new AppUser { Email = "a@example.com" }).Entity;
        var second = context.AppUsers.Add(new AppUser { Email = "b@example.com" }).Entity;
        await context.SaveChangesAsync();
        var repository = new UserRepository(context, new BootstrapUsers([]));

        Assert.True((await repository.DeleteAsync(first.Id, CancellationToken.None)).IsSuccess);
        Assert.True((await repository.DeleteAsync(second.Id, CancellationToken.None)).IsFailed);
        Assert.Equal("b@example.com", (await context.AppUsers.SingleAsync()).Email);
    }

    [Fact]
    public async Task Bootstrap_users_cannot_be_deleted_or_have_their_email_changed()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var admin = context.AppUsers.Add(new AppUser { Email = "admin@example.com" }).Entity;
        var other = context.AppUsers.Add(new AppUser { Email = "a@example.com" }).Entity;
        await context.SaveChangesAsync();
        var repository = new UserRepository(context, new BootstrapUsers([" Admin@Example.com "]));

        var deleted = await repository.DeleteAsync(admin.Id, CancellationToken.None);
        var changed = await repository.SaveAsync(new UserSaveRequest { Id = admin.Id, Email = "b@example.com" }, CancellationToken.None);
        var unchanged = await repository.SaveAsync(new UserSaveRequest { Id = admin.Id, Email = "ADMIN@example.com" }, CancellationToken.None);
        var otherDeleted = await repository.DeleteAsync(other.Id, CancellationToken.None);

        Assert.True(deleted.IsFailed);
        Assert.True(changed.IsFailed);
        Assert.True(unchanged.IsSuccess);
        Assert.True(otherDeleted.IsSuccess);
        Assert.Equal("admin@example.com", (await context.AppUsers.AsNoTracking().SingleAsync()).Email);
    }

    [Fact]
    public async Task A_created_api_key_authenticates_and_only_its_hash_is_stored()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();

        var created = await new ApiKeyRepository(context, TestDatabase.TimeProvider)
            .CreateAsync(new ApiKeyCreateRequest { Name = " Home Assistant " }, CancellationToken.None);

        Assert.True(created.IsSuccess);
        var key = created.Value.Key;

        var saved = await context.ApiKeys.AsNoTracking().SingleAsync();
        Assert.Equal("Home Assistant", saved.Name);
        Assert.NotEqual(key, saved.KeyHash);
        Assert.StartsWith(saved.KeyPrefix, key, StringComparison.Ordinal);

        var store = new ApiKeyStore(context, TestDatabase.TimeProvider);

        Assert.Equal("Home Assistant", (await store.FindAsync(ApiKeyGenerator.Hash(key), CancellationToken.None))?.Name);
        Assert.Null(await store.FindAsync(ApiKeyGenerator.Hash(key + "x"), CancellationToken.None));
        Assert.Equal(TestDatabase.Now, (await context.ApiKeys.AsNoTracking().SingleAsync()).LastUsedOn);
    }

    [Fact]
    public async Task Api_key_names_are_unique_and_a_deleted_key_stops_working()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();
        var repository = new ApiKeyRepository(context, TestDatabase.TimeProvider);

        var first = await repository.CreateAsync(new ApiKeyCreateRequest { Name = "Script" }, CancellationToken.None);
        var duplicate = await repository.CreateAsync(new ApiKeyCreateRequest { Name = "Script" }, CancellationToken.None);

        Assert.True(duplicate.IsFailed);

        await repository.DeleteAsync(first.Value.Id, CancellationToken.None);

        var store = new ApiKeyStore(context, TestDatabase.TimeProvider);
        Assert.Null(await store.FindAsync(ApiKeyGenerator.Hash(first.Value.Key), CancellationToken.None));
    }

    [Fact]
    public void Generated_keys_are_unique_and_hash_consistently()
    {
        var a = ApiKeyGenerator.Generate();
        var b = ApiKeyGenerator.Generate();

        Assert.NotEqual(a.Key, b.Key);
        Assert.Equal(a.Hash, ApiKeyGenerator.Hash(a.Key));
        Assert.Equal(64, a.Hash.Length);
    }
}
