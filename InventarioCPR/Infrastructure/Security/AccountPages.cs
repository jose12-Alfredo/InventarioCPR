using System.Text;
using System.Text.Encodings.Web;
using InventarioCPR.Application.Security;

namespace InventarioCPR.Infrastructure.Security;

/// <summary>
/// Plain HTML for the account pages. They set or clear the Identity cookie, so they run outside the interactive circuit
/// and need no script to work. Colors, sizes and radii are the ones in wwwroot/app.css.
/// </summary>
internal static class AccountPages
{
    internal sealed record Account(Guid Id, string Name, string Email, string Role, bool IsActive, bool MustChange, bool IsLocked, bool IsOwn);
    internal sealed record NewAccount(string Name = "", string Email = "", string Role = InventoryPolicies.Viewer);

    internal const string PasswordRule = "Al menos 14 caracteres, con mayúscula, minúscula, número y símbolo. Una frase con un número y un signo es más fácil de recordar.";

    private static string E(string? value) => HtmlEncoder.Default.Encode(value ?? "");

    private const string Styles = """
        *{box-sizing:border-box}
        html{-webkit-text-size-adjust:100%;accent-color:#6d0dff}
        body{font:1rem/1.55 "Aptos","Segoe UI",Arial,sans-serif;background:#f6f7fb;color:#24262b;min-height:100dvh;margin:0;padding:1.5rem max(1rem,env(safe-area-inset-right)) 3rem max(1rem,env(safe-area-inset-left));caret-color:#6d0dff}
        ::selection{background:#eee5ff;color:#3f087f}
        main{width:min(100%,27rem);margin:clamp(0rem,8vh,5rem) auto 0;background:#fff;border:1px solid #dee1e8;border-radius:.75rem;padding:1.5rem}
        main.wide{width:min(100%,60rem);margin-top:0;background:none;border:0;padding:0}
        h1{font-size:clamp(1.35rem,2vw + 1rem,1.85rem);line-height:1.2;letter-spacing:-.02em;margin:0 0 .5rem;text-wrap:balance}
        h2{font-size:1.1rem;line-height:1.25;margin:0 0 .25rem}
        p{margin:0 0 .75rem;color:#626773;max-width:68ch;overflow-wrap:anywhere}
        a{color:#3f087f;font-weight:650;text-underline-offset:.2em}
        label{display:block;margin:1rem 0 .35rem;font-weight:650}
        .hint{margin:.35rem 0 0;font-size:.875rem}
        input:not([type=checkbox]),select{width:100%;min-height:2.75rem;border:1px solid #858a95;border-radius:.5rem;padding:.6rem .7rem;font:inherit;color:inherit;background:#fff}
        input[aria-invalid]{border-color:#b42318}
        .check{display:flex;gap:.6rem;align-items:center;min-height:2.75rem;font-weight:400;margin:.5rem 0 0}
        .check[hidden]{display:none}
        .check input{width:1.25rem;height:1.25rem;margin:0;flex:none}
        button{min-height:2.75rem;padding:.6rem 1.1rem;background:#6d0dff;color:#fff;border:1px solid #6d0dff;border-radius:.5rem;font:inherit;font-weight:700;cursor:pointer}
        button.main{width:100%;margin-top:1.25rem}
        button.create{margin-top:1.25rem}
        button.quiet,summary{background:#fff;color:#3f087f;border-color:#dee1e8}
        button:active{background:#3f087f;border-color:#3f087f;color:#fff}
        @media(hover:hover){button:hover{background:#3f087f;border-color:#3f087f;color:#fff}summary:hover{background:#f6f7fb}}
        :focus-visible{outline:2px solid #6d0dff;outline-offset:3px}
        .alert,.done{border:1px solid #f0b5ae;background:#fff0ee;color:#791d14;border-radius:.5rem;padding:.75rem .9rem;margin:1rem 0}
        .alert p,.done p{color:inherit;margin:0}.alert ul{padding-left:1.1rem;margin:0}
        .done{border-color:#bde3d0;background:#e4f5ed;color:#19724c}
        .out{margin-top:1rem}.out button{width:100%}
        .back{display:inline-flex;align-items:center;min-height:2.75rem}
        .panel{background:#fff;border:1px solid #dee1e8;border-radius:.75rem;padding:1.25rem;margin:1.25rem 0 2rem}
        .fields{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,20rem),1fr));gap:0 1.25rem}
        .fields>*{min-width:0}
        ul.accounts{list-style:none;margin:.75rem 0 1.5rem;padding:0;background:#fff;border:1px solid #dee1e8;border-radius:.75rem}
        .accounts>li{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:.5rem 1.25rem;align-items:start;padding:1rem 1.25rem}
        .accounts>li+li{border-top:1px solid #dee1e8}
        .who{min-width:0;overflow-wrap:anywhere}.who strong{display:block}.who>span{display:block;color:#626773;font-size:.9rem}
        .attention{color:#855000;font-weight:650}
        .actions{display:flex;flex-wrap:wrap;gap:.5rem;justify-content:flex-end}
        .actions form{margin:0}
        details{grid-column:1/-1}
        summary{display:inline-flex;align-items:center;min-height:2.75rem;padding:.6rem 1.1rem;border:1px solid #dee1e8;border-radius:.5rem;font-weight:700;cursor:pointer;list-style:none}
        summary::-webkit-details-marker{display:none}
        details form{max-width:27rem;padding-bottom:.5rem}
        @media(max-width:40rem){.accounts>li{grid-template-columns:minmax(0,1fr)}.actions{justify-content:flex-start}.panel,.accounts>li{padding:1rem}}
        """;

    // Optional help: without script the box stays hidden and everything else works the same.
    private const string ShowPasswords = """
        <label class="check" hidden><input type="checkbox" data-show> Mostrar lo que escribo</label>
        <script>(b=>{b.parentNode.hidden=false;const f=b.form;b.onchange=()=>f.querySelectorAll('[data-secret]').forEach(i=>i.type=b.checked?'text':'password');f.addEventListener('submit',()=>{b.checked=false;b.onchange()})})([...document.querySelectorAll('[data-show]')].pop())</script>
        """;

    private static string Page(string title, string body, bool wide = false) => $"""
        <!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
        <link rel="icon" type="image/png" href="/favicon.png"><title>{title} | InventarioCPR</title><style>{Styles}</style></head><body><main{(wide ? " class=\"wide\"" : "")}>{body}</main></body></html>
        """;

    private static string Token(string token) => $"<input type=\"hidden\" name=\"__RequestVerificationToken\" value=\"{E(token)}\">";

    private static string Secret(string id, string name, string label, string autocomplete, bool invalid = false, string? hint = null) =>
        $"<label for=\"{id}\">{label}</label><input id=\"{id}\" name=\"{name}\" type=\"password\" data-secret autocomplete=\"{autocomplete}\" required maxlength=\"1024\"" +
        (invalid ? " aria-invalid=\"true\" autofocus" : "") + (hint is null ? ">" : $" aria-describedby=\"{id}-ayuda\"><p class=\"hint\" id=\"{id}-ayuda\">{E(hint)}</p>");

    private static string Alert(IReadOnlyCollection<string> errors) => errors.Count switch
    {
        0 => "",
        1 => $"<div class=\"alert\" role=\"alert\"><p>{E(errors.First())}</p></div>",
        _ => $"<div class=\"alert\" role=\"alert\"><ul>{string.Concat(errors.Select(x => $"<li>{E(x)}</li>"))}</ul></div>"
    };

    internal static string Login(string token, string returnUrl, bool failed) => Page("Acceso", $"""
        <h1>InventarioCPR</h1><p>Acceso para cuentas autorizadas.</p>{Alert(failed ? ["No se pudo iniciar sesión. Compruebe los datos o espere si la cuenta está bloqueada."] : [])}
        <form method="post" action="/acceso">{Token(token)}<input type="hidden" name="returnUrl" value="{E(returnUrl)}">
        <label for="usuario">Usuario o correo electrónico</label><input id="usuario" name="usuario" autocomplete="username" autocapitalize="none" spellcheck="false" required maxlength="256">
        {Secret("clave", "clave", "Contraseña", "current-password")}
        <button class="main" type="submit">Iniciar sesión</button></form>
        <p class="hint out">Si olvidó su contraseña, pida a la persona que administra las cuentas que la restablezca.</p>
        """);

    internal static string PasswordChanged() => Page("Contraseña cambiada", """
        <h1>Contraseña cambiada</h1><div class="done" role="status"><p>Ya puede usar la contraseña nueva. Las sesiones abiertas en otros equipos se cerrarán.</p></div>
        <a class="back" href="/inventario">Ir al inventario</a>
        """);

    internal static string Password(string token, string name, bool forced, IReadOnlyCollection<string> errors, bool wrongCurrent = false) => Page("Cambiar contraseña", $"""
        <h1>{(forced ? "Elija su contraseña" : "Cambiar mi contraseña")}</h1>
        <p>{(forced ? $"{E(name)}, su contraseña actual es temporal. Elija una que solo usted conozca para continuar." : $"Cuenta: {E(name)}")}</p>{Alert(errors)}
        <form method="post" action="/cuenta/contrasena">{Token(token)}
        {Secret("actual", "actual", forced ? "Contraseña temporal" : "Contraseña actual", "current-password", wrongCurrent)}
        {Secret("nueva", "nueva", "Contraseña nueva", "new-password", errors.Count > 0 && !wrongCurrent, PasswordRule)}
        {Secret("repetida", "repetida", "Repita la contraseña nueva", "new-password")}
        {ShowPasswords}
        <button class="main" type="submit">Guardar contraseña</button></form>
        {(forced ? $"<form class=\"out\" method=\"post\" action=\"/salir\">{Token(token)}<button class=\"quiet\" type=\"submit\">Cerrar sesión</button></form>" : "<a class=\"back\" href=\"/inventario\">Volver sin cambiarla</a>")}
        """);

    internal static string TooMany() => Page("Espere un momento", """
        <h1>Espere un minuto</h1><p>Hubo demasiados intentos seguidos. Por seguridad, vuelva a intentarlo dentro de un minuto. No se cambió nada.</p><a class="back" href="/acceso">Volver</a>
        """);

    internal static string Denied() => Page("Sin permiso", """
        <h1>No tiene permiso para ver esta página</h1><p>Pida a la persona que administra las cuentas que revise su perfil.</p><a class="back" href="/inventario">Ir al inventario</a>
        """);

    internal static string Accounts(string token, IReadOnlyList<Account> accounts, NewAccount input, IReadOnlyCollection<string> errors, Guid? failed, string? done)
    {
        var html = new StringBuilder("<a class=\"back\" href=\"/inventario\">Volver al inventario</a><h1>Cuentas de acceso</h1><p>Permiten entrar a la aplicación. No representan empleados ni asignan equipos.</p>");
        if (done is not null) html.Append($"<div class=\"done\" role=\"status\"><p>{E(done)}</p></div>");
        html.Append($"<h2 id=\"lista\">Cuentas ({accounts.Count})</h2><ul class=\"accounts\" aria-labelledby=\"lista\">");
        foreach (var x in accounts)
        {
            var state = !x.IsActive ? "Desactivada" : x.IsLocked ? "Bloqueada por intentos fallidos" : x.MustChange ? "Debe elegir su contraseña al entrar" : "Activa";
            html.Append($"<li><div class=\"who\"><strong>{E(x.Name)}{(x.IsOwn ? " (su cuenta)" : "")}</strong><span>{E(x.Email)}</span><span>{E(x.Role)} · <span{(state == "Activa" ? "" : " class=\"attention\"")}>{state}</span></span></div><div class=\"actions\">");
            if (x.IsOwn) html.Append("<a class=\"back\" href=\"/cuenta/contrasena\">Cambiar mi contraseña</a></div>");
            else
            {
                var verb = x.IsActive ? "Desactivar" : "Reactivar";
                html.Append($"<form method=\"post\" action=\"/admin/usuarios/{x.Id}/{verb.ToLowerInvariant()}\">{Token(token)}<button class=\"quiet\" type=\"submit\" aria-label=\"{verb} la cuenta de {E(x.Name)}\">{verb}</button></form></div>");
                if (x.IsActive)
                    html.Append($"<details{(failed == x.Id ? " open" : "")}><summary aria-label=\"Restablecer contraseña de {E(x.Name)}\">Restablecer contraseña</summary>")
                        .Append($"<form method=\"post\" action=\"/admin/usuarios/{x.Id}/contrasena\">{(failed == x.Id ? Alert(errors) : "")}{Token(token)}")
                        .Append(Secret("clave-" + x.Id, "clave", "Contraseña temporal", "new-password", failed == x.Id, PasswordRule + " Se cerrarán sus sesiones y deberá elegir otra al entrar."))
                        .Append(ShowPasswords).Append("<button class=\"main\" type=\"submit\">Guardar contraseña temporal</button></form></details>");
            }
            html.Append("</li>");
        }
        var rejected = errors.Count > 0 && failed is null;
        html.Append($"</ul><section class=\"panel\" aria-labelledby=\"nueva\"><h2 id=\"nueva\">Crear una cuenta</h2><p>Una por persona. La contraseña es temporal: al entrar por primera vez deberá elegir la suya.</p>{(rejected ? Alert(errors) : "")}<form method=\"post\" action=\"/admin/usuarios#nueva\">{Token(token)}<div class=\"fields\">")
            .Append($"<div><label for=\"usuario\">Usuario</label><input id=\"usuario\" name=\"usuario\" autocomplete=\"off\" autocapitalize=\"none\" spellcheck=\"false\" required maxlength=\"256\" value=\"{E(input.Name)}\" aria-describedby=\"usuario-ayuda\"{(rejected ? " autofocus" : "")}><p class=\"hint\" id=\"usuario-ayuda\">Sin espacios ni acentos. Por ejemplo, maria.perez</p></div>")
            .Append($"<div><label for=\"correo\">Correo electrónico</label><input id=\"correo\" name=\"correo\" type=\"email\" autocomplete=\"off\" required maxlength=\"256\" value=\"{E(input.Email)}\"></div>")
            .Append("<div>").Append(Secret("clave", "clave", "Contraseña temporal", "new-password", hint: PasswordRule)).Append(ShowPasswords).Append("</div>")
            .Append("<div><label for=\"perfil\">Perfil</label><select id=\"perfil\" name=\"perfil\" aria-describedby=\"perfil-ayuda\">");
        foreach (var role in new[] { InventoryPolicies.Viewer, InventoryPolicies.Operator, InventoryPolicies.Administrator })
            html.Append($"<option{(role == input.Role ? " selected" : "")}>{role}</option>");
        html.Append("</select><p class=\"hint\" id=\"perfil-ayuda\">Consulta solo lee. Sistemas registra y edita el inventario. Administrador además maneja estas cuentas.</p></div></div><button class=\"create\" type=\"submit\">Crear cuenta</button></form></section>");
        return Page("Cuentas", html.ToString(), wide: true);
    }
}
