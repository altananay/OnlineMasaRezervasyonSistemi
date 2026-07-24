using Business.Configuration;
using Business.Tests.TestSupport;
using Business.ValidationRules;
using Entity.Concrete;
using Entity.DTOs;
using FluentValidation.Results;
using Shouldly;
using Xunit;

namespace Business.Tests.ValidationRules
{
    public class TableValidatorTests
    {
        private readonly TableValidator _sut = new();

        [Fact]
        public void Accepts_AFullyPopulatedTable()
        {
            _sut.Validate(ValidTable()).IsValid.ShouldBeTrue();
        }

        [Theory]
        [InlineData("", nameof(TableRequestDto.Name))]
        [InlineData("   ", nameof(TableRequestDto.Name))]
        public void Rejects_ABlankName(string name, string property)
        {
            TableRequestDto table = ValidTable();
            table.Name = name;

            ValidationResult result = _sut.Validate(table);

            result.IsValid.ShouldBeFalse();
            result.Errors.ShouldContain(e => e.PropertyName == property);
        }

        [Fact]
        public void Rejects_ABlankCode()
        {
            TableRequestDto table = ValidTable();
            table.Code = "";

            _sut.Validate(table).Errors.ShouldContain(e => e.PropertyName == nameof(TableRequestDto.Code));
        }

        [Fact]
        public void Rejects_AMissingOffice()
        {
            TableRequestDto table = ValidTable();
            table.OfficeId = 0;

            _sut.Validate(table).Errors.ShouldContain(e => e.PropertyName == nameof(TableRequestDto.OfficeId));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(101)]
        public void Rejects_ACapacityOutsideTheAllowedRange(int capacity)
        {
            TableRequestDto table = ValidTable();
            table.Capacity = capacity;

            _sut.Validate(table).Errors.ShouldContain(e => e.PropertyName == nameof(TableRequestDto.Capacity));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(100)]
        public void Accepts_TheCapacityBoundaries(int capacity)
        {
            TableRequestDto table = ValidTable();
            table.Capacity = capacity;

            _sut.Validate(table).IsValid.ShouldBeTrue();
        }

        private static TableRequestDto ValidTable() => new()
        {
            Name = "Masa 1",
            Code = "M-01",
            OfficeId = 1,
            Capacity = 4
        };
    }

    public class LoginValidatorTests
    {
        private readonly LoginValidator _sut = new();

        [Fact]
        public void Accepts_AWellFormedLogin()
        {
            _sut.Validate(new LoginDto { Email = "a@b.com", Password = "secret" }).IsValid.ShouldBeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        public void Rejects_ABadEmail(string email)
        {
            _sut.Validate(new LoginDto { Email = email, Password = "secret" }).IsValid.ShouldBeFalse();
        }

        [Fact]
        public void Rejects_AnEmptyPassword()
        {
            _sut.Validate(new LoginDto { Email = "a@b.com", Password = "" }).IsValid.ShouldBeFalse();
        }
    }

    public class RegisterValidatorTests
    {
        [Fact]
        public void Accepts_AValidRegistration_WhenNoDomainRestrictionIsConfigured()
        {
            Build().Validate(ValidRegistration()).IsValid.ShouldBeTrue();
        }

        [Fact]
        public void Rejects_APasswordShorterThanTheConfiguredMinimum()
        {
            RegisterDto dto = ValidRegistration();
            dto.Password = "short";
            dto.ConfirmPassword = "short";

            ValidationResult result = Build(minimumPasswordLength: 8).Validate(dto);

            result.IsValid.ShouldBeFalse();
            result.Errors.ShouldContain(e => e.PropertyName == nameof(RegisterDto.Password));
        }

        [Fact]
        public void Rejects_MismatchedPasswordConfirmation()
        {
            RegisterDto dto = ValidRegistration();
            dto.ConfirmPassword = "Something-Else-1";

            Build().Validate(dto).Errors
                .ShouldContain(e => e.PropertyName == nameof(RegisterDto.ConfirmPassword));
        }

        [Fact]
        public void Rejects_AnEmailOutsideTheAllowedDomains()
        {
            RegisterDto dto = ValidRegistration();
            dto.Email = "someone@gmail.com";

            Build(allowedDomains: ["fmc-ag.com"]).Validate(dto).IsValid.ShouldBeFalse();
        }

        [Theory]
        [InlineData("someone@fmc-ag.com")]
        [InlineData("Someone@FMC-AG.COM")]
        public void Accepts_AnEmailInsideTheAllowedDomains_CaseInsensitively(string email)
        {
            RegisterDto dto = ValidRegistration();
            dto.Email = email;

            Build(allowedDomains: ["fmc-ag.com"]).Validate(dto).IsValid.ShouldBeTrue();
        }

        [Fact]
        public void Rejects_AMissingDepartment()
        {
            RegisterDto dto = ValidRegistration();
            dto.DepartmentId = 0;

            Build().Validate(dto).Errors
                .ShouldContain(e => e.PropertyName == nameof(RegisterDto.DepartmentId));
        }

        private static RegisterValidator Build(string[]? allowedDomains = null, int minimumPasswordLength = 8)
        {
            return new RegisterValidator(Microsoft.Extensions.Options.Options.Create(new RegistrationOptions
            {
                AllowedEmailDomains = allowedDomains ?? [],
                MinimumPasswordLength = minimumPasswordLength
            }));
        }

        private static RegisterDto ValidRegistration() => new()
        {
            FirstName = "Ayşe",
            LastName = "Yılmaz",
            Email = "ayse@example.com",
            Password = "Str0ngPass!",
            ConfirmPassword = "Str0ngPass!",
            DepartmentId = 1
        };
    }

    public class ReservationRequestValidatorTests
    {
        private static readonly DateTime Now = new(2026, 7, 23, 9, 0, 0, DateTimeKind.Utc);

        private readonly ReservationRequestValidator _sut = new(new FixedTimeProvider(Now));

        [Fact]
        public void Accepts_AValidRequest()
        {
            _sut.Validate(ValidRequest()).IsValid.ShouldBeTrue();
        }

        [Fact]
        public void Rejects_AMissingTable()
        {
            ReservationRequestDto request = ValidRequest();
            request.TableId = 0;

            _sut.Validate(request).Errors
                .ShouldContain(e => e.PropertyName == nameof(ReservationRequestDto.TableId));
        }

        [Fact]
        public void Rejects_AStartInThePast()
        {
            ReservationRequestDto request = ValidRequest();
            request.StartsAt = Now.AddMinutes(-1);

            _sut.Validate(request).Errors
                .ShouldContain(e => e.PropertyName == nameof(ReservationRequestDto.StartsAt));
        }

        [Fact]
        public void Accepts_AStartAtExactlyNow()
        {
            ReservationRequestDto request = ValidRequest();
            request.StartsAt = Now;
            request.EndsAt = Now.AddHours(1);

            _sut.Validate(request).IsValid.ShouldBeTrue();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-30)]
        public void Rejects_AnEndThatIsNotAfterTheStart(int endOffsetMinutes)
        {
            ReservationRequestDto request = ValidRequest();
            request.EndsAt = request.StartsAt.AddMinutes(endOffsetMinutes);

            _sut.Validate(request).Errors
                .ShouldContain(e => e.PropertyName == nameof(ReservationRequestDto.EndsAt));
        }

        [Fact]
        public void Rejects_ABookingLongerThanTheAllowedMaximum()
        {
            ReservationRequestDto request = ValidRequest();
            request.EndsAt = request.StartsAt.AddHours(ReservationRequestValidator.MaximumHours + 1);

            _sut.Validate(request).IsValid.ShouldBeFalse();
        }

        [Fact]
        public void Accepts_ABookingOfExactlyTheAllowedMaximum()
        {
            ReservationRequestDto request = ValidRequest();
            request.EndsAt = request.StartsAt.AddHours(ReservationRequestValidator.MaximumHours);

            _sut.Validate(request).IsValid.ShouldBeTrue();
        }

        private static ReservationRequestDto ValidRequest() => new()
        {
            TableId = 1,
            StartsAt = Now.AddHours(1),
            EndsAt = Now.AddHours(2)
        };
    }

    public class OfficeAndDepartmentValidatorTests
    {
        [Fact]
        public void OfficeValidator_RejectsABlankName()
        {
            new OfficeValidator().Validate(new OfficeRequestDto { Name = "" }).IsValid.ShouldBeFalse();
        }

        [Fact]
        public void OfficeValidator_AcceptsAName()
        {
            new OfficeValidator().Validate(new OfficeRequestDto { Name = "Istanbul" }).IsValid.ShouldBeTrue();
        }

        [Fact]
        public void DepartmentValidator_RejectsABlankName()
        {
            new DepartmentValidator().Validate(new DepartmentRequestDto { Name = "" }).IsValid.ShouldBeFalse();
        }

        [Fact]
        public void DepartmentValidator_AcceptsAName()
        {
            new DepartmentValidator().Validate(new DepartmentRequestDto { Name = "Yazılım" }).IsValid.ShouldBeTrue();
        }
    }

    public class UserValidatorTests
    {
        private readonly UserValidator _sut = new();

        [Fact]
        public void Accepts_ACompleteUser()
        {
            _sut.Validate(ValidUser()).IsValid.ShouldBeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData("nope")]
        public void Rejects_ABadEmail(string email)
        {
            UserEditRequestDto user = ValidUser();
            user.Email = email;

            _sut.Validate(user).Errors.ShouldContain(e => e.PropertyName == nameof(UserEditRequestDto.Email));
        }

        [Fact]
        public void Rejects_AMissingDepartment()
        {
            UserEditRequestDto user = ValidUser();
            user.DepartmentId = 0;

            _sut.Validate(user).Errors.ShouldContain(e => e.PropertyName == nameof(UserEditRequestDto.DepartmentId));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(99)]
        public void Rejects_AnUnknownRoleId(int roleId)
        {
            UserEditRequestDto user = ValidUser();
            user.RoleId = roleId;

            _sut.Validate(user).Errors.ShouldContain(e => e.PropertyName == nameof(UserEditRequestDto.RoleId));
        }

        [Theory]
        [InlineData(Role.AdminId)]
        [InlineData(Role.UserId)]
        public void Accepts_TheSeededRoleIds(int roleId)
        {
            UserEditRequestDto user = ValidUser();
            user.RoleId = roleId;

            _sut.Validate(user).IsValid.ShouldBeTrue();
        }

        private static UserEditRequestDto ValidUser() => new()
        {
            FirstName = "Ayşe",
            LastName = "Yılmaz",
            Email = "ayse@example.com",
            JobTitle = "Yazılım Mühendisi",
            DepartmentId = 1,
            RoleId = Role.UserId
        };
    }

    public class ProfileValidatorTests
    {
        private readonly ProfileValidator _sut = new();

        [Fact]
        public void Accepts_ACompleteProfile()
        {
            _sut.Validate(ValidProfile()).IsValid.ShouldBeTrue();
        }

        [Fact]
        public void Rejects_ABlankFirstName()
        {
            ProfileEditRequestDto profile = ValidProfile();
            profile.FirstName = "";

            _sut.Validate(profile).Errors
                .ShouldContain(e => e.PropertyName == nameof(ProfileEditRequestDto.FirstName));
        }

        [Fact]
        public void Rejects_AMissingDepartment()
        {
            ProfileEditRequestDto profile = ValidProfile();
            profile.DepartmentId = 0;

            _sut.Validate(profile).Errors
                .ShouldContain(e => e.PropertyName == nameof(ProfileEditRequestDto.DepartmentId));
        }

        private static ProfileEditRequestDto ValidProfile() => new()
        {
            FirstName = "Ayşe",
            LastName = "Yılmaz",
            JobTitle = "Mühendis",
            DepartmentId = 1
        };
    }
}
