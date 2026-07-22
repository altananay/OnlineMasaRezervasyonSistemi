namespace Business.Tests.TestSupport
{
    /// <summary>
    /// Deterministic <see cref="TimeProvider"/>. Local time is pinned to UTC so
    /// <c>GetLocalNow()</c> and <c>GetUtcNow()</c> agree and tests stay machine-independent.
    /// </summary>
    public sealed class FixedTimeProvider : TimeProvider
    {
        public FixedTimeProvider(DateTime utcNow)
        {
            UtcNow = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        }

        public DateTimeOffset UtcNow { get; set; }

        public override DateTimeOffset GetUtcNow() => UtcNow;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
    }
}
