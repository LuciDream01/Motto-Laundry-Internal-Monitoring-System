using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MottoLaundry.Models;
using MottoLaundry.Repository;

namespace MottoLaundry.Services
{
    public class ReportPeriodService
    {
        private readonly IOrderRepository _repository;

        public ReportPeriodService()
            : this(new OrderRepository())
        {
        }

        public ReportPeriodService(IOrderRepository repository)
        {
            _repository = repository ??
                throw new ArgumentNullException(nameof(repository));
        }

        public Task<List<EmployeePerformanceModel>> GetEmployeePerformanceAsync(
            DateTime periodStart,
            DateTime periodEnd)
        {
            return _repository.GetEmployeePerformanceAsync(periodStart, periodEnd);
        }
    }
}
