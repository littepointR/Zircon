using Library;
using System;
using System.Threading;

namespace Server.Runtime
{
    public interface ISystemClock
    {
        DateTime Now { get; }
        DateTime UtcNow { get; }
    }

    public sealed class SystemClock : ISystemClock
    {
        public DateTime Now => Time.Now;
        public DateTime UtcNow => DateTime.UtcNow;
    }

    public sealed class ManualTestClock : ISystemClock
    {
        private long _ticksUtc;

        public ManualTestClock(DateTime? initialUtc = null)
        {
            DateTime start = (initialUtc ?? DateTime.UtcNow).ToUniversalTime();
            _ticksUtc = start.Ticks;
        }

        public DateTime Now => new DateTime(Interlocked.Read(ref _ticksUtc), DateTimeKind.Utc);
        public DateTime UtcNow => Now;

        public void Set(DateTime utcTime)
        {
            Interlocked.Exchange(ref _ticksUtc, utcTime.ToUniversalTime().Ticks);
        }

        public DateTime Advance(TimeSpan delta)
        {
            long next = Interlocked.Add(ref _ticksUtc, delta.Ticks);
            return new DateTime(next, DateTimeKind.Utc);
        }
    }
}
