using System.Collections.Concurrent;
using System.Globalization;

namespace Project.Services.Planner;

public interface IPlannerRateLimiter
{
    bool TryAcquireAiCall(string visitorKey, int maxPerHour, out TimeSpan retryAfter);
    bool TryAcquirePageRequest(string visitorKey, int maxPerHour, out TimeSpan retryAfter);
}

public readonly record struct BudgetReservation(string MonthKey, decimal ReservedUsd, bool IsActive);

public interface IPlannerBudgetTracker
{
    bool TryReserve(decimal estimatedCostUsd, decimal monthlyBudgetUsd, out BudgetReservation reservation);
    void Complete(BudgetReservation reservation, decimal actualCostUsd);
    void Release(BudgetReservation reservation);
    decimal GetCurrentMonthSpentUsd();
}

/// <summary>
/// Sliding-window per-visitor rate limiter backed by TimeProvider.
/// Separates AI-call quota from page-request flood protection.
/// </summary>
public sealed class PlannerRateLimiter(TimeProvider clock) : IPlannerRateLimiter
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);
    private const int MaxTrackedKeys = 10_000;

    private readonly TimeProvider _clock = clock;
    private readonly ConcurrentDictionary<string, Bucket> _buckets = new(StringComparer.Ordinal);

    public bool TryAcquireAiCall(string visitorKey, int maxPerHour, out TimeSpan retryAfter) =>
        TryAcquire($"ai:{NormalizeKey(visitorKey)}", maxPerHour, out retryAfter);

    public bool TryAcquirePageRequest(string visitorKey, int maxPerHour, out TimeSpan retryAfter) =>
        TryAcquire($"page:{NormalizeKey(visitorKey)}", maxPerHour, out retryAfter);

    private bool TryAcquire(string bucketKey, int maxPerHour, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        if (maxPerHour <= 0)
        {
            retryAfter = Window;
            return false;
        }

        DateTimeOffset now = _clock.GetUtcNow();
        DateTimeOffset cutoff = now - Window;

        if (_buckets.Count > MaxTrackedKeys)
        {
            PruneOldBuckets(cutoff);
        }

        Bucket bucket = _buckets.GetOrAdd(bucketKey, _ => new Bucket());

        lock (bucket)
        {
            while (bucket.Timestamps.Count > 0 && bucket.Timestamps.Peek() <= cutoff)
            {
                bucket.Timestamps.Dequeue();
            }

            if (bucket.Timestamps.Count >= maxPerHour)
            {
                DateTimeOffset oldest = bucket.Timestamps.Peek();
                TimeSpan wait = (oldest + Window) - now;
                retryAfter = wait > TimeSpan.Zero ? wait : TimeSpan.FromSeconds(1);
                return false;
            }

            bucket.Timestamps.Enqueue(now);
            bucket.LastSeen = now;
            return true;
        }
    }

    private void PruneOldBuckets(DateTimeOffset cutoff)
    {
        foreach (var pair in _buckets)
        {
            if (pair.Value.LastSeen <= cutoff)
            {
                _buckets.TryRemove(pair.Key, out _);
            }
        }
    }

    private static string NormalizeKey(string visitorKey) =>
        string.IsNullOrWhiteSpace(visitorKey) ? "anonymous" : visitorKey.Trim().ToLowerInvariant();

    private sealed class Bucket
    {
        public Queue<DateTimeOffset> Timestamps { get; } = new();
        public DateTimeOffset LastSeen { get; set; }
    }
}

/// <summary>
/// Thread-safe monthly USD budget cap tracker with atomic pre-call reservation and post-call reconciliation.
/// Prevents concurrent calls from overspending the monthly cap.
/// </summary>
public sealed class PlannerBudgetTracker(TimeProvider clock) : IPlannerBudgetTracker
{
    private readonly TimeProvider _clock = clock;
    private readonly Lock _gate = new();

    private string _monthKey = string.Empty;
    private decimal _spentUsd;
    private decimal _reservedUsd;

    public bool TryReserve(decimal estimatedCostUsd, decimal monthlyBudgetUsd, out BudgetReservation reservation)
    {
        decimal cost = Math.Max(0m, estimatedCostUsd);
        if (monthlyBudgetUsd <= 0m)
        {
            reservation = default;
            return false;
        }

        lock (_gate)
        {
            EnsureCurrentMonth();

            if (_spentUsd + _reservedUsd + cost > monthlyBudgetUsd)
            {
                reservation = default;
                return false;
            }

            _reservedUsd += cost;
            reservation = new BudgetReservation(_monthKey, cost, IsActive: true);
            return true;
        }
    }

    public void Complete(BudgetReservation reservation, decimal actualCostUsd)
    {
        if (!reservation.IsActive)
        {
            return;
        }

        decimal actual = Math.Max(0m, actualCostUsd);

        lock (_gate)
        {
            EnsureCurrentMonth();
            if (_monthKey != reservation.MonthKey)
            {
                return;
            }

            _reservedUsd = Math.Max(0m, _reservedUsd - reservation.ReservedUsd);
            _spentUsd += actual;
        }
    }

    public void Release(BudgetReservation reservation)
    {
        if (!reservation.IsActive)
        {
            return;
        }

        lock (_gate)
        {
            EnsureCurrentMonth();
            if (_monthKey != reservation.MonthKey)
            {
                return;
            }

            _reservedUsd = Math.Max(0m, _reservedUsd - reservation.ReservedUsd);
        }
    }

    public decimal GetCurrentMonthSpentUsd()
    {
        lock (_gate)
        {
            EnsureCurrentMonth();
            return _spentUsd;
        }
    }

    private void EnsureCurrentMonth()
    {
        string current = _clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        if (_monthKey != current)
        {
            _monthKey = current;
            _spentUsd = 0m;
            _reservedUsd = 0m;
        }
    }
}
