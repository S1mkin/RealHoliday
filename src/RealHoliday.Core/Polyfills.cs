#if NETFRAMEWORK
// DateOnly и TimeOnly появились только в .NET 6. Для сборки под .NET Framework 4.7.2 —
// минимальные замены с теми членами, которыми пользуется программа. Тесты идут на .NET 10 с настоящими типами.
namespace System;

public readonly struct DateOnly : IEquatable<DateOnly>, IComparable<DateOnly>
{
    private readonly DateTime _date;

    public DateOnly(int year, int month, int day) => _date = new DateTime(year, month, day);

    private DateOnly(DateTime date) => _date = date.Date;

    public int Year => _date.Year;
    public int Month => _date.Month;
    public int Day => _date.Day;
    public DayOfWeek DayOfWeek => _date.DayOfWeek;

    public DateOnly AddDays(int days) => new(_date.AddDays(days));
    public static DateOnly FromDateTime(DateTime dateTime) => new(dateTime);
    public DateTime ToDateTime(TimeOnly time) => _date + time.ToTimeSpan();

    public bool Equals(DateOnly other) => _date == other._date;
    public override bool Equals(object? obj) => obj is DateOnly other && Equals(other);
    public override int GetHashCode() => _date.GetHashCode();
    public int CompareTo(DateOnly other) => _date.CompareTo(other._date);
    public override string ToString() => _date.ToString("yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture);

    public static bool operator ==(DateOnly a, DateOnly b) => a.Equals(b);
    public static bool operator !=(DateOnly a, DateOnly b) => !a.Equals(b);
    public static bool operator <(DateOnly a, DateOnly b) => a._date < b._date;
    public static bool operator >(DateOnly a, DateOnly b) => a._date > b._date;
    public static bool operator <=(DateOnly a, DateOnly b) => a._date <= b._date;
    public static bool operator >=(DateOnly a, DateOnly b) => a._date >= b._date;
}

public readonly struct TimeOnly : IEquatable<TimeOnly>, IComparable<TimeOnly>
{
    private readonly TimeSpan _time;

    public TimeOnly(int hour, int minute) => _time = new TimeSpan(hour, minute, 0);

    private TimeOnly(TimeSpan time) => _time = time;

    public int Hour => _time.Hours;
    public int Minute => _time.Minutes;

    public static TimeOnly FromDateTime(DateTime dateTime) => new(dateTime.TimeOfDay);
    public static TimeOnly FromTimeSpan(TimeSpan time) => new(time);
    public TimeSpan ToTimeSpan() => _time;

    public bool Equals(TimeOnly other) => _time == other._time;
    public override bool Equals(object? obj) => obj is TimeOnly other && Equals(other);
    public override int GetHashCode() => _time.GetHashCode();
    public int CompareTo(TimeOnly other) => _time.CompareTo(other._time);
    public override string ToString() => $"{Hour:00}:{Minute:00}";

    public static bool operator ==(TimeOnly a, TimeOnly b) => a.Equals(b);
    public static bool operator !=(TimeOnly a, TimeOnly b) => !a.Equals(b);
    public static bool operator <(TimeOnly a, TimeOnly b) => a._time < b._time;
    public static bool operator >(TimeOnly a, TimeOnly b) => a._time > b._time;
    public static bool operator <=(TimeOnly a, TimeOnly b) => a._time <= b._time;
    public static bool operator >=(TimeOnly a, TimeOnly b) => a._time >= b._time;
}
#endif
