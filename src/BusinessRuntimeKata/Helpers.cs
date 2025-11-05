using System;
using System.Threading;
using System.Threading.Tasks;

namespace BusinessRuntimeKata
{
    public static class Guards
    {
        public static T NotNull<T>(T? value, string name) where T : class
            => value ?? throw new ArgumentNullException(name);

        public static int InRange(int value, int min, int max, string name)
            => (value < min || value > max) ? throw new ArgumentOutOfRangeException(name) : value;
    }

    public static class TimeoutHelper
    {
        public static async Task<T> WithTimeout<T>(Task<T> task, TimeSpan timeout, CancellationToken ct = default)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var delay = Task.Delay(timeout, cts.Token);
            var completed = await Task.WhenAny(task, delay);
            if (completed == delay)
                throw new TimeoutException($"Market report timed out after {timeout}.");
            cts.Cancel(); // stop delay
            return await task;
        }
    }
}