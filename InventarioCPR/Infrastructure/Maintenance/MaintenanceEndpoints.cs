using InventarioCPR.Application.Maintenance;
using InventarioCPR.Application.Photos;
using InventarioCPR.Application.Security;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Features;

namespace InventarioCPR.Infrastructure.Maintenance;

/// <summary>Upload and download of maintenance evidence. Same protections as the photo endpoints: roles, antiforgery, limits, no cache.</summary>
public static class MaintenanceEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/maintenance/{maintenance:guid}/attachments").RequireAuthorization(InventoryPolicies.Read);
        group.AddEndpointFilter(async (invocation, next) =>
        {
            var context = invocation.HttpContext;
            context.Response.Headers.CacheControl = "private, no-store, max-age=0";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            try
            {
                if (!HttpMethods.IsGet(context.Request.Method))
                {
                    var limit = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
                    if (limit is { IsReadOnly: false }) limit.MaxRequestBodySize = MaintenanceAttachmentService.MaxBytes;
                    await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
                }
                return await next(invocation);
            }
            catch (PhotoException ex) { return Results.Json(new { error = ex.Message }, statusCode: ex.Status); }
            catch (AntiforgeryValidationException) { return Results.Json(new { error = "La sesión cambió. Recargue antes de continuar." }, statusCode: 400); }
            catch (BadHttpRequestException) { return Results.Json(new { error = "El archivo supera el límite de 10 MB." }, statusCode: 413); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { return Results.StatusCode(499); }
            catch (Exception ex)
            {
                app.Logger.LogWarning("Evidencia de mantenimiento no confirmada ({ErrorType}).", ex.GetType().Name);
                return Results.Json(new { error = "No se confirmó la evidencia. Reintente el mismo archivo; no se sobrescribirá nada." }, statusCode: 503);
            }
        });

        group.MapGet("/token", (HttpContext context, IAntiforgery antiforgery) =>
            Results.Json(new { token = antiforgery.GetAndStoreTokens(context).RequestToken }));
        group.MapPost("", async (Guid maintenance, Guid request, string stage, string name, HttpContext context, MaintenanceAttachmentService service) =>
        {
            if (!Enum.TryParse<MaintenanceAttachmentStage>(stage, false, out var parsed)) throw new PhotoException("Tipo de evidencia inválido.", 400);
            if (context.Request.ContentLength is > MaintenanceAttachmentService.MaxBytes) throw new PhotoException("El archivo supera el límite de 10 MB.", 413);
            var note = context.Request.Headers["X-Evidence-Note"].ToString();
            note = string.IsNullOrEmpty(note) ? null : Uri.UnescapeDataString(note);
            return Results.Json(await service.UploadAsync(context.User, maintenance, request, parsed, name, note, context.Request.Body, context.RequestAborted));
        }).RequireAuthorization(InventoryPolicies.Write).RequireRateLimiting("photo-writes");
        group.MapGet("/{attachment:guid}/content", async (Guid maintenance, Guid attachment, string? size, HttpContext context, MaintenanceAttachmentService service) =>
        {
            if (size is not (null or "thumb")) throw new PhotoException("Tamaño no permitido.", 400);
            var file = await service.ReadAsync(context.User, maintenance, attachment, size == "thumb", context.RequestAborted);
            if (file.ContentType == "application/pdf")
            {
                // A PDF opens in the browser viewer, isolated from the application's origin.
                context.Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'; object-src 'self'";
                var encoded = Uri.EscapeDataString(file.FileName);
                context.Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{encoded}";
            }
            return Results.Bytes(file.Bytes, file.ContentType);
        }).RequireRateLimiting("photo-downloads");
    }
}
