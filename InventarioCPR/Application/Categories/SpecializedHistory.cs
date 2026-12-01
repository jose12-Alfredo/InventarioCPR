using Microsoft.EntityFrameworkCore;
namespace InventarioCPR.Application.Categories;

public sealed partial class CategoryService
{
    public async Task<IReadOnlyList<string>> SpecializedHistoryAsync(Guid equipment,CancellationToken ct=default)
    {
        await access.EnsureReadAsync();await using var db=await contexts.CreateDbContextAsync(ct);
        var versions=await db.TechnicalConfigurations.AsNoTracking().Include(t=>t.RamModules).Include(t=>t.StorageUnits).Include(t=>t.AttributeValues).ThenInclude(v=>v.Definition).Where(t=>t.EquipmentId==equipment).OrderByDescending(t=>t.Revision).ToListAsync(ct);
        var lines=new List<string>();foreach(var t in versions){lines.Add($"Revisión técnica {t.Revision} · {t.EffectiveFromUtc:yyyy-MM-dd HH:mm} UTC · Procesador: {t.ProcessorManufacturer} {t.ProcessorModel} {t.ProcessorDesignation} · RAM: {t.TotalRamGb} GB · SO: {t.OperatingSystem}");
            lines.AddRange(t.RamModules.OrderBy(r=>r.Slot).Select(r=>$"Módulo · posición {r.Slot} · {r.CapacityGb} GB · {r.Technology} · serie {r.SerialNumber}"));
            lines.AddRange(t.StorageUnits.OrderBy(s=>s.Position).Select(s=>$"Disco · posición {s.Position} · {s.Capacity} {s.CapacityUnit} · {s.Technology} / {s.Interface} · serie {s.SerialNumber}"));
            lines.AddRange(t.AttributeValues.Select(v=>$"Dato técnico histórico · {v.Definition.Label}: {v.TextValue??v.NumberValue?.ToString()??v.BooleanValue?.ToString()} {v.Definition.Unit}"));}
        return lines;
    }
}
