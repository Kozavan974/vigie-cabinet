using Vigie.Core.Budget;

namespace Vigie.Service.Budget;

public interface ISondeMetriquesBudget
{
    FaitsBudget Lire();
}
