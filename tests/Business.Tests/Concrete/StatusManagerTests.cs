using Business.Concrete;
using DataAccess.Abstract;
using Entity.Concrete;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Business.Tests.Concrete
{
    public class StatusManagerTests
    {
        private readonly IStatusDal _statusDal = Substitute.For<IStatusDal>();
        private readonly StatusManager _sut;

        public StatusManagerTests()
        {
            _sut = new StatusManager(_statusDal);
        }

        [Fact]
        public async Task GetAllAsync_ReturnsEveryStatus_Unfiltered()
        {
            List<Status> seeded =
            [
                new() { Id = Status.Pending, Name = "Pending" },
                new() { Id = Status.Approved, Name = "Approved" },
                new() { Id = Status.Cancelled, Name = "Cancelled" },
                new() { Id = Status.Completed, Name = "Completed" }
            ];
            _statusDal.GetAllAsync(cancellationToken: Arg.Any<CancellationToken>()).Returns(seeded);

            (await _sut.GetAllAsync()).Count.ShouldBe(4);

            // A lookup service must not apply a filter — every status is always returned.
            await _statusDal.Received(1).GetAllAsync(filter: null, Arg.Any<CancellationToken>());
        }
    }
}
