using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using BookStore.Web.Data;
using BookStore.Web.Gravity.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BookStore.Tests;

public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User", out var user) || string.IsNullOrWhiteSpace(user))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim> { new(ClaimTypes.Name, user.ToString()) };
        if (Request.Headers.TryGetValue("X-Test-Role", out var role) && !string.IsNullOrWhiteSpace(role))
            claims.Add(new Claim(ClaimTypes.Role, role.ToString()));

        var identity = new ClaimsIdentity(claims, "Test");
        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "Test")));
    }
}

public class AppFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _app = new("DataSource=:memory:");
    private readonly SqliteConnection _gravity = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(s =>
        {
            _app.Open();
            _gravity.Open();

            s.RemoveAll<DbContextOptions<AppDbContext>>();
            s.AddDbContext<AppDbContext>(o => o.UseSqlite(_app));

            s.RemoveAll<DbContextOptions<GravityContext>>();
            s.AddDbContext<GravityContext>(o => o.UseSqlite(_gravity));

            s.AddAuthentication().AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
            s.PostConfigure<AuthenticationOptions>(o => o.DefaultAuthenticateScheme = "Test");
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();

        var appDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        appDb.Database.EnsureCreated();

        var gravityDb = scope.ServiceProvider.GetRequiredService<GravityContext>();
        gravityDb.Database.EnsureCreated();
        GravityTestDb.Seed(gravityDb);

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _app.Dispose();
            _gravity.Dispose();
        }
    }
}

public class ApiIntegrationTests : IClassFixture<AppFactory>
{
    private readonly AppFactory _factory;

    public ApiIntegrationTests(AppFactory factory) => _factory = factory;

    private HttpClient Client(string? user = null, string? role = null)
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (user is not null) client.DefaultRequestHeaders.Add("X-Test-User", user);
        if (role is not null) client.DefaultRequestHeaders.Add("X-Test-Role", role);
        return client;
    }

    [Fact]
    public async Task Publishers_Anonymous_Returns401_NotRedirect() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client().GetAsync("/api/gravity/publishers?name=harper")).StatusCode);

    [Theory]
    [InlineData("/api/gravity/publishers")]
    [InlineData("/api/gravity/publishers?name=h")]
    [InlineData("/api/gravity/publishers?name=har&limit=0")]
    public async Task Publishers_InvalidQuery_Returns400(string url) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Client("user@test").GetAsync(url)).StatusCode);

    [Fact]
    public async Task Publishers_Authorized_Returns200AndJson()
    {
        var res = await Client("user@test").GetAsync("/api/gravity/publishers?name=harper");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        Assert.Contains("\"id\":1", body);
        Assert.Contains("\"name\":\"HarperCollins\"", body);
    }
}
