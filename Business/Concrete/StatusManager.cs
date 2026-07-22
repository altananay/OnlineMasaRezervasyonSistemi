using Business.Abstract;
using DataAccess.Abstract;
using Entity.Concrete;

namespace Business.Concrete
{
    public class StatusManager : IStatusService
    {
        private readonly IStatusDal _statusDal;

        public StatusManager(IStatusDal statusDal)
        {
            _statusDal = statusDal;
        }

        public Task<List<Status>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return _statusDal.GetAllAsync(cancellationToken: cancellationToken);
        }
    }
}
