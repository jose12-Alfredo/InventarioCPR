using System.Globalization;
using System.Text;
using InventarioCPR.Application.Inventory;

namespace InventarioCPR.Application.Maintenance;

public enum MaintenanceReport { Monthly, Annual, Projected, Compliance, Overdue, InProgress, Unplanned, History, CostsByAsset, CostsByCompany, CostsByCategory }

public sealed record MaintenanceReportRequest(MaintenanceReport Report, int Year, int Month, MaintenanceFilter? Filter,
    DateOnly? From = null, DateOnly? To = null, bool BeforeMonth = false);

/// <summary>
/// Reports as CSV that Excel opens directly (UTF-8 with BOM, «;» separator, decimal comma). No new dependency.
/// Every report applies the filters chosen on screen.
/// </summary>
public sealed class MaintenanceReports(MaintenanceQueries queries)
{
    private static readonly CultureInfo Bolivia = CultureInfo.GetCultureInfo("es-BO");

    public static string Title(MaintenanceReport report) => report switch
    {
        MaintenanceReport.Monthly => "Planificación mensual", MaintenanceReport.Annual => "Planificación anual",
        MaintenanceReport.Projected => "Preventivos proyectados del año",
        MaintenanceReport.Compliance => "Cumplimiento por empresa", MaintenanceReport.Overdue => "Mantenimientos vencidos",
        MaintenanceReport.InProgress => "Mantenimientos en proceso",
        MaintenanceReport.Unplanned => "Activos sin planificación", MaintenanceReport.History => "Historial de mantenimientos",
        MaintenanceReport.CostsByAsset => "Gastos por activo", MaintenanceReport.CostsByCompany => "Gastos por empresa", _ => "Gastos por categoría"
    };

    public async Task<(string FileName, byte[] Content)> BuildAsync(MaintenanceReportRequest request, CancellationToken ct = default)
    {
        var rows = new List<string?[]>();
        var from = request.From ?? new DateOnly(request.Year, 1, 1);
        var to = request.To ?? new DateOnly(request.Year, 12, 31);
        if (to < from) throw new InventoryValidationException("La fecha final es anterior a la inicial.");
        switch (request.Report)
        {
            case MaintenanceReport.Monthly:
                Records(rows, await queries.MonthRowsAsync(request.Year, request.Month, MaintenanceListScope.Month, request.Filter, ct: ct));
                break;
            case MaintenanceReport.Overdue:
                // From the monthly plan the file holds the same rows as the list on screen: only earlier months.
                Records(rows, request.BeforeMonth ? await queries.MonthRowsAsync(request.Year, request.Month, MaintenanceListScope.OverdueBefore, request.Filter, ct: ct)
                    : await queries.OverdueRowsAsync(request.Filter, ct));
                break;
            case MaintenanceReport.InProgress:
                Records(rows, request.BeforeMonth ? await queries.MonthRowsAsync(request.Year, request.Month, MaintenanceListScope.InProgressBefore, request.Filter, ct: ct)
                    : await queries.InProgressRowsAsync(request.Filter, ct));
                break;
            case MaintenanceReport.History:
                Records(rows, await queries.HistoryRowsAsync(new MaintenanceHistoryQuery(request.From, request.To, request.Filter), ct));
                break;
            case MaintenanceReport.Unplanned:
                rows.Add(["Código", "Activo", "Categoría", "Empresa propietaria", "Empresa usuaria", "Área", "Responsable", "Último mantenimiento", "Política", "Fecha sugerida"]);
                foreach (var x in await queries.UnplannedRowsAsync(request.Filter, ct))
                    rows.Add([x.Code, x.Name, x.Category, x.OwnerCompany, x.UsingCompany, x.Area, x.Responsible, Date(x.LastMaintenance), x.Policy, Date(x.SuggestedDate)]);
                break;
            case MaintenanceReport.Annual:
                rows.Add(["Mes", "Programados", "Pendientes", "En proceso", "Completados", "Vencidos", "Cancelados", "Cumplimiento %", "Gastos Bs"]);
                foreach (var m in await queries.YearAsync(request.Year, request.Filter, ct))
                    rows.Add([Bolivia.DateTimeFormat.GetMonthName(m.Month), Int(m.Stats.Scheduled), Int(m.Stats.Pending), Int(m.Stats.InProgress),
                        Int(m.Stats.Completed), Int(m.Stats.Overdue), Int(m.Stats.Cancelled), m.Stats.Compliance?.ToString("0.0", Bolivia), Money(m.Stats.Cost)]);
                break;
            case MaintenanceReport.Projected:
                rows.Add(["Fecha proyectada", "Código", "Activo", "Categoría", "Empresa propietaria", "Empresa usuaria", "Área", "Responsable", "Frecuencia", "Calculado desde", "Fecha del preventivo abierto"]);
                foreach (var x in await queries.ProjectedRowsAsync(request.Year, request.Filter, ct))
                    rows.Add([Date(x.Date), x.Code, x.Name, x.Category, x.OwnerCompany, x.UsingCompany, x.Area, x.Responsible, x.Policy, x.SourceReference, Date(x.SourceDate)]);
                break;
            case MaintenanceReport.Compliance:
                rows.Add(["Empresa propietaria", "Programados", "Completados", "Cumplimiento %"]);
                foreach (var c in (await queries.SummaryAsync(request.Year, Math.Clamp(request.Month, 1, 12), request.Filter, ct)).ByCompany)
                    rows.Add([c.Label, Int((int)c.Value), Int((int)(c.Secondary ?? 0)), MaintenanceSchedule.Compliance((int)(c.Secondary ?? 0), (int)c.Value)?.ToString("0.0", Bolivia)]);
                break;
            default:
                var group = request.Report switch { MaintenanceReport.CostsByAsset => "asset", MaintenanceReport.CostsByCompany => "company", _ => "category" };
                rows.Add([group switch { "asset" => "Código", "company" => "Empresa propietaria", _ => "Categoría" }, group == "asset" ? "Activo" : null,
                    "Mantenimientos", "Repuestos Bs", "Mano de obra Bs", "Servicios externos Bs", "Transporte Bs", "Otros gastos Bs", "Total Bs"]);
                foreach (var g in await queries.CostsAsync(group, from, to, request.Filter, ct))
                    rows.Add([g.Key, g.Detail, Int(g.Maintenances), Money(g.SpareParts), Money(g.Labor), Money(g.External), Money(g.Transport), Money(g.Other), Money(g.Total)]);
                if (group != "asset") for (var i = 0; i < rows.Count; i++) rows[i] = rows[i].Where((_, j) => j != 1).ToArray();
                break;
        }
        var name = $"mantenimiento-{Slug(Title(request.Report))}{(request.BeforeMonth ? "-anteriores-a" : "")}-{request.Year}{(request.BeforeMonth || request.Report is MaintenanceReport.Monthly ? $"-{request.Month:00}" : "")}.csv";
        return (name, Csv(rows));
    }

    private static void Records(List<string?[]> rows, IReadOnlyList<MaintenanceRow> data)
    {
        rows.Add(["Referencia", "Código", "Activo", "Categoría", "Empresa propietaria", "Empresa usuaria", "Área", "Responsable", "Tipo",
            "Estado", "Último mantenimiento", "Fecha programada", "Fecha original", "Finalización", "Gasto Bs"]);
        foreach (var x in data)
            rows.Add([x.Reference, x.Code, x.Name, x.Category, x.OwnerCompany, x.UsingCompany, x.Area, x.Responsible, MaintenanceSchedule.Label(x.Type),
                x.Overdue ? "Vencido" : MaintenanceSchedule.Label(x.Status) + (x.Late ? " (atrasado)" : ""), Date(x.LastMaintenance), Date(x.ScheduledDate),
                x.OriginalScheduledDate != x.ScheduledDate ? Date(x.OriginalScheduledDate) : null, Date(x.CompletedDate), Money(x.Cost)]);
    }

    private static string? Date(DateOnly? date) => MaintenanceSchedule.Format(date);
    private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static string Money(decimal value) => value.ToString("0.00", Bolivia);

    private static string Slug(string text) => new string(text.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-').ToArray()).Trim('-');

    public static byte[] Csv(IEnumerable<string?[]> rows)
    {
        var text = new StringBuilder();
        foreach (var row in rows)
        {
            text.Append(string.Join(';', row.Select(Cell))).Append("\r\n");
        }
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string Cell(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // Neutralises spreadsheet formulas typed into free text (CSV injection).
        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;
        return value.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
