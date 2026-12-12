using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class CrystalContract
{
    internal static readonly ContractId Id = new("crystal");
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.CrystalContract,
        InitializationName: "晶之契约", SoldDirectly: true);
}
