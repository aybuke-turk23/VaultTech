using System.Collections.Concurrent;

namespace VaultTech.Business.Events;

/// <summary>
/// Başarısız denemeleri bellekte sayar. Uygulama boyunca tek örnek (singleton) olarak yaşar,
/// böylece farklı isteklerdeki denemeler aynı sayaçta toplanır.
/// </summary>
public class FailedAttemptTracker
{
    public int Threshold { get; }
    public TimeSpan Window { get; }

    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<string, List<DateTimeOffset>> _attempts = new();

    public FailedAttemptTracker(TimeProvider time, int threshold = 3, TimeSpan? window = null)
    {
        _time = time;
        Threshold = threshold;
        Window = window ?? TimeSpan.FromMinutes(5);
    }

    /// <summary>
    /// Bir başarısız deneme kaydeder. Pencere içindeki deneme sayısı eşiğe ulaştıysa true döner
    /// ve sayaç sıfırlanır (aynı seri için tekrar tekrar uyarı üretilmesin diye).
    /// </summary>
    public bool RecordFailure(string key)
    {
        var now = _time.GetUtcNow();
        var list = _attempts.GetOrAdd(key, _ => new List<DateTimeOffset>());

        lock (list)
        {
            list.RemoveAll(t => now - t > Window);
            list.Add(now);
            if (list.Count < Threshold)
                return false;
            list.Clear();
            return true;
        }
    }
}
