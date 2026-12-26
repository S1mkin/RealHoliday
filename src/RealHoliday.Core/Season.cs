namespace RealHoliday.Core;

/// <summary>Сезонное оформление окна (docs/SPEC.md, 4.8).</summary>
public static class Season
{
    /// <summary>Новогоднее оформление: с 20 декабря по 10 января включительно.</summary>
    public static bool IsNewYear(DateOnly date) => date is { Month: 12, Day: >= 20 } or { Month: 1, Day: <= 10 };
}
