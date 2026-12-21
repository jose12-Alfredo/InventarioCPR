using System.Globalization;
using System.Text.Json;
using InventarioCPR.Application.Maintenance;
using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Application.Assignments;

/// <summary>Plain-language wording of the custody history: Bolivian dates, durations and audited operations.</summary>
public static class CustodyText
{
    // America/La_Paz, whatever the time zone of the server or the device.
    public static string At(DateTimeOffset at) =>
        MaintenanceSchedule.LocalTime(at).ToString("dd'/'MM'/'yyyy' a las 'HH':'mm", CultureInfo.InvariantCulture);
    public static string Short(DateTimeOffset at) => MaintenanceSchedule.FormatInstant(at);
    public static DateTime Local(DateTimeOffset at) => MaintenanceSchedule.LocalTime(at);

    /// <summary>Instant of a date and time typed in Bolivian wall-clock time.</summary>
    public static DateTimeOffset FromLocal(DateTime local)
    {
        var sameClock = new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Utc));
        return sameClock - (MaintenanceSchedule.LocalTime(sameClock) - sameClock.UtcDateTime);
    }

    /// <summary>Use the displayed minutes; only the compact summary omits a third unit.</summary>
    public static string Duration(DateTimeOffset from, DateTimeOffset to, bool full = false)
    {
        static long Minutes(DateTimeOffset at) => at.UtcTicks / TimeSpan.TicksPerMinute;
        var span = TimeSpan.FromMinutes(Math.Max(0, Minutes(to) - Minutes(from)));
        if (span < TimeSpan.FromMinutes(1)) return "Menos de 1 min";
        var parts = new List<string>(3);
        if (span.Days > 0) parts.Add(span.Days == 1 ? "1 día" : $"{span.Days} días");
        if (span.Hours > 0) parts.Add($"{span.Hours} h");
        if (span.Minutes > 0) parts.Add($"{span.Minutes} min");
        if (full && parts.Count == 3) return $"{parts[0]}, {parts[1]} y {parts[2]}";
        return string.Join(" y ", parts.Take(2));
    }

    public static string Kind(CustodyPeriod period) => period.Kind != CustodyKind.SharedOffice ? "Individual"
        : period.Office is null ? "Compartida en oficina"
        : $"Compartida en oficina: {period.Office}{(period.OfficeSite is null ? "" : $" · {period.OfficeSite}")}";

    /// <summary>Two people can share a name: without this, the asset would seem to go to the person who had it.</summary>
    public static string Recipient(CustodyPeriod period, string person) => person == period.Worker ? $"otra persona llamada {person}" : person;

    public static string Closing(CustodyPeriod period) => period.Closure switch
    {
        CustodyClosure.Return => "Devolución",
        CustodyClosure.Transfer when period.SamePerson => "Cambio en la asignación, con la misma persona",
        CustodyClosure.Transfer => period.TransferredTo is { } person ? $"Transferencia a {Recipient(period, person)}" : "Transferencia",
        _ => "Sin motivo registrado"
    };

    public static string Initials(string name)
    {
        var words = name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Where(x => char.IsLetterOrDigit(x[0])).ToArray();
        // «María de los Ángeles»: the particles in lower case are not initials.
        if (words.Where(x => !char.IsLower(x[0])).ToArray() is { Length: > 0 } proper) words = proper;
        if (words.Length == 0) return "?";
        var first = StringInfo.GetNextTextElement(words[0]);
        return (words.Length == 1 ? first : first + StringInfo.GetNextTextElement(words[1])).ToUpperInvariant();
    }

    public static string Title(CustodyMovement x) => x.Action switch
    {
        "Assign" => $"Asignación a {Person(x.To)}",
        "Transfer" when x.From is not null && x.From == x.To => $"Cambio en la asignación de {x.To}",
        "Transfer" => $"Transferencia de {Person(x.From)} a {Person(x.To)}",
        "Return" => $"Devolución de {Person(x.From)}",
        "ReconcileAssigned" => $"Confirmación de que {Person(x.To)} tiene el activo",
        "ReconcileFree" => "Confirmación de que el activo está libre",
        "Classification" => "Corrección de los datos de empresa o área",
        "Location" => "Cambio de sede o ubicación física",
        _ when MaintenanceQueries.ActionLabel(x.Action) is { } label => $"Mantenimiento: {label}",
        _ => "Otro cambio registrado"
    };
    private static string Person(string? name) => name ?? "una persona sin nombre registrado";

    /// <summary>Only custody movements take effect at a date chosen by the person; the others take effect when recorded.</summary>
    public static DateTimeOffset? Effective(CustodyMovement x) => x.Action is "Assign" or "Transfer" or "Return" ? x.EffectiveAtUtc : null;

    /// <summary>What changed, in sentences, read from the audited values. Unknown or older shapes simply add nothing.</summary>
    public static IReadOnlyList<string> Changes(CustodyMovement x)
    {
        var lines = new List<string>();
        try
        {
            using var before = x.BeforeJson is null ? null : JsonDocument.Parse(x.BeforeJson);
            using var after = JsonDocument.Parse(x.AfterJson);
            var old = before?.RootElement ?? default;
            var current = after.RootElement;
            if (x.Action == "Location")
            {
                Changed(lines, "Ubicación", Place(Child(old, "Observation")), Place(current));
                return lines;
            }
            var a = x.Action == "Classification" ? old : Child(old, "classification");
            var b = x.Action == "Classification" ? current : Child(current, "classification");
            if (a.ValueKind == JsonValueKind.Object && b.ValueKind == JsonValueKind.Object)
            {
                Changed(lines, "Empresa propietaria", Text(a, "OwnerCompany"), Text(b, "OwnerCompany"));
                Changed(lines, "Empresa usuaria", Text(a, "UsingCompany"), Text(b, "UsingCompany"));
                Changed(lines, "Área del activo", Text(a, "OwnerArea"), Text(b, "OwnerArea"));
            }
            if (Child(current, "InspectionRecorded").ValueKind == JsonValueKind.True)
            {
                Condition(lines, "Al recibirlo", Text(current, "ReturnPhysicalCondition"), Text(current, "ReturnOperationalCondition"));
                Condition(lines, "Al entregarlo", Text(current, "DeliveryPhysicalCondition"), Text(current, "DeliveryOperationalCondition"));
                if (Text(current, "Inspector") is { } inspector) lines.Add($"Condiciones comprobadas por {inspector}.");
            }
        }
        catch (JsonException) { /* The original record stays available below the sentence. */ }
        return lines;
    }

    private static void Changed(List<string> lines, string field, string? before, string? after)
    {
        if (before != after) lines.Add($"{field}: antes {Quoted(before)}, ahora {Quoted(after)}.");
    }
    private static void Condition(List<string> lines, string moment, string? physical, string? operational)
    {
        if (physical is not null || operational is not null)
            lines.Add($"{moment}: condición física {physical ?? "sin registrar"}, condición operativa {operational ?? "sin registrar"}.");
    }
    private static string Quoted(string? value) => value is null ? "sin registrar" : $"«{value}»";
    private static JsonElement Child(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var child) ? child : default;
    private static string? Text(JsonElement value, string name) =>
        Child(value, name) is { ValueKind: JsonValueKind.String } text && text.GetString() is { Length: > 0 } result ? result : null;
    private static string? Place(JsonElement value) => (Text(value, "Site"), Text(value, "Location")) switch
    {
        ({ } site, { } location) => $"{site} · {location}",
        var (site, location) => site ?? location
    };
}
