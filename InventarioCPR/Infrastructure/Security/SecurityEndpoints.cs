using System.Security.Claims;
using InventarioCPR.Application.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Infrastructure.Security;

public static class SecurityEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/_session", async (HttpContext context, SignInManager<AccessUser> signIn) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (context.User.Identity?.IsAuthenticated != true) return Results.Unauthorized();
            var account = await signIn.ValidateSecurityStampAsync(context.User);
            return account?.IsActive == true ? Results.NoContent() : Results.Unauthorized();
        }).AllowAnonymous();

        app.MapGet("/acceso", (HttpContext context, IAntiforgery antiforgery) =>
            Html(context, AccountPages.Login(Token(context, antiforgery), NormalizeReturnUrl(context.Request.Query["ReturnUrl"]), context.Request.Query.ContainsKey("error"))))
            .AllowAnonymous();

        app.MapPost("/acceso", async (HttpContext context, IAntiforgery antiforgery,
            UserManager<AccessUser> users, SignInManager<AccessUser> signIn) =>
        {
            if (!await ValidateAsync(context, antiforgery)) return Results.BadRequest();
            var form = await context.Request.ReadFormAsync();
            var name = form["usuario"].ToString().Trim();
            var password = form["clave"].ToString();
            var returnUrl = NormalizeReturnUrl(form["returnUrl"]);
            if (name.Length > 256 || password.Length > 1024) return Results.Redirect(LoginErrorUrl(returnUrl));
            var account = await users.FindByNameAsync(name);
            if (account is null && name.Contains('@'))
                account = await users.FindByEmailAsync(name);
            if (account?.IsActive != true) return Results.Redirect(LoginErrorUrl(returnUrl));
            var result = await signIn.PasswordSignInAsync(account, password, isPersistent: false, lockoutOnFailure: true);
            return result.Succeeded
                ? Results.LocalRedirect(returnUrl)
                : Results.Redirect(LoginErrorUrl(returnUrl));
        }).AllowAnonymous().RequireRateLimiting("login");

        app.MapPost("/salir", async (HttpContext context, IAntiforgery antiforgery,
            SignInManager<AccessUser> signIn, UserManager<AccessUser> users) =>
        {
            if (!await ValidateAsync(context, antiforgery)) return Results.BadRequest();
            var account = await users.GetUserAsync(context.User);
            if (account is not null) await users.UpdateSecurityStampAsync(account);
            await signIn.SignOutAsync();
            return Results.Redirect("/acceso");
        }).RequireAuthorization();

        app.MapGet("/acceso-denegado", (HttpContext context) => Html(context, AccountPages.Denied(), StatusCodes.Status403Forbidden))
            .RequireAuthorization();

        app.MapGet("/cuenta/contrasena", (HttpContext context, IAntiforgery antiforgery) => Html(context, context.Request.Query.ContainsKey("lista") && !MustChange(context.User)
            ? AccountPages.PasswordChanged()
            : AccountPages.Password(Token(context, antiforgery), context.User.Identity?.Name ?? "", MustChange(context.User), [])))
            .RequireAuthorization();

        app.MapPost("/cuenta/contrasena", async (HttpContext context, IAntiforgery antiforgery, AccessDbContext db,
            UserManager<AccessUser> users, SignInManager<AccessUser> signIn, ILoggerFactory logs) =>
        {
            if (!await ValidateAsync(context, antiforgery)) return Results.BadRequest();
            var form = await context.Request.ReadFormAsync();
            string current = form["actual"].ToString(), next = form["nueva"].ToString(), repeated = form["repetida"].ToString();
            IResult Again(bool wrongCurrent, params string[] errors) => Html(context, AccountPages.Password(Token(context, antiforgery),
                context.User.Identity?.Name ?? "", MustChange(context.User), errors, wrongCurrent), StatusCodes.Status400BadRequest);
            if (current.Length is < 1 or > 1024 || next.Length is < 1 or > 1024) return Again(false, "Escriba la contraseña actual y la nueva.");
            if (next != repeated) return Again(false, "Las dos contraseñas nuevas no coinciden. Escríbalas de nuevo.");
            var account = await signIn.ValidateSecurityStampAsync(context.User);
            if (account?.IsActive != true) { await signIn.SignOutAsync(); return Results.Redirect("/acceso"); }
            // The same failed-attempt counter and lockout as the login page.
            var check = await signIn.CheckPasswordSignInAsync(account, current, lockoutOnFailure: true);
            if (check.IsLockedOut) { await signIn.SignOutAsync(); return Results.Redirect("/acceso?error=1"); }
            if (!check.Succeeded) return Again(true, "La contraseña actual no es correcta.");
            if (next == current) return Again(false, "La contraseña nueva debe ser distinta de la actual.");

            await using var tx = await db.Database.BeginTransactionAsync();
            var changed = await users.ChangePasswordAsync(account, current, next);
            if (changed.Succeeded && (await users.GetClaimsAsync(account)).Where(x => x.Type == MustChangePassword).ToArray() is { Length: > 0 } pending)
                changed = await users.RemoveClaimsAsync(account, pending);
            if (!changed.Succeeded) return Again(false, Explain(changed));
            await tx.CommitAsync();
            await signIn.RefreshSignInAsync(account); // Identity already replaced the security stamp: every other session ends.
            Log(logs).LogInformation("La cuenta {Account} cambió su contraseña.", account.Id);
            return Results.Redirect("/cuenta/contrasena?lista=1");
        }).RequireAuthorization().RequireRateLimiting("password");

        app.MapGet("/admin/usuarios", async (HttpContext context, IAntiforgery antiforgery, UserManager<AccessUser> users, AccessDbContext db) =>
            await AccountsAsync(context, antiforgery, users, db)).RequireAuthorization(InventoryPolicies.ManageUsers);

        app.MapPost("/admin/usuarios", async (HttpContext context, IAntiforgery antiforgery,
            UserManager<AccessUser> users, RoleManager<IdentityRole<Guid>> roles, AccessDbContext db, ILoggerFactory logs) =>
        {
            if (!await ValidateAsync(context, antiforgery)) return Results.BadRequest();
            var form = await context.Request.ReadFormAsync();
            var name = form["usuario"].ToString().Trim();
            var email = form["correo"].ToString().Trim();
            var password = form["clave"].ToString();
            var role = form["perfil"].ToString();
            if (name.Length is < 1 or > 256 || email.Length is < 1 or > 256 || password.Length > 1024 ||
                role is not (InventoryPolicies.Administrator or InventoryPolicies.Operator or InventoryPolicies.Viewer) ||
                !await roles.RoleExistsAsync(role)) return Results.BadRequest();

            IdentityResult result;
            var account = new AccessUser { UserName = name, Email = email };
            await using (var tx = await db.Database.BeginTransactionAsync())
            {
                result = await users.CreateAsync(account, password);
                if (result.Succeeded) result = await users.AddToRoleAsync(account, role);
                if (result.Succeeded) result = await users.AddClaimAsync(account, new(MustChangePassword, "true"));
                if (result.Succeeded) await tx.CommitAsync();
            }
            if (!result.Succeeded) return await AccountsAsync(context, antiforgery, users, db, Explain(result), new(name, email, role));
            Log(logs).LogInformation("La cuenta {Actor} creó la cuenta {Account} con el perfil {Role}.", users.GetUserId(context.User), account.Id, role);
            return Results.Redirect("/admin/usuarios?hecho=creada");
        }).RequireAuthorization(InventoryPolicies.ManageUsers);

        app.MapPost("/admin/usuarios/{id:guid}/contrasena", async (Guid id, HttpContext context, IAntiforgery antiforgery,
            UserManager<AccessUser> users, AccessDbContext db, ILoggerFactory logs) =>
        {
            if (!await ValidateAsync(context, antiforgery)) return Results.BadRequest();
            if (users.GetUserId(context.User) == id.ToString()) return Results.BadRequest("Use «Cambiar mi contraseña» para su propia cuenta.");
            var password = (await context.Request.ReadFormAsync())["clave"].ToString();
            var account = await users.FindByIdAsync(id.ToString());
            if (account is null) return Results.NotFound();
            if (!account.IsActive || password.Length > 1024) return Results.BadRequest();
            IdentityResult result;
            await using (var tx = await db.Database.BeginTransactionAsync())
            {
                result = await SetTemporaryPasswordAsync(users, account, password);
                if (result.Succeeded) await tx.CommitAsync();
            }
            if (!result.Succeeded) return await AccountsAsync(context, antiforgery, users, db, Explain(result), failed: id);
            Log(logs).LogInformation("La cuenta {Actor} restableció la contraseña de la cuenta {Account}.", users.GetUserId(context.User), id);
            return Results.Redirect("/admin/usuarios?hecho=restablecida");
        }).RequireAuthorization(InventoryPolicies.ManageUsers).RequireRateLimiting("password");

        foreach (var active in new[] { false, true })
            app.MapPost("/admin/usuarios/{id:guid}/" + (active ? "reactivar" : "desactivar"), async (Guid id, HttpContext context,
                IAntiforgery antiforgery, UserManager<AccessUser> users, ILoggerFactory logs) =>
            {
                if (!await ValidateAsync(context, antiforgery)) return Results.BadRequest();
                if (users.GetUserId(context.User) == id.ToString()) return Results.BadRequest("No puede desactivar su propia cuenta.");
                var account = await users.FindByIdAsync(id.ToString());
                if (account is null) return Results.NotFound();
                account.IsActive = active;
                var updated = await users.UpdateAsync(account);
                if (!updated.Succeeded) return Results.BadRequest();
                await users.UpdateSecurityStampAsync(account);
                Log(logs).LogInformation("La cuenta {Actor} cambió el estado de la cuenta {Account}; activa: {Active}.", users.GetUserId(context.User), id, active);
                return Results.Redirect("/admin/usuarios?hecho=" + (active ? "reactivada" : "desactivada"));
            }).RequireAuthorization(InventoryPolicies.ManageUsers);
    }

    /// <summary>Ends sessions of deactivated accounts and keeps accounts with a temporary password on the page where they replace it.</summary>
    public static IApplicationBuilder UseAccountState(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var users = context.RequestServices.GetRequiredService<UserManager<AccessUser>>();
            if ((await users.GetUserAsync(context.User))?.IsActive != true)
            {
                await context.SignOutAsync(IdentityConstants.ApplicationScheme);
                if (context.Request.Path.Equals("/_session"))
                {
                    context.Response.Headers.CacheControl = "no-store";
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                }
                else if (WantsPage(context.Request)) context.Response.Redirect("/acceso");
                else context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            if (MustChange(context.User) && !Allowed.Any(x => context.Request.Path.Equals(x, StringComparison.OrdinalIgnoreCase)))
            {
                if (WantsPage(context.Request)) context.Response.Redirect("/cuenta/contrasena");
                else context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }
        await next(context);
    });

    /// <summary>An exceeded limit would otherwise leave the person on an empty page.</summary>
    internal static async ValueTask TooManyAttempts(OnRejectedContext rejected, CancellationToken ct)
    {
        var http = rejected.HttpContext;
        if (!http.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase)) return;
        http.Response.ContentType = "text/html; charset=utf-8";
        await http.Response.WriteAsync(AccountPages.TooMany(), ct);
    }

    private static bool WantsPage(HttpRequest request) =>
        HttpMethods.IsGet(request.Method) && request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase);

    /// <summary>Resets a password through Identity and requires the owner to replace it. Also used by the operations tool.</summary>
    public static async Task<IdentityResult> SetTemporaryPasswordAsync(UserManager<AccessUser> users, AccessUser account, string password)
    {
        var result = await users.ResetPasswordAsync(account, await users.GeneratePasswordResetTokenAsync(account), password); // Also ends its sessions.
        if (result.Succeeded && !(await users.GetClaimsAsync(account)).Any(x => x.Type == MustChangePassword))
            result = await users.AddClaimAsync(account, new(MustChangePassword, "true"));
        if (result.Succeeded) result = await users.SetLockoutEndDateAsync(account, null);
        if (result.Succeeded) result = await users.ResetAccessFailedCountAsync(account);
        return result;
    }

    /// <summary>Password and lockout rules, in one place for the application and the operations tool.</summary>
    public static void Configure(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 14;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
    }

    public const string MustChangePassword = "inventariocpr:cambiar-contrasena";
    private static readonly string[] Allowed = ["/cuenta/contrasena", "/salir", "/healthz"];
    private static bool MustChange(ClaimsPrincipal user) => user.HasClaim(x => x.Type == MustChangePassword);
    private static ILogger Log(ILoggerFactory logs) => logs.CreateLogger("InventarioCPR.Cuentas");
    private static string Token(HttpContext context, IAntiforgery antiforgery) => antiforgery.GetAndStoreTokens(context).RequestToken ?? "";

    private static IResult Html(HttpContext context, string html, int status = StatusCodes.Status200OK)
    {
        context.Response.Headers.CacheControl = "no-store";
        return Results.Content(html, "text/html; charset=utf-8", statusCode: status);
    }

    private static async Task<IResult> AccountsAsync(HttpContext context, IAntiforgery antiforgery, UserManager<AccessUser> users, AccessDbContext db,
        IReadOnlyCollection<string>? errors = null, AccountPages.NewAccount? input = null, Guid? failed = null)
    {
        var own = users.GetUserId(context.User);
        var now = DateTimeOffset.UtcNow;
        var rows = await db.Users.AsNoTracking().OrderByDescending(x => x.IsActive).ThenBy(x => x.UserName).Take(200).Select(x => new
        {
            x.Id, x.UserName, x.Email, x.IsActive, x.LockoutEnd,
            Roles = (from link in db.UserRoles join role in db.Roles on link.RoleId equals role.Id where link.UserId == x.Id orderby role.Name select role.Name).ToList(),
            MustChange = db.UserClaims.Any(c => c.UserId == x.Id && c.ClaimType == MustChangePassword)
        }).ToListAsync();
        var done = errors is not null ? null : context.Request.Query["hecho"].ToString() switch
        {
            "creada" => "Cuenta creada. Entregue la contraseña temporal en persona.",
            "restablecida" => "Contraseña restablecida. Entregue la temporal en persona; deberá cambiarla al entrar.",
            "desactivada" => "Cuenta desactivada. Sus sesiones se cerraron y su historial se conserva.",
            "reactivada" => "Cuenta reactivada. Conserva su contraseña y su perfil.",
            _ => null
        };
        return Html(context, AccountPages.Accounts(Token(context, antiforgery),
            rows.Select(x => new AccountPages.Account(x.Id, x.UserName ?? "", x.Email ?? "", x.Roles.Count == 0 ? "Sin perfil" : string.Join(", ", x.Roles),
                x.IsActive, x.MustChange, x.LockoutEnd > now, x.Id.ToString() == own)).ToList(),
            input ?? new(), errors ?? [], failed, done), errors is null ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest);
    }

    private static string[] Explain(IdentityResult result) => result.Errors.Select(x => x.Code switch
    {
        nameof(IdentityErrorDescriber.PasswordTooShort) => "La contraseña necesita al menos 14 caracteres.",
        nameof(IdentityErrorDescriber.PasswordRequiresDigit) => "Agregue al menos un número a la contraseña.",
        nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) => "Agregue al menos un símbolo a la contraseña, por ejemplo un punto o un guion.",
        nameof(IdentityErrorDescriber.PasswordRequiresUpper) => "Agregue al menos una letra mayúscula a la contraseña.",
        nameof(IdentityErrorDescriber.PasswordRequiresLower) => "Agregue al menos una letra minúscula a la contraseña.",
        nameof(IdentityErrorDescriber.DuplicateUserName) => "Ya existe una cuenta con ese usuario.",
        nameof(IdentityErrorDescriber.DuplicateEmail) => "Ya existe una cuenta con ese correo.",
        nameof(IdentityErrorDescriber.InvalidUserName) => "El usuario solo admite letras sin acento, números, punto, guion y arroba.",
        nameof(IdentityErrorDescriber.InvalidEmail) => "El correo no tiene un formato válido.",
        _ => "No se pudo guardar. Actualice la página e inténtelo de nuevo."
    }).Distinct().ToArray();

    private static async Task<bool> ValidateAsync(HttpContext context, IAntiforgery antiforgery)
    {
        try { await antiforgery.ValidateRequestAsync(context); return true; }
        catch (AntiforgeryValidationException) { return false; }
    }

    internal static string NormalizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl[0] != '/' ||
            returnUrl.StartsWith("//", StringComparison.Ordinal) ||
            returnUrl.StartsWith("/\\", StringComparison.Ordinal) ||
            returnUrl.Any(char.IsControl))
            return "/";

        var path = returnUrl.Split('?', '#')[0].TrimEnd('/');
        if (path.Equals("/acceso", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("/salir", StringComparison.OrdinalIgnoreCase))
            return "/";

        return returnUrl;
    }

    private static string LoginErrorUrl(string returnUrl) =>
        $"/acceso?error=1&ReturnUrl={Uri.EscapeDataString(returnUrl)}";
}
