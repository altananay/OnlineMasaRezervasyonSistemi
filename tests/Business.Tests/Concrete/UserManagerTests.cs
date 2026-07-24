using System.Linq.Expressions;
using Business.Concrete;
using Business.Exceptions;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Business.Tests.Concrete
{
    public class UserManagerTests
    {
        private readonly IUserDal _userDal = Substitute.For<IUserDal>();
        private readonly UserManager _sut;

        public UserManagerTests()
        {
            _sut = new UserManager(_userDal);
        }

        // ---------- last-admin protection ----------

        [Fact]
        public async Task DeactivateAsync_Throws_WhenTargetIsTheLastActiveAdmin()
        {
            GivenUser(new User { Id = 1, RoleId = Role.AdminId, IsActive = true, FirstName = "A", LastName = "B" });
            _userDal.CountActiveAdminsAsync(Arg.Any<CancellationToken>()).Returns(1);

            ConflictException error = await Should.ThrowAsync<ConflictException>(() => _sut.DeactivateAsync(1));

            error.MessageKey.ShouldBe("Error_LastAdmin");
            await _userDal.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task DeactivateAsync_Succeeds_WhenAnotherActiveAdminRemains()
        {
            GivenUser(new User { Id = 1, RoleId = Role.AdminId, IsActive = true, FirstName = "A", LastName = "B" });
            _userDal.CountActiveAdminsAsync(Arg.Any<CancellationToken>()).Returns(2);

            await Should.NotThrowAsync(() => _sut.DeactivateAsync(1));

            await _userDal.Received(1).UpdateAsync(
                Arg.Is<User>(u => u != null && !u.IsActive), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task DeactivateAsync_Succeeds_WhenTargetIsNotAnAdmin()
        {
            GivenUser(new User { Id = 1, RoleId = Role.UserId, IsActive = true, FirstName = "A", LastName = "B" });

            await Should.NotThrowAsync(() => _sut.DeactivateAsync(1));

            // A non-admin never triggers the admin count query.
            await _userDal.DidNotReceive().CountActiveAdminsAsync(Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task UpdateAsync_Throws_WhenDemotingTheLastActiveAdmin()
        {
            GivenUser(new User { Id = 1, RoleId = Role.AdminId, IsActive = true, FirstName = "A", LastName = "B" });
            _userDal.CountActiveAdminsAsync(Arg.Any<CancellationToken>()).Returns(1);

            var demoted = new User { Id = 1, RoleId = Role.UserId, IsActive = true, FirstName = "A", LastName = "B" };

            ConflictException error = await Should.ThrowAsync<ConflictException>(() => _sut.UpdateAsync(demoted));

            error.MessageKey.ShouldBe("Error_LastAdmin");
        }

        [Fact]
        public async Task UpdateAsync_Succeeds_WhenTheAdminStaysAnAdmin()
        {
            GivenUser(new User { Id = 1, RoleId = Role.AdminId, IsActive = true, FirstName = "A", LastName = "B" });

            var stillAdmin = new User { Id = 1, RoleId = Role.AdminId, IsActive = true, FirstName = "A", LastName = "B" };

            await Should.NotThrowAsync(() => _sut.UpdateAsync(stillAdmin));

            // Keeping the user an active admin short-circuits before any count query.
            await _userDal.DidNotReceive().CountActiveAdminsAsync(Arg.Any<CancellationToken>());
            await _userDal.Received(1).UpdateAsync(stillAdmin, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task UpdateAsync_Succeeds_WhenDemotingAnAdmin_WhileOthersRemain()
        {
            GivenUser(new User { Id = 1, RoleId = Role.AdminId, IsActive = true, FirstName = "A", LastName = "B" });
            _userDal.CountActiveAdminsAsync(Arg.Any<CancellationToken>()).Returns(3);

            var demoted = new User { Id = 1, RoleId = Role.UserId, IsActive = true, FirstName = "A", LastName = "B" };

            await Should.NotThrowAsync(() => _sut.UpdateAsync(demoted));
        }

        private void GivenUser(User stored)
        {
            _userDal.GetAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(stored);
        }

        [Fact]
        public async Task GetUserDtosAsync_AsksForActiveRows()
        {
            _userDal.GetUserDtosAsync(true, Arg.Any<CancellationToken>()).Returns([]);

            await _sut.GetUserDtosAsync();

            await _userDal.Received(1).GetUserDtosAsync(true, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetInactiveUserDtosAsync_AsksForInactiveRows()
        {
            _userDal.GetUserDtosAsync(false, Arg.Any<CancellationToken>()).Returns([]);

            await _sut.GetInactiveUserDtosAsync();

            await _userDal.Received(1).GetUserDtosAsync(false, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetUserDtoByIdAsync_ReturnsTheDto_WhenPresent()
        {
            _userDal.GetUserDtoByIdAsync(7, Arg.Any<CancellationToken>())
                .Returns(new UserDto { Id = 7, FirstName = "Ayşe", LastName = "Yılmaz", Email = "a@b.com" });

            (await _sut.GetUserDtoByIdAsync(7)).FullName.ShouldBe("Ayşe Yılmaz");
        }

        [Fact]
        public async Task GetUserDtoByIdAsync_Throws_WhenTheUserIsMissing()
        {
            _userDal.GetUserDtoByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns((UserDto?)null);

            NotFoundException error = await Should.ThrowAsync<NotFoundException>(
                () => _sut.GetUserDtoByIdAsync(404));

            error.EntityName.ShouldBe(nameof(User));
            error.Id.ShouldBe(404);
        }

        [Fact]
        public async Task GetByEmailAsync_LooksUpByEmail()
        {
            var user = new User { Id = 1, Email = "ayse@example.com", FirstName = "A", LastName = "B" };
            _userDal.GetAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(user);

            (await _sut.GetByEmailAsync("ayse@example.com")).ShouldBe(user);

            await _userDal.Received(1).GetAsync(
                Arg.Is<Expression<Func<User, bool>>>(f =>
                    f != null &&
                    f.Compile()(new User { Email = "ayse@example.com", FirstName = "x", LastName = "y" }) &&
                    !f.Compile()(new User { Email = "other@example.com", FirstName = "x", LastName = "y" })),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetByEmailAsync_ReturnsNull_WhenNoMatch()
        {
            _userDal.GetAsync(Arg.Any<Expression<Func<User, bool>>>(), Arg.Any<CancellationToken>())
                .Returns((User?)null);

            (await _sut.GetByEmailAsync("nobody@example.com")).ShouldBeNull();
        }
    }
}
