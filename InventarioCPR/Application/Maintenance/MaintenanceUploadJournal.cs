using InventarioCPR.Infrastructure.Persistence;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace InventarioCPR.Application.Maintenance;

/// <param name="Grace">How long an unfinished upload is left alone, so a retry or a slow answer is never disturbed.</param>
public sealed record MaintenanceUploadOptions(TimeSpan Grace, TimeSpan Interval, TimeSpan FirstPass)
{
    public static readonly MaintenanceUploadOptions Default = new(TimeSpan.FromHours(24), TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(1));
}

/// <summary>
/// Notes each evidence file before sending it and removes the ones that never became evidence, also after a restart.
/// Sending → Confirmed (in the transaction that saves the evidence) or Sending → Removing → Removed. PostgreSQL lets only one of the
/// two happen for a key, and a key whose removal started is never used again: a confirmed file cannot be removed.
/// </summary>
public sealed class MaintenanceUploadJournal(IDbContextFactory<InventoryDbContext> contexts, IMaintenanceFileStorage storage, TimeProvider time,
    MaintenanceUploadOptions options, ILogger<MaintenanceUploadJournal>? logger = null)
{
    public static async Task LockRequestAsync(InventoryDbContext db, Guid request, CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({"maintenance-file:" + request}, 0))", ct);

    /// <summary>Commits the note on its own. A retry recovers the key of an unfinished upload; otherwise it gets a new one.</summary>
    public async Task<MaintenanceUpload> OpenAsync(Guid maintenanceId, Guid requestId, string kind, string format, CancellationToken ct)
    {
        await using var db = await contexts.CreateDbContextAsync(ct);
        var now = time.GetUtcNow();
        var earlier = await db.MaintenanceUploads.AsNoTracking().Where(x => x.RequestId == requestId).ToListAsync(ct);
        foreach (var row in earlier.Where(x => x.State == MaintenanceUploadState.Sending && x.MaintenanceId == maintenanceId && x.Kind == kind && x.Format == format))
            if (await db.MaintenanceUploads.Where(x => x.Id == row.Id && x.State == MaintenanceUploadState.Sending)
                    .ExecuteUpdateAsync(x => x.SetProperty(p => p.StartedAtUtc, now), ct) == 1) return row;
        var upload = new MaintenanceUpload
        {
            Id = Guid.NewGuid(), RequestId = requestId, MaintenanceId = maintenanceId, Kind = kind, Format = format, StartedAtUtc = now,
            StorageId = $"{MaintenanceAttachmentService.StoragePrefix}{maintenanceId:N}/{requestId:N}" + (earlier.Count == 0 ? "" : "-" + (earlier.Count + 1))
        };
        db.MaintenanceUploads.Add(upload);
        await db.SaveChangesAsync(ct);
        return upload;
    }

    public static async Task<bool> ConfirmAsync(InventoryDbContext db, Guid upload, DateTimeOffset now, CancellationToken ct) =>
        await db.MaintenanceUploads.Where(x => x.Id == upload && x.State == MaintenanceUploadState.Sending)
            .ExecuteUpdateAsync(x => x.SetProperty(p => p.State, MaintenanceUploadState.Confirmed).SetProperty(p => p.ResolvedAtUtc, now), ct) == 1;

    /// <summary>
    /// Removes a file that did not become evidence. If the database or the storage cannot answer, the note stays and the periodic pass retries.
    /// </summary>
    /// <param name="settled">False when the storage never answered: the file might still arrive, so it is removed again later.</param>
    public async Task<bool> DiscardAsync(MaintenanceUpload upload, bool settled, DateTimeOffset? startedBefore = null)
    {
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await using var db = await contexts.CreateDbContextAsync(limit.Token);
            var now = time.GetUtcNow();
            await using (var tx = await db.Database.BeginTransactionAsync(limit.Token))
            {
                await LockRequestAsync(db, upload.RequestId, limit.Token); // Waits for a repeated send of the same file.
                // Committed before touching the storage. From here no evidence can use this key, even if this server stops now.
                // Also after «Removed»: an upload that was asleep for hours may have stored its file later.
                var candidates = db.MaintenanceUploads.Where(x => x.Id == upload.Id && x.State != MaintenanceUploadState.Confirmed
                        && !db.MaintenanceAttachments.Any(a => a.StorageId == x.StorageId));
                // A retry may have renewed the note while the sweep waited for the request lock.
                if (startedBefore is { } cutoff) candidates = candidates.Where(x => x.StartedAtUtc < cutoff);
                var mine = await candidates
                    .ExecuteUpdateAsync(x => x.SetProperty(p => p.State, MaintenanceUploadState.Removing).SetProperty(p => p.ResolvedAtUtc, (DateTimeOffset?)null)
                        .SetProperty(p => p.LastAttemptAtUtc, now).SetProperty(p => p.Attempts, p => p.Attempts + 1), limit.Token);
                await tx.CommitAsync(limit.Token);
                if (mine == 0) return false;
            }
            await storage.DeleteAsync(upload.StorageId, upload.Kind, upload.Format, limit.Token);
            if (settled)
                await db.MaintenanceUploads.Where(x => x.Id == upload.Id && x.State == MaintenanceUploadState.Removing)
                    .ExecuteUpdateAsync(x => x.SetProperty(p => p.State, MaintenanceUploadState.Removed).SetProperty(p => p.ResolvedAtUtc, now), limit.Token);
            return settled;
        }
        catch (Exception ex)
        {
            logger?.LogWarning("Archivo de evidencia sin confirmar pendiente de retirar: {StorageId} ({ErrorType}).", upload.StorageId, ex.GetType().Name);
            return false;
        }
    }

    /// <summary>One periodic pass. Returns how many files it finished removing.</summary>
    public async Task<int> SweepAsync(CancellationToken ct = default)
    {
        var limit = time.GetUtcNow() - options.Grace;
        List<MaintenanceUpload> open;
        await using (var db = await contexts.CreateDbContextAsync(ct))
            open = await db.MaintenanceUploads.AsNoTracking()
                .Where(x => (x.State == MaintenanceUploadState.Removing || x.State == MaintenanceUploadState.Sending) && x.StartedAtUtc < limit)
                .OrderBy(x => x.Attempts).ThenBy(x => x.StartedAtUtc).Take(50).ToListAsync(ct); // One that keeps failing never blocks the others.
        var removed = 0;
        foreach (var upload in open)
        {
            ct.ThrowIfCancellationRequested();
            if (await DiscardAsync(upload, settled: true, startedBefore: limit)) removed++;
        }
        if (removed > 0) logger?.LogInformation("Archivos de evidencia sin confirmar retirados: {Count}.", removed);
        return removed;
    }
}

/// <summary>Runs the pass after each start and then periodically. It stays idle while writing or evidence are switched off.</summary>
public sealed class MaintenanceUploadSweeper(IServiceScopeFactory scopes, IConfiguration configuration, MaintenanceUploadOptions options,
    ILogger<MaintenanceUploadSweeper> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            for (var wait = options.FirstPass; ; wait = options.Interval)
            {
                await Task.Delay(wait, stoppingToken);
                if (!MaintenanceService.CanWrite(configuration) || !MaintenanceAttachmentService.IsEnabled(configuration)) continue;
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<MaintenanceUploadJournal>().SweepAsync(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning("La revisión de evidencias sin confirmar se repetirá más tarde ({ErrorType}).", ex.GetType().Name);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
