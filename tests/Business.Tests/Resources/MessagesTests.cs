using System.Globalization;
using Business.Resources;
using Shouldly;
using Xunit;

namespace Business.Tests.Resources
{
    /// <summary>
    /// Guards the ResourceManager base name. A mismatch there does not fail the build —
    /// lookups silently degrade to returning the key — so it has to be asserted.
    /// </summary>
    public class MessagesTests
    {
        [Fact]
        public void Get_ResolvesTurkishText_WhenCurrentUiCultureIsTurkish()
        {
            using var _ = new CultureScope("tr-TR");

            Messages.Get("Error_ReservationOverlap")
                .ShouldBe("Masa, seçilen zaman aralığının bir kısmında zaten rezerve edilmiş.");
        }

        [Fact]
        public void Get_FallsBackToNeutralEnglish_WhenCurrentUiCultureIsEnglish()
        {
            using var _ = new CultureScope("en-US");

            Messages.Get("Error_ReservationOverlap")
                .ShouldBe("The table is already reserved for part of that period.");
        }

        [Fact]
        public void Get_ReturnsKey_WhenResourceIsMissing()
        {
            using var _ = new CultureScope("tr-TR");

            Messages.Get("No_Such_Key").ShouldBe("No_Such_Key");
        }

        [Fact]
        public void Format_SubstitutesArguments()
        {
            using var _ = new CultureScope("tr-TR");

            Messages.Format("Error_CapacityExceeded", 4, 6)
                .ShouldBe("Masa 4 kişilik, ancak 6 kişi gerekiyor.");
        }

        private sealed class CultureScope : IDisposable
        {
            private readonly CultureInfo _previous = CultureInfo.CurrentUICulture;

            public CultureScope(string culture)
            {
                CultureInfo.CurrentUICulture = new CultureInfo(culture);
            }

            public void Dispose() => CultureInfo.CurrentUICulture = _previous;
        }
    }
}
