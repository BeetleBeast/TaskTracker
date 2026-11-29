using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Hardening;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

public class AccountsTests
{
    private static async Task<IdentityResult> CreateAsync(HardenedApiFactory factory, string email, string password)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.CreateAsync(new AppUser { UserName = email, Email = email }, password);
    }

    private static async Task<bool> ExistsAsync(HardenedApiFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(email) is not null;
    }

    [Fact]
    public async Task The_identity_tables_exist_in_a_schema_built_database()
    {
        await using var factory = new HardenedApiFactory();
        await factory.InitializeAsync();

        Assert.True((await CreateAsync(factory, "a@b.test", "twelve chars")).Succeeded);
        Assert.True(await ExistsAsync(factory, "a@b.test"));
    }

    [Fact]
    public async Task The_password_policy_is_twelve_characters_and_nothing_else()
    {
        await using var factory = new HardenedApiFactory();
        await factory.InitializeAsync();

        Assert.False((await CreateAsync(factory, "short@b.test", "elevenchars")).Succeeded);
        Assert.True((await CreateAsync(factory, "plain@b.test", "aaaaaaaaaaaa")).Succeeded);
    }

    [Fact]
    public async Task A_second_account_with_the_same_email_is_refused()
    {
        await using var factory = new HardenedApiFactory();
        await factory.InitializeAsync();

        Assert.True((await CreateAsync(factory, "a@b.test", "twelve chars")).Succeeded);
        Assert.False((await CreateAsync(factory, "a@b.test", "another password")).Succeeded);
    }

    [Fact]
    public async Task create_user_creates_the_account()
    {
        await using var factory = new HardenedApiFactory();
        await factory.InitializeAsync();
        var output = new StringWriter();

        var code = await AccountTool.RunAsync(["create-user", "c@d.test"], new StringReader("long enough password\n"), output, factory.Services);

        Assert.Equal(0, code);
        Assert.True(await ExistsAsync(factory, "c@d.test"));
    }

    [Fact]
    public async Task create_user_fails_cleanly()
    {
        await using var factory = new HardenedApiFactory();
        await factory.InitializeAsync();
        Assert.True((await CreateAsync(factory, "dup@d.test", "twelve chars")).Succeeded);

        foreach (var (email, input) in new[] { ("e@d.test", ""), ("f@d.test", "short\n"), ("dup@d.test", "long enough password\n") })
        {
            var output = new StringWriter();
            var code = await AccountTool.RunAsync(["create-user", email], new StringReader(input), output, factory.Services);

            Assert.Equal(1, code);
            Assert.NotEmpty(output.ToString());
        }
        Assert.False(await ExistsAsync(factory, "e@d.test"));
        Assert.False(await ExistsAsync(factory, "f@d.test"));
    }
}
