using System;

namespace SmartPantry.Pantries;

/// <summary>
/// Regla de RF-15. Un ítem requiere advertencia de vencimiento cuando:
/// <list type="bullet">
/// <item>está activo (un ítem consumido ya no está en la despensa),</item>
/// <item>tiene fecha de vencimiento (sin fecha no hay nada que avisar), y</item>
/// <item>esa fecha es menor o igual a hoy + <see cref="ExpirationWarningConsts.ThresholdDays"/> (el día límite se incluye).</item>
/// </list>
/// Un ítem ya vencido sigue con advertencia activa hasta que se consuma o se corrija su fecha.
/// "Hoy" es la fecha calendario de Argentina: ver <see cref="ArgentinaCalendar"/>.
/// </summary>
public static class ExpirationRule
{
    public static DateOnly GetWarningLimit(DateOnly today)
    {
        return today.AddDays(ExpirationWarningConsts.ThresholdDays);
    }

    public static bool RequiresWarning(PantryItemStatus status, DateOnly? expirationDate, DateOnly today)
    {
        return status == PantryItemStatus.Active
            && expirationDate.HasValue
            && expirationDate.Value <= GetWarningLimit(today);
    }

    /// <summary>
    /// RF-13: estado de vencimiento que muestra "Mi despensa". Usa el mismo límite que
    /// <see cref="RequiresWarning"/>, así la pantalla y el worker nunca dan resultados distintos:
    /// un ítem está <see cref="ExpirationStatus.ExpiringSoon"/> o <see cref="ExpirationStatus.Expired"/>
    /// si y sólo si requiere advertencia.
    /// </summary>
    public static ExpirationStatus GetStatus(PantryItemStatus status, DateOnly? expirationDate, DateOnly today)
    {
        if (status != PantryItemStatus.Active)
        {
            return ExpirationStatus.NotApplicable;
        }

        if (!expirationDate.HasValue)
        {
            return ExpirationStatus.NoExpirationDate;
        }

        if (expirationDate.Value < today)
        {
            return ExpirationStatus.Expired;
        }

        return expirationDate.Value <= GetWarningLimit(today)
            ? ExpirationStatus.ExpiringSoon
            : ExpirationStatus.Ok;
    }

    /// <summary>
    /// Días que faltan para el vencimiento: 0 si vence hoy, negativo si ya venció.
    /// Es null para un ítem consumido o sin fecha, para no inventar un valor (RF-09).
    /// </summary>
    public static int? GetDaysUntilExpiration(PantryItemStatus status, DateOnly? expirationDate, DateOnly today)
    {
        if (status != PantryItemStatus.Active || !expirationDate.HasValue)
        {
            return null;
        }

        return expirationDate.Value.DayNumber - today.DayNumber;
    }
}
