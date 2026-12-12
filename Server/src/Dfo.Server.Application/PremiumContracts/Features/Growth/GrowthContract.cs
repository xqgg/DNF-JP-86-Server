using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class GrowthContract
{
    internal static readonly ContractId Id = new("growth");
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.GrowthContract,
        InitializationName: "成长之契约", SoldDirectly: true);
}
