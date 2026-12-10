using System.Net;
using System.Text.RegularExpressions;
using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Xunit;

namespace InventarioCPR.Tests;

/// <summary>Uses the real account endpoints, cookie and antiforgery over an in-memory server and a disposable local PostgreSQL.</summary>
public sealed class AccountSecurityTests
{
    private const string First = "Inicial-Ficticia-1", Second = "Segunda-Ficticia-2", Third = "Tercera-Ficticia-3";

    [CategoryLocalFact]
    public async Task OwnPasswordChangeNeedsTheCurrentOneAndEndsOtherSessions()
    {
        await using var f = await Server.Create(); await f.Account("ana", InventoryPolicies.Operator);
        using var here = f.Browser(); using var elsewhere = f.Browser();
        Assert.Equal(HttpStatusCode.OK, (await here.Login("ana", First)).StatusCode); await elsewhere.Login("ana", First);
        Assert.Equal(HttpStatusCode.NoContent, await elsewhere.Status("/_session"));

        Assert.Contains("no es correcta", await here.Change("Otra-Equivocada-9", Second, Second));
        Assert.Contains("no coinciden", await here.Change(First, Second, Third));
        Assert.Contains("distinta de la actual", await here.Change(First, First, First));
        var weak = await here.Change(First, "corta", "corta"); Assert.Contains("14 caracteres", weak); Assert.Contains("mayúscula", weak); Assert.DoesNotContain("corta\"", weak);
        Assert.Contains("Contraseña cambiada", await here.Change(First, Second, Second));

        Assert.Equal(HttpStatusCode.NoContent, await here.Status("/_session"));            // This session continues.
        Assert.Equal(HttpStatusCode.Unauthorized, await elsewhere.Status("/_session"));   // The other one ended.
        using var again = f.Browser(); Assert.Contains("error=1", (await again.Login("ana", First)).RequestMessage!.RequestUri!.Query);
        await again.Login("ana", Second); Assert.Equal(HttpStatusCode.NoContent, await again.Status("/_session"));
        Assert.Equal([InventoryPolicies.Operator], await f.Roles("ana"));
    }

    [CategoryLocalFact]
    public async Task TemporaryPasswordMustBeReplacedBeforeAnythingElse()
    {
        await using var f = await Server.Create(); await f.Account("admin", InventoryPolicies.Administrator);
        using var admin = f.Browser(); await admin.Login("admin", First);
        var rejected = await admin.Post("/admin/usuarios", "/admin/usuarios", ("usuario", "luis"), ("correo", "luis@example.invalid"), ("clave", "debil"), ("perfil", InventoryPolicies.Viewer));
        Assert.Contains("14 caracteres", rejected); Assert.Contains("value=\"luis\"", rejected); Assert.DoesNotContain("debil", rejected); Assert.Equal(1, await f.Count());
        Assert.Contains("Cuenta creada", await admin.Post("/admin/usuarios", "/admin/usuarios", ("usuario", "luis"), ("correo", "luis@example.invalid"), ("clave", First), ("perfil", InventoryPolicies.Viewer)));

        using var luis = f.Browser(); var landed = await luis.Login("luis", First);
        Assert.Equal("/cuenta/contrasena", landed.RequestMessage!.RequestUri!.AbsolutePath); Assert.Contains("es temporal", await landed.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, await luis.Status("/_blazor")); Assert.Equal(HttpStatusCode.Forbidden, await luis.Status("/privado"));
        Assert.Contains("distinta de la actual", await luis.Change(First, First, First));
        Assert.Contains("Contraseña cambiada", await luis.Change(First, Second, Second));
        Assert.Equal(HttpStatusCode.OK, await luis.Status("/privado"));

        // A forgotten password: reset, forced change, and the previous session ends.
        var id = await f.Id("luis");
        Assert.Contains("Contraseña restablecida", await admin.Post("/admin/usuarios", $"/admin/usuarios/{id}/contrasena", ("clave", Third)));
        Assert.Equal(HttpStatusCode.Unauthorized, await luis.Status("/_session"));
        using var back = f.Browser(); Assert.Equal("/cuenta/contrasena", (await back.Login("luis", Third)).RequestMessage!.RequestUri!.AbsolutePath);
        Assert.Equal([InventoryPolicies.Viewer], await f.Roles("luis"));
    }

    [CategoryLocalFact]
    public async Task DeactivationReactivationLockoutAndPermissionsAreKept()
    {
        await using var f = await Server.Create(); await f.Account("admin", InventoryPolicies.Administrator); await f.Account("ana", InventoryPolicies.Operator);
        using var admin = f.Browser(); await admin.Login("admin", First); var id = await f.Id("ana"); var own = await f.Id("admin");
        using var ana = f.Browser(); await ana.Login("ana", First);
        foreach (var path in new[] { $"/admin/usuarios/{own}/contrasena", $"/admin/usuarios/{own}/desactivar", $"/admin/usuarios/{id}/reactivar", "/admin/usuarios" })
            Assert.DoesNotContain("hecho=", (await ana.Send(path, await ana.Token("/cuenta/contrasena"), ("clave", Third))).RequestMessage!.RequestUri!.Query); // Not an administrator.
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Send($"/admin/usuarios/{own}/contrasena", await admin.Token("/admin/usuarios"), ("clave", Third))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.Send($"/admin/usuarios/{id}/desactivar", "falso")).StatusCode); // Antiforgery.

        Assert.Contains("Cuenta desactivada", await admin.Post("/admin/usuarios", $"/admin/usuarios/{id}/desactivar"));
        Assert.EndsWith("/acceso", await ana.Landing("/")); Assert.NotEqual(HttpStatusCode.OK, await ana.Status("/privado")); Assert.Contains("error=1", (await f.Browser().Login("ana", First)).RequestMessage!.RequestUri!.Query);
        Assert.Contains("Cuenta reactivada", await admin.Post("/admin/usuarios", $"/admin/usuarios/{id}/reactivar"));
        using var returned = f.Browser(); await returned.Login("ana", First); Assert.Equal(HttpStatusCode.OK, await returned.Status("/privado"));

        // Wrong current passwords lock the account exactly like wrong logins do; a reset by the administrator unlocks it.
        for (var i = 0; i < 4; i++) Assert.Contains("no es correcta", await returned.Change("Mala-Ficticia-00" + i, Second, Second));
        Assert.Contains("No se pudo iniciar", await returned.Change("Mala-Ficticia-005", Second, Second));
        Assert.Contains("Bloqueada por intentos fallidos", WebUtility.HtmlDecode(await admin.Get("/admin/usuarios")));
        await admin.Post("/admin/usuarios", $"/admin/usuarios/{id}/contrasena", ("clave", Third));
        Assert.Equal("/cuenta/contrasena", (await f.Browser().Login("ana", Third)).RequestMessage!.RequestUri!.AbsolutePath);
    }

    [CategoryLocalFact]
    public async Task TooManyAttemptsExplainTheWait()
    {
        await using var f = await Server.Create(limit: 1); using var browser = f.Browser(); await browser.Login("nadie", First);
        var response = await browser.Login("nadie", First); Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Contains("Espere un minuto", await response.Content.ReadAsStringAsync());
    }

    private sealed class Server : IAsyncDisposable
    {
        private WebApplication app = null!; private string admin = "", database = "";
        public static async Task<Server> Create(int limit = 1000)
        {
            var f = new Server(); var target = TestDatabase.LocalAdmin("INVENTARIOCPR_CATEGORIES_LOCAL_POSTGRES"); f.admin = target.ConnectionString; f.database = "inventariocpr_accounts_test_" + Guid.NewGuid().ToString("N");
            await f.Sql($"CREATE DATABASE \"{f.database}\""); target.Database = f.database; var connection = target.ConnectionString;
            var builder = WebApplication.CreateBuilder(); builder.WebHost.UseTestServer(); builder.Logging.ClearProviders();
            builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider(); builder.Services.AddAntiforgery();
            builder.Services.AddDbContext<AccessDbContext>(o => o.UseNpgsql(connection, x => x.MigrationsHistoryTable("__AuthMigrationsHistory")));
            builder.Services.AddIdentity<AccessUser, IdentityRole<Guid>>(SecurityEndpoints.Configure).AddEntityFrameworkStores<AccessDbContext>().AddDefaultTokenProviders();
            builder.Services.ConfigureApplicationCookie(o => { o.LoginPath = "/acceso"; o.AccessDeniedPath = "/acceso-denegado"; });
            builder.Services.AddAuthorization(InventoryPolicies.Configure);
            builder.Services.AddRateLimiter(o => { o.OnRejected = SecurityEndpoints.TooManyAttempts; o.RejectionStatusCode = 429; foreach (var name in new[] { "login", "password" }) o.AddFixedWindowLimiter(name, x => { x.PermitLimit = limit; x.Window = TimeSpan.FromMinutes(1); }); });
            f.app = builder.Build(); f.app.UseRouting(); f.app.UseAuthentication(); f.app.UseRateLimiter(); f.app.UseAccountState(); f.app.UseAuthorization();
            SecurityEndpoints.Map(f.app); f.app.MapGet("/", () => "Inicio").RequireAuthorization(); f.app.MapGet("/privado", () => "Privado").RequireAuthorization(InventoryPolicies.Read);
            await f.Use(async services =>
            {
                await services.GetRequiredService<AccessDbContext>().Database.MigrateAsync();
                foreach (var role in new[] { InventoryPolicies.Administrator, InventoryPolicies.Operator, InventoryPolicies.Viewer })
                    Assert.True((await services.GetRequiredService<RoleManager<IdentityRole<Guid>>>().CreateAsync(new(role))).Succeeded);
                return 0;
            });
            await f.app.StartAsync(); return f;
        }
        private async Task Sql(string sql) { await using var pg = new NpgsqlConnection(admin); await pg.OpenAsync(); await using var command = new NpgsqlCommand(sql, pg); await command.ExecuteNonQueryAsync(); }
        private async Task<T> Use<T>(Func<IServiceProvider, Task<T>> action) { await using var scope = app.Services.CreateAsyncScope(); return await action(scope.ServiceProvider); }
        private Task<T> Users<T>(Func<UserManager<AccessUser>, Task<T>> action) => Use(x => action(x.GetRequiredService<UserManager<AccessUser>>()));
        public Task<int> Account(string name, string role) => Users(async users =>
        {
            var account = new AccessUser { UserName = name, Email = name + "@example.invalid" };
            Assert.True((await users.CreateAsync(account, First)).Succeeded); Assert.True((await users.AddToRoleAsync(account, role)).Succeeded); return 0;
        });
        public Task<Guid> Id(string name) => Users(async users => (await users.FindByNameAsync(name))!.Id);
        public Task<IList<string>> Roles(string name) => Users(async users => await users.GetRolesAsync((await users.FindByNameAsync(name))!));
        public Task<int> Count() => Users(users => users.Users.CountAsync());
        public Client Browser() => new(app.GetTestServer().CreateHandler());
        public async ValueTask DisposeAsync() { await app.DisposeAsync(); await Sql($"DROP DATABASE \"{database}\" WITH (FORCE)"); }
    }

    private sealed class Client(HttpMessageHandler server) : IDisposable
    {
        private readonly HttpClient http = new(new Session(server)) { BaseAddress = new("https://localhost"), DefaultRequestHeaders = { { "Accept", "text/html" } } };
        public Task<string> Get(string path) => http.GetStringAsync(path);
        public async Task<HttpStatusCode> Status(string path) { using var request = new HttpRequestMessage(HttpMethod.Get, path); request.Headers.Add("Accept", "*/*"); request.Options.Set(Session.Stay, true); return (await http.SendAsync(request)).StatusCode; }
        public async Task<string> Landing(string path) => (await http.GetAsync(path)).RequestMessage!.RequestUri!.AbsolutePath;
        public async Task<string> Token(string page) => WebUtility.HtmlDecode(Regex.Match(await Get(page), "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value);
        public Task<HttpResponseMessage> Send(string action, string token, params (string, string)[] values) =>
            http.PostAsync(action, new FormUrlEncodedContent(values.Append(("__RequestVerificationToken", token)).Select(x => new KeyValuePair<string, string>(x.Item1, x.Item2))));
        public async Task<string> Post(string page, string action, params (string, string)[] values) => WebUtility.HtmlDecode(await (await Send(action, await Token(page), values)).Content.ReadAsStringAsync());
        public async Task<HttpResponseMessage> Login(string name, string password) => await Send("/acceso", await Token("/acceso"), ("usuario", name), ("clave", password), ("returnUrl", "/"));
        public async Task<string> Change(string current, string next, string repeated) => (await Post("/cuenta/contrasena", "/cuenta/contrasena", ("actual", current), ("nueva", next), ("repetida", repeated)));
        public void Dispose() => http.Dispose();
    }

    private sealed class Session(HttpMessageHandler server) : DelegatingHandler(server)
    {
        public static readonly HttpRequestOptionsKey<bool> Stay = new("stay");
        private readonly CookieContainer cookies = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            request.Options.TryGetValue(Stay, out var stay);
            for (var hops = 0; ; hops++)
            {
                if (cookies.GetCookieHeader(request.RequestUri!) is { Length: > 0 } header) { request.Headers.Remove("Cookie"); request.Headers.Add("Cookie", header); }
                var response = await base.SendAsync(request, ct); response.RequestMessage = request;
                if (response.Headers.TryGetValues("Set-Cookie", out var values)) foreach (var value in values) cookies.SetCookies(request.RequestUri!, value.Replace("samesite=lax", "", StringComparison.OrdinalIgnoreCase));
                if (stay || hops == 5 || response.Headers.Location is not { } next) return response;
                request = new(HttpMethod.Get, new Uri(request.RequestUri!, next)); request.Headers.Add("Accept", "text/html");
            }
        }
    }
}
