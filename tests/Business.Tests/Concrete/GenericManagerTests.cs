using System.Linq.Expressions;
using Business.Concrete;
using Business.Exceptions;
using DataAccess.Abstract;
using Entity.Concrete;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Business.Tests.Concrete
{
    /// <summary>
    /// Exercised through OfficeManager, which adds nothing of its own — so what is
    /// asserted here is the shared GenericManager behaviour every entity inherits.
    /// </summary>
    public class GenericManagerTests
    {
        private readonly IOfficeDal _officeDal = Substitute.For<IOfficeDal>();
        private readonly OfficeManager _sut;

        public GenericManagerTests()
        {
            _sut = new OfficeManager(_officeDal);
        }

        [Fact]
        public async Task GetAllAsync_AsksForActiveRowsOnly()
        {
            _officeDal.GetAllAsync(Arg.Any<Expression<Func<Office, bool>>>(), Arg.Any<CancellationToken>())
                .Returns([new Office { Id = 1, Name = "Istanbul" }]);

            await _sut.GetAllAsync();

            await _officeDal.Received(1).GetAllAsync(
                Arg.Is<Expression<Func<Office, bool>>>(f => Matches(f, active: true) && !Matches(f, active: false)),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetInactiveAsync_AsksForDeactivatedRowsOnly()
        {
            _officeDal.GetAllAsync(Arg.Any<Expression<Func<Office, bool>>>(), Arg.Any<CancellationToken>())
                .Returns([]);

            await _sut.GetInactiveAsync();

            await _officeDal.Received(1).GetAllAsync(
                Arg.Is<Expression<Func<Office, bool>>>(f => Matches(f, active: false) && !Matches(f, active: true)),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsTheEntity_WhenItExists()
        {
            _officeDal.GetAsync(Arg.Any<Expression<Func<Office, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(new Office { Id = 3, Name = "Ankara" });

            (await _sut.GetByIdAsync(3)).Name.ShouldBe("Ankara");
        }

        [Fact]
        public async Task GetByIdAsync_Throws_WhenTheIdIsUnknown()
        {
            _officeDal.GetAsync(Arg.Any<Expression<Func<Office, bool>>>(), Arg.Any<CancellationToken>())
                .Returns((Office?)null);

            NotFoundException error = await Should.ThrowAsync<NotFoundException>(() => _sut.GetByIdAsync(404));

            error.EntityName.ShouldBe(nameof(Office));
            error.Id.ShouldBe(404);
            error.MessageKey.ShouldBe("Error_NotFound");
        }

        [Fact]
        public async Task DeactivateAsync_ClearsIsActive_RatherThanDeletingTheRow()
        {
            var office = new Office { Id = 3, Name = "Ankara", IsActive = true };
            _officeDal.GetAsync(Arg.Any<Expression<Func<Office, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(office);

            await _sut.DeactivateAsync(3);

            office.IsActive.ShouldBeFalse();
            await _officeDal.Received(1).UpdateAsync(office, Arg.Any<CancellationToken>());
            await _officeDal.DidNotReceive().DeleteAsync(Arg.Any<Office>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task ReactivateAsync_SetsIsActiveBack()
        {
            var office = new Office { Id = 3, Name = "Ankara", IsActive = false };
            _officeDal.GetAsync(Arg.Any<Expression<Func<Office, bool>>>(), Arg.Any<CancellationToken>())
                .Returns(office);

            await _sut.ReactivateAsync(3);

            office.IsActive.ShouldBeTrue();
        }

        [Fact]
        public async Task DeactivateAsync_Throws_WhenTheIdIsUnknown()
        {
            _officeDal.GetAsync(Arg.Any<Expression<Func<Office, bool>>>(), Arg.Any<CancellationToken>())
                .Returns((Office?)null);

            await Should.ThrowAsync<NotFoundException>(() => _sut.DeactivateAsync(404));
        }

        private static bool Matches(Expression<Func<Office, bool>>? filter, bool active)
        {
            ArgumentNullException.ThrowIfNull(filter);

            return filter.Compile()(new Office { Id = 1, IsActive = active });
        }
    }
}
