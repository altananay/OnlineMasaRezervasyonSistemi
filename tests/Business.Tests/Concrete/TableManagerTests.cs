using System.Linq.Expressions;
using Business.Concrete;
using DataAccess.Abstract;
using Entity.Concrete;
using Entity.DTOs;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Business.Tests.Concrete
{
    public class TableManagerTests
    {
        private readonly ITableDal _tableDal = Substitute.For<ITableDal>();
        private readonly TableManager _sut;

        public TableManagerTests()
        {
            _sut = new TableManager(_tableDal);
        }

        [Fact]
        public async Task GetTableDtosAsync_AsksForActiveRows()
        {
            _tableDal.GetTableDtosAsync(true, Arg.Any<CancellationToken>()).Returns([]);

            await _sut.GetTableDtosAsync();

            await _tableDal.Received(1).GetTableDtosAsync(true, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetInactiveTableDtosAsync_AsksForInactiveRows()
        {
            _tableDal.GetTableDtosAsync(false, Arg.Any<CancellationToken>()).Returns([]);

            await _sut.GetInactiveTableDtosAsync();

            await _tableDal.Received(1).GetTableDtosAsync(false, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetByOfficeIdAsync_FiltersByOfficeAndActiveOnly()
        {
            _tableDal.GetAllAsync(Arg.Any<Expression<Func<Table, bool>>>(), Arg.Any<CancellationToken>())
                .Returns([new Table { Id = 1, OfficeId = 3, Name = "M1", Code = "C1" }]);

            await _sut.GetByOfficeIdAsync(3);

            // The predicate must accept an active table in office 3 and reject both a
            // table in another office and an inactive one in the same office.
            await _tableDal.Received(1).GetAllAsync(
                Arg.Is<Expression<Func<Table, bool>>>(f =>
                    f != null &&
                    f.Compile()(new Table { OfficeId = 3, IsActive = true, Name = "x", Code = "y" }) &&
                    !f.Compile()(new Table { OfficeId = 9, IsActive = true, Name = "x", Code = "y" }) &&
                    !f.Compile()(new Table { OfficeId = 3, IsActive = false, Name = "x", Code = "y" })),
                Arg.Any<CancellationToken>());
        }
    }
}
