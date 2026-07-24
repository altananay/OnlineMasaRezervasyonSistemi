using Business.Abstract;
using Business.Exceptions;
using Business.ValidationRules;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NSubstitute;
using Shouldly;
using WebUI.Controllers;
using Xunit;

namespace WebUI.Tests.Controllers
{
    public class UsersControllerTests
    {
        private readonly IUserService _users = Substitute.For<IUserService>();
        private readonly IValidator<UserEditRequestDto> _validator = new UserValidator();
        private readonly UsersController _sut;

        public UsersControllerTests()
        {
            _sut = new UsersController(_users, _validator);
            _sut.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };
            _sut.TempData = new TempDataDictionary(
                _sut.ControllerContext.HttpContext, Substitute.For<ITempDataProvider>());
        }

        [Fact]
        public async Task Edit_RedisplaysTheForm_WhenTheDtoIsInvalid()
        {
            UserEditRequestDto model = ValidDto();
            model.Email = "not-an-email";

            IActionResult result = await _sut.Edit(model, CancellationToken.None);

            result.ShouldBeOfType<ViewResult>();
            _sut.ModelState.IsValid.ShouldBeFalse();
            await _users.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Edit_CopiesOnlyWhitelistedFields_OntoTheStoredUser()
        {
            var stored = new User
            {
                Id = 5,
                FirstName = "Old",
                LastName = "Name",
                Email = "old@example.com",
                RoleId = Role.UserId,
                IsActive = true,
                PasswordHash = [1, 2, 3],
                PasswordSalt = [4, 5],
                TokenVersion = 9
            };
            _users.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(stored);

            await _sut.Edit(ValidDto(), CancellationToken.None);

            // The password material and token version are untouched — the DTO cannot carry them.
            await _users.Received(1).UpdateAsync(
                Arg.Is<User>(u =>
                    u != null &&
                    u.FirstName == "Ayşe" &&
                    u.Email == "ayse@example.com" &&
                    u.PasswordHash.Length == 3 &&
                    u.PasswordSalt.Length == 2 &&
                    u.TokenVersion == 9),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Edit_ShowsABusinessError_WhenDemotingTheLastAdmin()
        {
            _users.GetByIdAsync(5, Arg.Any<CancellationToken>())
                .Returns(new User { Id = 5, FirstName = "A", LastName = "B", Email = "a@b.com" });
            _users.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>())
                .Returns<Task>(_ => throw new ConflictException("last admin", "Error_LastAdmin"));

            IActionResult result = await _sut.Edit(ValidDto(), CancellationToken.None);

            result.ShouldBeOfType<ViewResult>();
            _sut.ModelState[string.Empty]!.Errors.ShouldNotBeEmpty();
        }

        [Fact]
        public async Task Delete_RedirectsWithoutThrowing_WhenTheGuardRejectsIt()
        {
            _users.DeactivateAsync(5, Arg.Any<CancellationToken>())
                .Returns<Task>(_ => throw new ConflictException("last admin", "Error_LastAdmin"));

            IActionResult result = await _sut.Delete(5, CancellationToken.None);

            RedirectToActionResult redirect = result.ShouldBeOfType<RedirectToActionResult>();
            redirect.ActionName.ShouldBe("Index");
            _sut.TempData["NotificationLevel"].ShouldBe("danger");
        }

        [Fact]
        public async Task Delete_Deactivates_OnTheHappyPath()
        {
            IActionResult result = await _sut.Delete(5, CancellationToken.None);

            await _users.Received(1).DeactivateAsync(5, Arg.Any<CancellationToken>());
            result.ShouldBeOfType<RedirectToActionResult>();
        }

        private static UserEditRequestDto ValidDto() => new()
        {
            Id = 5,
            FirstName = "Ayşe",
            LastName = "Yılmaz",
            Email = "Ayse@Example.com",
            JobTitle = "Mühendis",
            DepartmentId = 1,
            RoleId = Role.UserId
        };
    }
}
