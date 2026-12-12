using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class LetheContract
{
    internal static readonly ContractId Id = new("lethe");
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.LetheContract,
        InitializationName: "遗忘之契约", SoldDirectly: false);
}
