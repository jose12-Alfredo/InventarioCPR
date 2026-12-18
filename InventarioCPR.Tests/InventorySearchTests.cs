using InventarioCPR.Application.Inventory;
using InventarioCPR.Infrastructure.Persistence.Models;
using Xunit;

namespace InventarioCPR.Tests;

public class InventorySearchTests
{
    [Fact]
    public void FilterCompatibilityRequiresStableIdentityKindUnitsAndOptions()
    {
        var field = new InventoryField("field:a","lib:1","Memoria",TechnicalValueKind.Number,"GB",0,32,[]);
        Assert.True(field.Compatible(field with { Label="RAM", Key="field:b" }));
        Assert.False(field.Compatible(field with { Identity="lib:2" }));
        Assert.False(field.Compatible(field with { Kind=TechnicalValueKind.Integer }));
        Assert.False(field.Compatible(field with { Unit="MB" }));
        Assert.False(field.Compatible(field with { Options=[new("a","8 GB")] }));
    }

    [CategoryLocalFact]
    public async Task SearchJoinsCurrentFieldsBeforePagingAndCountsHiddenMatches()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var c = await f.Category("EQUIP", "Informática");
        await f.Service.SaveFieldAsync(new(Guid.NewGuid(), c, 1, "memory", "Memoria RAM", TechnicalValueKind.Integer, Unit: "GB"));
        await f.Field(c, "color", TechnicalValueKind.Select);
        var item = await f.Input(c);
        item.Name = "Equipo de Ana Pérez";
        item.Code = "ZET-01";
        item.Serial = "008XK92L3";
        item.Characteristics = [new(){Key="memory",Value="16"}, new(){Key="color",Options=["a"]}];
        var id = await f.Final(item);
        var other = await f.Input(c);
        other.Serial = "016";
        other.Name = "Ana 008XK92L3";
        other.Characteristics = [new(){Key="memory",Value="8"}];
        await f.Final(other);
        using(var db = f.Db())
        {
            for (int i=0;i<26;i++) db.Equipment.Add(new Equipment { Id=Guid.NewGuid(), Name="Activo", Code=$"AAA-{i:D2}",
                CategoryId=c, RequiresRegistrationPhoto=false, RegistrationState=EquipmentRegistrationState.Definitive });
            await db.SaveChangesAsync();
        }
        Assert.DoesNotContain((await f.Inventory.ListAsync()).Rows, r=>r.Id==id);
        foreach (var term in new[]{"Ana 16 GB","16GB Perez","PÉREZ","RAM 16","16 ram","opcion A"})
        {
            var row = Assert.Single((await f.Inventory.ListAsync(term)).Rows);
            Assert.Equal(id,row.Id);
            Assert.NotNull(row.Match);
        }
        Assert.Equal(id,(await f.Inventory.ListAsync("008XK92L3")).Rows.First().Id);
        Assert.True(await f.Inventory.SerialExistsAsync("008xk92l3", null));
        Assert.False(await f.Inventory.SerialExistsAsync("008XK92L3", id));
        var hidden = await f.Inventory.ListAsync("perez",Guid.NewGuid().ToString());
        Assert.Equal(1,hidden.Hidden);
        Assert.Empty(hidden.Rows);
        Assert.Equal(id,Assert.Single((await f.Inventory.ListAsync(criteria:[new("field:memory","12",true,true),new("field:color","a",Choice:true)])).Rows).Id);
        Assert.Empty((await f.Inventory.ListAsync(criteria:[new("field:memory","12",Numeric:true)])).Rows);
    }

    [CategoryLocalFact]
    public async Task RamAndNumberRequireAMatchingCharacteristicEvenWithoutRamData()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var item = await f.Input(await f.Category("CAB", "Cables"));
        item.Name = "Cable RAM";
        item.Serial = "016";
        await f.Final(item);
        Assert.Single((await f.Inventory.ListAsync("RAM")).Rows);
        Assert.Empty((await f.Inventory.ListAsync("RAM 16")).Rows);
    }

    [CategoryLocalFact]
    public async Task GeneralSerialSurvivesDraftAndFinalizationWithoutSpecificDefinition()
    {
        await using var f = await DynamicCategoryTests.Fixture.Create();
        var item = await f.Input(await f.Category("CAB","Cables"));
        item.Serial = "000abc";
        item.ExplicitSpecificWrites = true;
        var id = await f.Draft(item);
        Assert.Equal("000abc",Assert.Single((await f.Inventory.ListAsync("000abc",draftsOnly:true)).Rows).Serial);
        await f.Photo(id);
        await f.Inventory.FinalizeRegistrationAsync(id,1);
        var edit = (await f.Inventory.GetAsync(id))!.Input;
        Assert.Equal("000abc",edit.Serial);
        edit.Serial = null;
        edit.SerialStatus = "illegible";
        edit.SpecificWrites = ["Serial"];
        await f.Inventory.SaveAsync(edit,id);
        Assert.Equal("illegible",(await f.Inventory.GetAsync(id))!.Input.SerialStatus);
        Assert.Equal(id,Assert.Single((await f.Inventory.ListAsync(criteria:[new("serialState","Ilegible")])).Rows).Id);
    }
}
