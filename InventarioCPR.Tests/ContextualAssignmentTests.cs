using InventarioCPR.Application.Assignments;
using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace InventarioCPR.Tests;

public sealed class ContextualAssignmentTests
{
    private static CustodyCommand Ordinary(AssignmentTests.Fixture f,CustodyAction action,Guid? worker,AssignmentSummary? summary=null)=>
        new(Guid.NewGuid(),f.Equipment,summary?.Revision??0,summary?.CustodyId,action,worker,CustodyKind.Individual,null,DateTimeOffset.UtcNow);
    private static AssetClassification Classification(CustodyCommand c,Guid? owner,Guid? user=null,Guid? area=null)=>new(c.RequestId,c.EquipmentId,c.ExpectedRevision,owner,user,area,null);

    [AssignmentLocalFact]
    public async Task NamedWorkerWithoutOrganizationCanReceiveAndAreaCanExistWithoutDepartment()
    {
        await using var f=await AssignmentTests.Fixture.Create();var person=Guid.NewGuid();var area=Guid.NewGuid();
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),person,DirectoryKind.Worker,"Persona sin organización",true,0,CanReceiveEquipment:true));
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),area,DirectoryKind.Area,"Área sin departamento",true,0));
        Assert.Contains(await f.Service.OptionsAsync(DirectoryKind.Worker),p=>p.Id==person);Assert.Contains(await f.Service.OptionsAsync(DirectoryKind.Area),p=>p.Id==area);
        var company=await f.Company("Empresa de entrega");var rejected=Ordinary(f,CustodyAction.Assign,person);
        var areaError=await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.ExecuteWithClassificationAsync(rejected,Classification(rejected,company,company,area)));Assert.Equal("area",areaError.Field);
        var command=Ordinary(f,CustodyAction.Assign,person);
        await f.Service.ExecuteWithClassificationAsync(command,Classification(command,company,company));
        var summary=(await f.Service.SummaryAsync(f.Equipment))!;Assert.Equal(company,summary.OwnerCompanyId);Assert.Equal(company,summary.UsingCompanyId);Assert.Equal(person,summary.WorkerId);Assert.Equal(1,summary.Revision);
        using var db=f.Db();var stored=await db.Custodies.SingleAsync();Assert.Null(stored.WorkerAreaId);Assert.Null(stored.WorkerAreaName);Assert.Null(stored.WorkerDepartmentName);Assert.Empty(await db.Inspections.ToListAsync());Assert.Single(await db.Operations.Where(o=>o.EquipmentId==f.Equipment).ToListAsync());
        Assert.Null(stored.OwnerAreaName);Assert.Null(summary.Area); // A person without area holds the asset as «Sin área».
    }

    [AssignmentLocalFact]
    public async Task CompletingOrganizationAndRenamingLaterDoesNotRewriteCustodySnapshots()
    {
        await using var f=await AssignmentTests.Fixture.Create();var person=Guid.NewGuid();var area=Guid.NewGuid();var department=Guid.NewGuid();
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),person,DirectoryKind.Worker,"Nombre original",true,0,CanReceiveEquipment:true));await f.Service.ExecuteAsync(Ordinary(f,CustodyAction.Assign,person));var before=(await f.Service.SummaryAsync(f.Equipment))!;
        await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),area,DirectoryKind.Area,"Área posterior",true,0));await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),department,DirectoryKind.Department,"Departamento posterior",true,0));
        var worker=(await f.Service.GetDirectoryEntryAsync(DirectoryKind.Worker,person))!;await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),person,DirectoryKind.Worker,"Nombre actualizado",true,worker.Revision,area,CanReceiveEquipment:true));
        var areaEntry=(await f.Service.GetDirectoryEntryAsync(DirectoryKind.Area,area))!;await f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),area,DirectoryKind.Area,areaEntry.Name,true,areaEntry.Revision,department));
        var after=(await f.Service.SummaryAsync(f.Equipment))!;Assert.Equal(before.CustodyId,after.CustodyId);Assert.Equal(before.Revision,after.Revision);Assert.Equal("Área posterior",after.WorkerArea);Assert.Equal("Área posterior",after.Area);Assert.Equal("Nombre original",after.History.Single().Worker);Assert.Null(after.History.Single().WorkerArea);Assert.Null(after.History.Single().Department);
    }

    [AssignmentLocalFact]
    public async Task CombinedOperationRollsBackClassificationAndCustodyOnAuditFailure()
    {
        await using var f=await AssignmentTests.Fixture.Create();var company=await f.Company("Empresa explícitamente creada");
        using(var db=f.Db())await db.Database.ExecuteSqlRawAsync("CREATE FUNCTION fail_contextual_test_audit() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Controlled local audit failure'; END $$; CREATE TRIGGER fail_contextual_test_audit BEFORE INSERT ON equipment_operations FOR EACH ROW EXECUTE FUNCTION fail_contextual_test_audit();");
        var cmd=Ordinary(f,CustodyAction.Assign,f.A);await Assert.ThrowsAsync<DbUpdateException>(()=>f.Service.ExecuteWithClassificationAsync(cmd,Classification(cmd,company,company)));
        using(var db=f.Db()){var e=await db.Equipment.SingleAsync(e=>e.Id==f.Equipment);Assert.Null(e.OwnerCompanyId);Assert.Null(e.UsingCompanyId);Assert.Null(e.OwnerAreaId);Assert.Equal(0,e.OperationsRevision);Assert.Empty(await db.Custodies.ToListAsync());Assert.Empty(await db.Inspections.ToListAsync());Assert.Single(await db.Companies.ToListAsync());}
        using(var db=f.Db())await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail_contextual_test_audit ON equipment_operations; DROP FUNCTION fail_contextual_test_audit();");
        var result=await f.Service.ExecuteWithClassificationAsync(cmd,Classification(cmd,company,company));var retry=await f.Service.ExecuteWithClassificationAsync(cmd,Classification(cmd,company,company));Assert.Equal(result.OperationId,retry.OperationId);Assert.Equal(1,(await f.Service.SummaryAsync(f.Equipment))!.Revision);
    }

    [AssignmentLocalFact]
    public async Task ConcurrentCombinedAssignmentsHaveOneClassificationAndOneCustodian()
    {
        await using var f=await AssignmentTests.Fixture.Create();var a=await f.Company("Empresa A");var b=await f.Company("Empresa B");
        async Task<bool> Try(Guid worker,Guid company){var cmd=Ordinary(f,CustodyAction.Assign,worker);try{await f.Service.ExecuteWithClassificationAsync(cmd,Classification(cmd,company,company));return true;}catch(InventoryValidationException){return false;}}
        var attempts=await Task.WhenAll(Try(f.A,a),Try(f.B,b));Assert.Single(attempts,x=>x);var summary=(await f.Service.SummaryAsync(f.Equipment))!;Assert.Equal(summary.WorkerId==f.A?a:b,summary.OwnerCompanyId);Assert.Equal(summary.OwnerCompanyId,summary.UsingCompanyId);using var db=f.Db();Assert.Equal(1,await db.Custodies.CountAsync(c=>c.EndedAtUtc==null));Assert.Single(summary.Operations);
    }

    [AssignmentLocalFact]
    public async Task DifferentCompaniesAndFailedTransferPreserveOriginalClassificationAndCustody()
    {
        await using var f=await AssignmentTests.Fixture.Create();var owner=await f.Company("Propietaria");var user=await f.Company("Usuaria");var other=await f.Company("Otra empresa");var cmd=Ordinary(f,CustodyAction.Assign,f.A);await f.Service.ExecuteWithClassificationAsync(cmd,Classification(cmd,owner,user));var before=(await f.Service.SummaryAsync(f.Equipment))!;
        var invalid=Ordinary(f,CustodyAction.Transfer,Guid.NewGuid(),before);await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.ExecuteWithClassificationAsync(invalid,Classification(invalid,other,other)));var after=(await f.Service.SummaryAsync(f.Equipment))!;Assert.Equal(before.CustodyId,after.CustodyId);Assert.Equal(owner,after.OwnerCompanyId);Assert.Equal(user,after.UsingCompanyId);Assert.Equal(before.Revision,after.Revision);
        var transfer=Ordinary(f,CustodyAction.Transfer,f.B,after);await f.Service.ExecuteWithClassificationAsync(transfer,Classification(transfer,owner,user));var moved=(await f.Service.SummaryAsync(f.Equipment))!;Assert.Equal(f.AreaB,moved.AreaId);Assert.Equal("Área ficticia B",moved.Area);
        var clearArea=Ordinary(f,CustodyAction.Transfer,f.A,moved);await f.Service.ExecuteWithClassificationAsync(clearArea,Classification(clearArea,owner,user));moved=(await f.Service.SummaryAsync(f.Equipment))!;Assert.Equal("Área ficticia A",moved.Area);using(var check=f.Db()){Assert.Null((await check.Custodies.SingleAsync(c=>c.EndedAtUtc==null)).OwnerAreaName);}
        await f.Service.ExecuteAsync(Ordinary(f,CustodyAction.Return,null,moved));var returned=(await f.Service.SummaryAsync(f.Equipment))!;Assert.Null(returned.CustodyId);Assert.Null(returned.Area);Assert.Equal(owner,returned.OwnerCompanyId);Assert.Equal(user,returned.UsingCompanyId);Assert.Equal(3,returned.History.Count);using var db=f.Db();Assert.Empty(await db.Inspections.ToListAsync());
    }

    [AssignmentLocalFact]
    public async Task FormalInspectionIsExplicitCompleteAndNeverAttributedToIdentityOrCustodian()
    {
        await using var f=await AssignmentTests.Fixture.Create();var cmd=Ordinary(f,CustodyAction.Assign,f.A) with{RecordInspection=true};var missing=await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.ExecuteAsync(cmd));Assert.Equal("inspector",missing.Field);
        cmd=cmd with{ConditionInspectorId=f.B,DeliveryPhysicalCondition="Observada físicamente"};var incomplete=await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.ExecuteAsync(cmd));Assert.Equal("deliveryOperational",incomplete.Field);
        await f.Service.ExecuteAsync(cmd with{DeliveryOperationalCondition="Observada operativamente"});using var db=f.Db();var inspection=await db.Inspections.SingleAsync();Assert.Equal(f.B,inspection.InspectorId);Assert.NotEqual(f.Access.Actor.Id,inspection.InspectorId);Assert.Equal("Observada físicamente",inspection.PhysicalCondition);
    }

    [AssignmentLocalFact]
    public async Task DuplicateNamesRequireReviewAndUnauthorizedWritesRemainRejected()
    {
        await using var f=await AssignmentTests.Fixture.Create();var id=Guid.NewGuid();var edit=new DirectoryEdit(Guid.NewGuid(),id,DirectoryKind.Worker,"Persona homónima",true,0,CanReceiveEquipment:true);await f.Service.SaveDirectoryAsync(edit);
        Assert.Single(await f.Service.SimilarEntriesAsync(DirectoryKind.Worker," persona HOMÓNIMA "));
        var second=edit with{Id=Guid.NewGuid(),RequestId=Guid.NewGuid()};await Assert.ThrowsAsync<InventoryValidationException>(()=>f.Service.SaveDirectoryAsync(second));await f.Service.SaveDirectoryAsync(second with{ConfirmSimilarName=true});Assert.Equal(2,(await f.Service.SimilarEntriesAsync(DirectoryKind.Worker,edit.Name)).Count);
        f.Access.Write=false;var command=Ordinary(f,CustodyAction.Assign,id);await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>f.Service.ExecuteWithClassificationAsync(command,Classification(command,null)));await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>f.Service.SaveDirectoryAsync(new(Guid.NewGuid(),Guid.NewGuid(),DirectoryKind.Area,"No autorizada",true,0)));
    }

    [AssignmentLocalFact]
    public async Task ReviewedMigrationPreservesExistingRelationshipsAndAllowsNullOrganizationWithoutSeeds()
    {
        await using var f=await DynamicCategoryTests.Fixture.Create(false);using var db=f.Db();var migrator=db.GetService<IMigrator>();await migrator.MigrateAsync("20261201144321_SimplifiedInventoryExperience");var dep=Guid.NewGuid();var area=Guid.NewGuid();await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO departments (\"Id\",\"Name\") VALUES ({dep},'Departamento anterior')");await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO areas (\"Id\",\"Name\",\"DepartmentId\") VALUES ({area},'Área anterior',{dep})");
        var sql=File.ReadAllText(Path.Combine(Path.GetDirectoryName(Source())!,"..","InventarioCPR","Infrastructure","Persistence","Migrations","ContextualAssignments.review.sql"));Assert.Equal(migrator.GenerateScript("20261201144321_SimplifiedInventoryExperience","20261201210110_ContextualAssignments",MigrationsSqlGenerationOptions.Idempotent).Replace("\r\n","\n").Trim(),sql.Replace("\r\n","\n").Trim());await db.Database.OpenConnectionAsync();await using(var command=new NpgsqlCommand(sql,(NpgsqlConnection)db.Database.GetDbConnection())){await command.ExecuteNonQueryAsync();await command.ExecuteNonQueryAsync();}
        Assert.Equal(dep,(await db.Areas.SingleAsync(a=>a.Id==area)).DepartmentId);Assert.Single(await db.Departments.ToListAsync());Assert.Empty(await db.Custodies.ToListAsync());var assignment=new AssignmentService(f.Factory,f.Access,f.Config);await assignment.SaveDirectoryAsync(new(Guid.NewGuid(),Guid.NewGuid(),DirectoryKind.Area,"Nueva sin departamento",true,0));await Assert.ThrowsAsync<PostgresException>(()=>migrator.MigrateAsync("20261201144321_SimplifiedInventoryExperience"));Assert.False(db.Database.HasPendingModelChanges());
    }
    private static string Source([System.Runtime.CompilerServices.CallerFilePath]string path="")=>path;
}
