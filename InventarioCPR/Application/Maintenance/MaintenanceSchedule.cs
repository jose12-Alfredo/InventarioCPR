using InventarioCPR.Infrastructure.Persistence.Models;

namespace InventarioCPR.Application.Maintenance;

/// <summary>Pure date rules of the maintenance module. Dates are calendar dates in Bolivia (America/La_Paz).</summary>
public static class MaintenanceSchedule
{
    public static readonly DateOnly MinDate = new(2000, 1, 1);
    private static readonly TimeZoneInfo Bolivia = FindBolivia();

    private static TimeZoneInfo FindBolivia()
    {
        foreach (var id in new[] { "America/La_Paz", "SA Western Standard Time" })
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch (TimeZoneNotFoundException) { }
        return TimeZoneInfo.CreateCustomTimeZone("America/La_Paz", TimeSpan.FromHours(-4), "Bolivia", "Bolivia");
    }

    public static DateOnly Today(DateTimeOffset? now = null) => LocalDate(now ?? DateTimeOffset.UtcNow);

    /// <summary>Calendar date of an instant in Bolivia; never the server's own time zone.</summary>
    public static DateOnly LocalDate(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, Bolivia).DateTime);

    /// <summary>Instant in Bolivia's wall-clock time, for display.</summary>
    public static DateTime LocalTime(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, Bolivia).DateTime;

    /// <summary>UTC bounds [start, end) of a Bolivian calendar day.</summary>
    public static (DateTimeOffset Start, DateTimeOffset End) DayBounds(DateOnly date)
    {
        static DateTimeOffset At(DateOnly d) { var local = d.ToDateTime(TimeOnly.MinValue); return new DateTimeOffset(local, Bolivia.GetUtcOffset(local)).ToUniversalTime(); }
        return (At(date), At(date.AddDays(1)));
    }

    /// <summary>DD/MM/AAAA with a fixed «/» separator, whatever the culture of the server or the device.</summary>
    public static string? Format(DateOnly? date) => date?.ToString("dd'/'MM'/'yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>DD/MM/AAAA HH:mm in Bolivia, with fixed separators.</summary>
    public static string FormatInstant(DateTimeOffset at) => LocalTime(at).ToString("dd'/'MM'/'yyyy HH':'mm", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Instant used for the inspection created by a completion: now for today, otherwise the end of that day in Bolivia.</summary>
    public static DateTimeOffset InspectionInstant(DateOnly completed, DateTimeOffset now)
    {
        if (completed >= Today(now)) return now;
        var local = completed.ToDateTime(new TimeOnly(23, 59, 59));
        return new DateTimeOffset(local, Bolivia.GetUtcOffset(local)).ToUniversalTime();
    }

    /// <summary>
    /// Next preventive date. Month intervals keep the day of the month and fall back to the month's last day
    /// (31/01 + 1 month = 28/02 or 29/02 in leap years); day intervals add exact days.
    /// </summary>
    public static DateOnly Next(DateOnly from, int value, MaintenanceIntervalUnit unit)
    {
        if (value < 1) throw new ArgumentOutOfRangeException(nameof(value));
        return unit == MaintenanceIntervalUnit.Months ? from.AddMonths(value) : from.AddDays(value);
    }

    public static DateOnly Next(MaintenanceRecord completed, int value, MaintenanceIntervalUnit unit, MaintenanceScheduleBasis basis) =>
        Next(basis == MaintenanceScheduleBasis.ScheduledDate ? completed.OriginalScheduledDate : completed.CompletedDate
            ?? throw new InvalidOperationException("El mantenimiento no tiene fecha de finalización."), value, unit);

    /// <summary>
    /// Preventives that would follow an open one inside a period, chained exactly as completions generate them and assuming each is
    /// done on its day. With the execution basis an overdue or started work cannot finish before today. Never returns a date up to
    /// today or up to the open preventive: a projection is not a pending obligation and cannot be overdue.
    /// </summary>
    public static IEnumerable<DateOnly> Project(DateOnly original, DateOnly scheduled, MaintenanceStatus status, DateOnly today,
        int value, MaintenanceIntervalUnit unit, MaintenanceScheduleBasis basis, DateOnly from, DateOnly to)
    {
        var finish = status == MaintenanceStatus.InProgress || scheduled < today ? today : scheduled;
        var date = basis == MaintenanceScheduleBasis.ScheduledDate ? original : finish;
        var after = scheduled > today ? scheduled : today;
        while (true)
        {
            if (date.DayNumber > to.DayNumber) yield break;
            date = Next(date, value, unit);
            if (date > to) yield break;
            if (date >= from && date > after) yield return date;
        }
    }

    public static bool IsOverdue(MaintenanceStatus status, DateOnly scheduled, DateOnly today) =>
        status == MaintenanceStatus.Pending && scheduled < today;

    /// <summary>In progress past its scheduled date: a warning, never a separate state.</summary>
    public static bool IsLate(MaintenanceStatus status, DateOnly scheduled, DateOnly today) =>
        status == MaintenanceStatus.InProgress && scheduled < today;

    /// <summary>A corrective is reactive work: its "scheduled" date is when it was reported, so it is never shown as late.</summary>
    public static bool IsLate(MaintenanceType type, MaintenanceStatus status, DateOnly scheduled, DateOnly today) =>
        type != MaintenanceType.Corrective && IsLate(status, scheduled, today);

    public static (DateOnly First, DateOnly Last) Month(int year, int month)
    {
        var first = new DateOnly(year, month, 1);
        return (first, first.AddMonths(1).AddDays(-1));
    }

    public static (int Year, int Month) Shift(int year, int month, int delta)
    {
        var d = new DateOnly(year, month, 1).AddMonths(delta);
        return (d.Year, d.Month);
    }

    /// <summary>Compliance of a period: completed over everything scheduled that was not cancelled. Null when nothing was due.</summary>
    public static decimal? Compliance(int completed, int scheduledNotCancelled) =>
        scheduledNotCancelled == 0 ? null : Math.Round(100m * completed / scheduledNotCancelled, 1, MidpointRounding.AwayFromZero);

    public static decimal Subtotal(decimal quantity, decimal unitPrice) =>
        Math.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);

    /// <summary>Allowed status changes; everything else is rejected by the service.</summary>
    public static bool CanMove(MaintenanceStatus from, MaintenanceStatus to) => (from, to) switch
    {
        (MaintenanceStatus.Pending, MaintenanceStatus.InProgress) => true,
        (MaintenanceStatus.Pending, MaintenanceStatus.Completed) => true, // registers start and finish dates together
        (MaintenanceStatus.Pending, MaintenanceStatus.Cancelled) => true,
        (MaintenanceStatus.InProgress, MaintenanceStatus.Completed) => true,
        (MaintenanceStatus.InProgress, MaintenanceStatus.Cancelled) => true,
        _ => false
    };

    public static string Reference(long number) => $"MNT-{number:000000}";

    public static string Label(MaintenanceType type) => type switch
    {
        MaintenanceType.Preventive => "Preventivo", MaintenanceType.Corrective => "Correctivo",
        MaintenanceType.Predictive => "Predictivo", _ => "Inspección"
    };

    public static string Label(MaintenanceStatus status) => status switch
    {
        MaintenanceStatus.Pending => "Pendiente", MaintenanceStatus.InProgress => "En proceso",
        MaintenanceStatus.Completed => "Completado", _ => "Cancelado"
    };

    public static string Label(MaintenanceCostKind kind) => kind switch
    {
        MaintenanceCostKind.SparePart => "Repuestos", MaintenanceCostKind.Labor => "Mano de obra",
        MaintenanceCostKind.ExternalService => "Servicios externos", MaintenanceCostKind.Transport => "Transporte", _ => "Otros gastos"
    };

    public static string Label(MaintenanceAttachmentStage stage) => stage switch
    {
        MaintenanceAttachmentStage.Initial => "Estado inicial", MaintenanceAttachmentStage.During => "Durante el mantenimiento",
        MaintenanceAttachmentStage.Final => "Estado final", MaintenanceAttachmentStage.Invoice => "Factura",
        MaintenanceAttachmentStage.Receipt => "Comprobante", _ => "Informe técnico"
    };

    public static string Label(MaintenanceActivityResult result) => result switch
    {
        MaintenanceActivityResult.Pending => "Sin registrar", MaintenanceActivityResult.Done => "Realizada",
        MaintenanceActivityResult.Observed => "Con observaciones", _ => "No superada"
    };

    public static string Interval(int value, MaintenanceIntervalUnit unit) => unit == MaintenanceIntervalUnit.Months
        ? (value == 1 ? "cada mes" : $"cada {value} meses")
        : (value == 1 ? "cada día" : $"cada {value} días");
}
