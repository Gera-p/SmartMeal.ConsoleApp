using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SmartMeal.Contracts
{
    public interface IMealService
    {
        Task<Result<Dish[]>> GetDishesAsync(CancellationToken ct = default);
        Task<Result<string>> SubmitOrderAsync(Order order, CancellationToken ct = default);
    }
}
