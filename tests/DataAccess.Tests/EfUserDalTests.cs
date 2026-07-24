using DataAccess.Concrete.EntityFramework;
using Entity.Concrete;
using Entity.DTOs;
using Shouldly;
using Xunit;

namespace DataAccess.Tests
{
    public class EfUserDalTests : SqliteTestFixture
    {
        private readonly EfUserDal _sut;
        private readonly int _departmentId;

        public EfUserDalTests()
        {
            _sut = new EfUserDal(Context);
            _departmentId = SeedDepartment("Bilgi Teknolojileri").Id;
        }

        [Fact]
        public async Task GetUserDtosAsync_ReturnsActiveUsers_WithDepartmentAndRoleNames()
        {
            SeedUser(_departmentId, "active@example.com", isActive: true);
            SeedUser(_departmentId, "inactive@example.com", isActive: false);

            List<UserDto> rows = await _sut.GetUserDtosAsync(isActive: true);

            UserDto dto = rows.ShouldHaveSingleItem();
            dto.Email.ShouldBe("active@example.com");
            dto.DepartmentName.ShouldBe("Bilgi Teknolojileri");
            dto.RoleName.ShouldBe(Role.User); // seeded RoleId = 2
        }

        [Fact]
        public async Task GetUserDtosAsync_False_ReturnsOnlyInactiveUsers()
        {
            SeedUser(_departmentId, "active@example.com", isActive: true);
            SeedUser(_departmentId, "inactive@example.com", isActive: false);

            List<UserDto> rows = await _sut.GetUserDtosAsync(isActive: false);

            rows.ShouldHaveSingleItem().Email.ShouldBe("inactive@example.com");
        }

        [Fact]
        public async Task GetUserDtoByIdAsync_ReturnsTheUser_WhenActive()
        {
            User user = SeedUser(_departmentId, "ayse@example.com");

            UserDto? dto = await _sut.GetUserDtoByIdAsync(user.Id);

            dto.ShouldNotBeNull();
            dto.FullName.ShouldBe("Ayşe Yılmaz");
        }

        [Fact]
        public async Task GetUserDtoByIdAsync_ResolvesById_RegardlessOfActiveState()
        {
            // Unlike the list query, the by-id lookup does not filter on IsActive —
            // it backs profile/edit screens that must resolve a specific user either way.
            User user = SeedUser(_departmentId, "inactive@example.com", isActive: false);

            (await _sut.GetUserDtoByIdAsync(user.Id)).ShouldNotBeNull();
        }

        [Fact]
        public async Task GetUserDtoByIdAsync_ReturnsNull_WhenNoUserHasThatId()
        {
            (await _sut.GetUserDtoByIdAsync(9999)).ShouldBeNull();
        }

        [Fact]
        public async Task GetWithRoleByEmailAsync_LoadsTheRoleNavigation()
        {
            SeedUser(_departmentId, "ayse@example.com");

            User? user = await _sut.GetWithRoleByEmailAsync("ayse@example.com");

            user.ShouldNotBeNull();
            user.Role.ShouldNotBeNull();
            user.Role.Name.ShouldBe(Role.User);
        }

        [Fact]
        public async Task GetWithRoleByEmailAsync_ReturnsNull_ForAnUnknownEmail()
        {
            (await _sut.GetWithRoleByEmailAsync("nobody@example.com")).ShouldBeNull();
        }

        [Fact]
        public async Task GetWithRoleByIdAsync_LoadsTheRoleNavigation()
        {
            User user = SeedUser(_departmentId, "ayse@example.com");

            User? loaded = await _sut.GetWithRoleByIdAsync(user.Id);

            loaded.ShouldNotBeNull();
            loaded.Role.Name.ShouldBe(Role.User);
        }

        [Fact]
        public async Task CountActiveAdminsAsync_CountsOnlyActiveAdmins()
        {
            SeedUser(_departmentId, "admin1@example.com", isActive: true, roleId: Role.AdminId);
            SeedUser(_departmentId, "admin2@example.com", isActive: true, roleId: Role.AdminId);
            SeedUser(_departmentId, "inactive-admin@example.com", isActive: false, roleId: Role.AdminId);
            SeedUser(_departmentId, "regular@example.com", isActive: true, roleId: Role.UserId);

            (await _sut.CountActiveAdminsAsync()).ShouldBe(2);
        }

        [Fact]
        public async Task CountActiveAdminsAsync_ReturnsZero_WhenThereAreNoAdmins()
        {
            SeedUser(_departmentId, "regular@example.com", isActive: true, roleId: Role.UserId);

            (await _sut.CountActiveAdminsAsync()).ShouldBe(0);
        }
    }
}
