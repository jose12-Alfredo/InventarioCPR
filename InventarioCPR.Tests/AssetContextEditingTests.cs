using System.Text.Json;
using InventarioCPR.Application.Assignments;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class AssetContextEditingTests
{
    private static async Task<(Guid Site, Guid Location)> Place(AssignmentTests.Fixture f, string name)
    {
        var site = Guid.NewGuid(); var location = Guid.NewGuid();
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(), site, DirectoryKind.Site, name + " sede", true, 0));
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(), location, DirectoryKind.Location, name + " ubicación", true, 0, site));
        return (site, location);
    }
    private static async Task<AssetLocationChange> Move(AssignmentTests.Fixture f, (Guid Site, Guid Location) place)
    {
        var summary = (await f.Service.SummaryAsync(f.Equipment))!;
        var location = await f.Service.LocationStateAsync(f.Equipment);
        return new(Guid.NewGuid(), f.Equipment, summary.Revision, location.ObservationId, place.Site, place.Location, "Traslado ficticio local");
    }

    [AssignmentLocalFact]
    public async Task NoOpClassificationAndSamePersonTransferDoNotCreateMovements()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        await f.Service.ExecuteAsync(f.Command(CustodyAction.Assign, f.A));
        var before = (await f.Service.SummaryAsync(f.Equipment))!;
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ClassifyAsync(new(Guid.NewGuid(), f.Equipment, before.Revision, before.OwnerCompanyId, before.UsingCompanyId, before.OwnerAreaId, null)));
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.TransferToAnotherWorkerAsync(f.Command(CustodyAction.Transfer, f.A, before) with { Kind = CustodyKind.SharedOffice, SharedLocationId = f.Office }));
        var company = await f.Company("No aplicada");
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ExecuteWithClassificationAsync(
            f.Command(CustodyAction.Transfer, f.A, before) with { Kind = CustodyKind.SharedOffice, SharedLocationId = f.Office },
            new(Guid.NewGuid(), f.Equipment, before.Revision, company, null, f.AreaB, null)));
        var after = (await f.Service.SummaryAsync(f.Equipment))!;
        Assert.Equal(before.CustodyId, after.CustodyId);
        Assert.Equal(before.Revision, after.Revision);
        Assert.Equal(before.OwnerCompanyId, after.OwnerCompanyId);
        Assert.Equal(before.OwnerAreaId, after.OwnerAreaId);
        Assert.Single(after.Operations);
    }

    [AssignmentLocalFact]
    public async Task OccupiedAssetLocationAndClassificationChangesPreserveCustodyEvidenceAndConditions()
    {
        await using var f = await AssignmentTests.Fixture.Create();
        var a = await Place(f, "Anterior"); var b = await Place(f, "Nueva");
        await f.Service.ChangeLocationAsync(await Move(f, a));
        var before = (await f.Service.SummaryAsync(f.Equipment))!;
        await f.Service.ExecuteAsync(f.Command(CustodyAction.Assign, f.A, before));
        before = (await f.Service.SummaryAsync(f.Equipment))!;
        using (var db = f.Db()) { db.PhotoEvidence.Add(new PhotoEvidence(f.Equipment, "test-local-existing-photo", "General", DateTimeOffset.UtcNow)); db.DataMarkers.AddRange(new EquipmentDataMarker{Id=Guid.NewGuid(),EquipmentId=f.Equipment,FieldKey="location",Availability=DataAvailability.PendingVerification},new EquipmentDataMarker{Id=Guid.NewGuid(),EquipmentId=f.Equipment,FieldKey="verification",Availability=DataAvailability.PendingVerification}); await db.SaveChangesAsync(); }
        string custody; Guid inspection; Guid photo;
        using (var db = f.Db()) { custody = JsonSerializer.Serialize(await db.Custodies.SingleAsync()); inspection = (await db.Inspections.SingleAsync()).Id; photo = (await db.PhotoEvidence.SingleAsync()).Id; }
        await f.Service.ChangeLocationAsync(await Move(f, b));
        var owner = await f.Company("Nueva propietaria ficticia"); var user = await f.Company("Nueva usuaria ficticia");
        var afterMove = (await f.Service.SummaryAsync(f.Equipment))!;
        var areaChange = await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ClassifyAsync(new(Guid.NewGuid(), f.Equipment, afterMove.Revision, owner, user, f.AreaB, null)));
        Assert.Equal("area", areaChange.Field); // While occupied the area comes from the custodian.
        await f.Service.ClassifyAsync(new(Guid.NewGuid(), f.Equipment, afterMove.Revision, owner, user, afterMove.OwnerAreaId, null));
        var after = (await f.Service.SummaryAsync(f.Equipment))!;
        Assert.Equal(f.AreaA, after.AreaId);
        Assert.Equal(before.CustodyId, after.CustodyId); Assert.Equal(before.WorkerId, after.WorkerId); Assert.Equal(before.AssignedAtUtc, after.AssignedAtUtc);
        Assert.Equal(EquipmentAvailability.Occupied, after.Availability); Assert.Equal(owner, after.OwnerCompanyId); Assert.Equal(user, after.UsingCompanyId);
        Assert.Equal("Nueva sede", (await f.Service.LocationStateAsync(f.Equipment)).Site);
        Assert.Equal("Nueva ubicación", (await f.Inventory.GetAsync(f.Equipment))!.Input.Location);
        using (var db = f.Db()) { Assert.Equal(custody, JsonSerializer.Serialize(await db.Custodies.SingleAsync())); Assert.Equal(inspection, (await db.Inspections.SingleAsync()).Id); Assert.Equal(photo, (await db.PhotoEvidence.SingleAsync()).Id); Assert.Equal(2, await db.LocationObservations.CountAsync()); Assert.Equal("verification",(await db.DataMarkers.SingleAsync()).FieldKey); }
    }

    [AssignmentLocalFact]
    public async Task CatalogRenamesAndLocationParentCorrectionsDoNotRewriteHistoricalLabelsOrCustody()
    {
        await using var f = await AssignmentTests.Fixture.Create(); var a = await Place(f, "Original"); var b = await Place(f, "Otra");
        await f.Service.ChangeLocationAsync(await Move(f, a));
        var s = (await f.Service.SummaryAsync(f.Equipment))!; await f.Service.ExecuteAsync(f.Command(CustodyAction.Assign, f.A, s));
        var worker = (await f.Service.GetDirectoryEntryAsync(DirectoryKind.Worker, f.A))!;
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(), f.A, DirectoryKind.Worker, "Nombre actual corregido", true, worker.Revision, f.AreaB, CanReceiveEquipment: true));
        var site = (await f.Service.GetDirectoryEntryAsync(DirectoryKind.Site, a.Site))!;
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(), a.Site, DirectoryKind.Site, "Sede corregida", true, site.Revision));
        var loc = (await f.Service.GetDirectoryEntryAsync(DirectoryKind.Location, a.Location))!;
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(), a.Location, DirectoryKind.Location, "Ubicación corregida", true, loc.Revision, b.Site));
        var state = await f.Service.LocationStateAsync(f.Equipment);
        Assert.Equal("Otra sede", state.Site); Assert.Equal("Ubicación corregida", state.Location);
        Assert.Equal("Original sede", state.History.Single().Site); Assert.Equal("Original ubicación", state.History.Single().Location);
        s = (await f.Service.SummaryAsync(f.Equipment))!;
        Assert.Equal("Nombre actual corregido", s.Worker); Assert.Equal("Trabajador ficticio A", s.History.Single().Worker); Assert.Equal("Área ficticia A", s.History.Single().WorkerArea);
        using var db = f.Db(); Assert.Single(await db.Custodies.ToListAsync()); Assert.Single(await db.LocationObservations.ToListAsync());
    }

    [AssignmentLocalFact]
    public async Task LocationRetriesAreIdempotentAndWrongSiteOrStaleObservationRollBack()
    {
        await using var f = await AssignmentTests.Fixture.Create(); var a = await Place(f, "Primera"); var b = await Place(f, "Segunda");
        var command = await Move(f, a); var result = await f.Service.ChangeLocationAsync(command);
        Assert.Equal(result.OperationId, (await f.Service.ChangeLocationAsync(command)).OperationId);
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ChangeLocationAsync(command with { Note = "Solicitud distinta" }));
        var invalid = (await Move(f, b)) with { SiteId = a.Site };
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ChangeLocationAsync(invalid));
        var stale = await Move(f, b);
        // Simulate the existing general editor adding an observation without an operational revision change.
        using (var db = f.Db()) { db.LocationObservations.Add(new() { Id = Guid.NewGuid(), EquipmentId = f.Equipment, LocationId = b.Location, ObservedAtUtc = DateTimeOffset.UtcNow }); await db.SaveChangesAsync(); }
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ChangeLocationAsync(stale));
        Assert.Equal(result.OperationId, (await f.Service.ChangeLocationAsync(command)).OperationId);
        using var check = f.Db(); Assert.Equal(2, await check.LocationObservations.CountAsync()); Assert.Single(await check.Operations.Where(o => o.Action == "Location").ToListAsync());
    }

    [AssignmentLocalFact]
    public async Task UnauthorizedDraftAndInactiveLocationWritesAreRejected()
    {
        await using var f = await AssignmentTests.Fixture.Create(); var a = await Place(f, "Destino"); var command = await Move(f, a);
        f.Access.Write = false; await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.ChangeLocationAsync(command)); f.Access.Write = true;
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ChangeLocationAsync(command with { EquipmentId = f.Draft }));
        var entry = (await f.Service.GetDirectoryEntryAsync(DirectoryKind.Location, a.Location))!;
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(), a.Location, DirectoryKind.Location, entry.Name, false, entry.Revision, a.Site));
        await Assert.ThrowsAsync<InventoryValidationException>(() => f.Service.ChangeLocationAsync(command));
        using var db = f.Db(); Assert.Empty(await db.LocationObservations.ToListAsync()); Assert.Equal(0, (await db.Equipment.SingleAsync(e => e.Id == f.Equipment)).OperationsRevision);
    }

    [AssignmentLocalFact]
    public async Task AuditFailureRollsBackLocationAndRevisionThenRetryAddsOneMovement()
    {
        await using var f = await AssignmentTests.Fixture.Create(); var a = await Place(f, "Destino"); var command = await Move(f, a);
        using (var db = f.Db()) await db.Database.ExecuteSqlRawAsync("CREATE FUNCTION fail_asset_location_test() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN IF NEW.\"Action\"='Location' THEN RAISE EXCEPTION 'Controlled local location audit failure'; END IF; RETURN NEW; END $$; CREATE TRIGGER fail_asset_location_test BEFORE INSERT ON equipment_operations FOR EACH ROW EXECUTE FUNCTION fail_asset_location_test();");
        await Assert.ThrowsAsync<DbUpdateException>(() => f.Service.ChangeLocationAsync(command));
        using (var db = f.Db()) { Assert.Empty(await db.LocationObservations.ToListAsync()); Assert.Equal(0, (await db.Equipment.SingleAsync(e => e.Id == f.Equipment)).OperationsRevision); await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail_asset_location_test ON equipment_operations; DROP FUNCTION fail_asset_location_test();"); }
        await f.Service.ChangeLocationAsync(command); await f.Service.ChangeLocationAsync(command);
        using var check = f.Db(); Assert.Single(await check.LocationObservations.ToListAsync()); Assert.Single(await check.Operations.Where(o => o.Action == "Location").ToListAsync());
    }
}
