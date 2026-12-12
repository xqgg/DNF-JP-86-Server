using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class QuestHelperContract
{
    internal const string PuppetCheck = "quest_helper_puppets_checked";
    internal static readonly ContractId Id = new("quest-helper");
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.QuestHelper,
        ServiceSlot: 2, Benefit: PremiumBenefit.QuestItemDropBonus);
}
