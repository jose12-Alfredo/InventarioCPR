using System.Globalization;
using InventarioCPR.Application.Maintenance;
using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Components.Maintenance;

/// <summary>Formats and labels shared by every maintenance view (Bolivian Spanish, bolivianos).</summary>
public static class MaintenanceUi
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-BO");

    public static readonly string[] Months =
        ["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"];

    public static readonly string[] ShortMonths = ["Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"];

    public static string MonthName(int month) => Months[month - 1];
    public static string Period(int year, int month) => $"{Months[month - 1]} {year}";
    public static string Date(DateOnly? date) => MaintenanceSchedule.Format(date) ?? "—";
    public static string Date(DateTimeOffset at) => MaintenanceSchedule.FormatInstant(at);

    private static readonly string[] Days = ["domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];

    /// <summary>Unambiguous reading of a chosen date («martes 15 de junio de 2027»), independent of the device language.</summary>
    public static string LongDate(DateOnly date) => $"{Days[(int)date.DayOfWeek]} {date.Day} de {Months[date.Month - 1].ToLowerInvariant()} de {date.Year}";
    public static string Money(decimal amount) => "Bs " + amount.ToString("N2", Culture);
    public static string Number(decimal value) => value.ToString(value == decimal.Truncate(value) ? "N0" : "N2", Culture);
    public static string Percent(decimal? value) => value is null ? "—" : value.Value.ToString("0.#", Culture) + " %";
    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);


    /// <summary>Visible state: «Vencido» is computed from a pending date in the past, never stored.</summary>
    public static (string Text, string Tone, string Icon) State(MaintenanceStatus status, bool overdue, bool late) => status switch
    {
        MaintenanceStatus.Pending when overdue => ("Vencido", "danger", "triangle-alert"),
        MaintenanceStatus.Pending => ("Pendiente", "neutral", "rotate-ccw-clock"),
        MaintenanceStatus.InProgress when late => ("En proceso · fuera de fecha", "warning", "wrench"),
        MaintenanceStatus.InProgress => ("En proceso", "primary", "wrench"),
        MaintenanceStatus.Completed => ("Completado", "success", "circle-check"),
        _ => ("Cancelado", "neutral", "x")
    };

    public static string TypeIcon(MaintenanceType type) => type switch
    {
        MaintenanceType.Preventive => "rotate-ccw-clock",
        MaintenanceType.Corrective => "wrench",
        MaintenanceType.Predictive => "audio-lines",
        _ => "list-checks"
    };

    public static int ActiveFilters(MaintenanceFilter f, bool status = true) =>
        (string.IsNullOrWhiteSpace(f.Search) ? 0 : 1) + (f.OwnerCompanyId is null ? 0 : 1) + (f.UsingCompanyId is null ? 0 : 1) +
        (f.CategoryId is null ? 0 : 1) + (f.AreaId is null ? 0 : 1) + (f.WorkerId is null ? 0 : 1) + (f.Type is null ? 0 : 1) +
        (status && !string.IsNullOrEmpty(f.Status) ? 1 : 0);
}

/// <summary>Where a summary indicator leads: a view, optionally with a status, a list scope or a date range.</summary>
public sealed record MaintenanceJump(string View, string? Status = null, MaintenanceListScope Scope = MaintenanceListScope.Month,
    bool AllDates = false, bool WholeYear = false);

public enum MaintenanceAction { Schedule, Reschedule, Start, Cancel }

/// <summary>What a quick action dialog works on. A new instance opens the dialog with fresh fields and a new request id.</summary>
public sealed record MaintenanceActionRequest(MaintenanceAction Action, Guid EquipmentId, string Asset, Guid? MaintenanceId = null,
    int Revision = 0, DateOnly? Date = null, MaintenanceType Type = MaintenanceType.Preventive, string? Reference = null);
