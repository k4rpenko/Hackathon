namespace ParsData.Infrastructure;

/// <summary>Один парсер = одна (або кілька споріднених) таблиць.</summary>
public interface IParser
{
    string Name { get; }

    /// <summary>0 = довідники (запускаються першими, послідовно). 1+ = решта.</summary>
    int Order { get; }

    TimeSpan Interval { get; }

    Task RunAsync(CancellationToken ct);
}
