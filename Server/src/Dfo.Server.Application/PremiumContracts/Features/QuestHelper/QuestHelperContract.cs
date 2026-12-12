using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.Benefits;
using Dfo.Server.Abstractions.PremiumContracts;
using Dfo.Server.Data.Accounts;
using Microsoft.Extensions.DependencyInjection;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class QuestHelperContract
{
    internal const string PuppetCheck = "quest_helper_puppets_checked";
    internal static readonly ContractId Id = new("quest-helper");
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.QuestHelper,
        ServiceSlot: 2, Benefit: PremiumBenefit.QuestItemDropBonus,
        Contributions: [ServiceDescriptor.Singleton<IGameplayBenefitSource<AccountId>, QuestHelperDropBenefits>()]);

    internal static ValueTask<bool> IsActiveAsync(IAccountPremiumServices account, CancellationToken ct) =>
        account.IsActiveAsync(Definition.Service, ct);
}
