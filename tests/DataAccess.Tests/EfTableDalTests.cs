using DataAccess.Concrete.EntityFramework;
using Entity.DTOs;
using Shouldly;
using Xunit;

namespace DataAccess.Tests
{
    public class EfTableDalTests : SqliteTestFixture
    {
        private readonly EfTableDal _sut;
        private readonly int _officeId;

        public EfTableDalTests()
        {
            _sut = new EfTableDal(Context);
            _officeId = SeedOffice("Istanbul").Id;
        }

        [Fact]
        public async Task GetTableDtosAsync_ReturnsActiveTables_WithTheOfficeName()
        {
            SeedTable(_officeId, code: "M-01", isActive: true);
            SeedTable(_officeId, code: "M-02", isActive: false);

            List<TableDto> rows = await _sut.GetTableDtosAsync(isActive: true);

            TableDto dto = rows.ShouldHaveSingleItem();
            dto.Code.ShouldBe("M-01");
            dto.OfficeName.ShouldBe("Istanbul");
        }

        [Fact]
        public async Task GetTableDtosAsync_False_ReturnsOnlyInactiveTables()
        {
            SeedTable(_officeId, code: "M-01", isActive: true);
            SeedTable(_officeId, code: "M-02", isActive: false);

            List<TableDto> rows = await _sut.GetTableDtosAsync(isActive: false);

            rows.ShouldHaveSingleItem().Code.ShouldBe("M-02");
        }

        [Fact]
        public async Task GetTableDtosAsync_OrdersByOfficeThenTableName()
        {
            int ankara = SeedOffice("Ankara").Id;
            SeedTable(_officeId, code: "IST-1"); // Office "Istanbul"
            SeedTable(ankara, code: "ANK-1");    // Office "Ankara"

            List<TableDto> rows = await _sut.GetTableDtosAsync(isActive: true);

            rows.Select(t => t.OfficeName).ShouldBe(["Ankara", "Istanbul"]);
        }

        [Fact]
        public async Task GetTableDtosAsync_ReturnsEmpty_WhenNoTableMatches()
        {
            (await _sut.GetTableDtosAsync(isActive: true)).ShouldBeEmpty();
        }
    }
}
