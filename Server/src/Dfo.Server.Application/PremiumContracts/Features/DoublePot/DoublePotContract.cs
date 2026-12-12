using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class DoublePotContract
{
    internal static readonly ContractId Id = new("double-pot");
    internal static readonly ContractActionKey Use = new(Id, new("use"));
    internal const string Counter = "lottery_double_reward_used";
    internal const string TotalCounter = "lottery_double_reward_total_used";
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.DoublePot,
        ServiceSlot: 1, Benefit: PremiumBenefit.DoublePot,
        Actions: [new(Use.Action, [new(Counter, r => r.DoublePotDailyLimit),
            new(TotalCounter, r => r.DoublePotTotalDailyLimit)], Counter)]);
}
