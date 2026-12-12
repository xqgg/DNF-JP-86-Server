using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class OverEquipmentContract
{
    internal static readonly ContractId Id = new("over-equipment");
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.OverEquipmentContract,
        InitializationName: "霸王之契约", SoldDirectly: true, Benefit: PremiumBenefit.EquipItemsEarly);
}
