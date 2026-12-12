using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class FreeWeaknessRecoveryContract
{
    internal static readonly ContractId Id = new("free-weakness-recovery");
    internal static readonly ContractActionKey Use = new(Id, new("use"));
    internal const string Counter = "premium_free_weakness_used";
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.FreeWeaknessRecovery,
        ServiceSlot: 5, Benefit: PremiumBenefit.FreeWeaknessRecovery,
        Actions: [new(Use.Action, [new(Counter, r => r.FreeWeaknessDailyLimit)], Counter)]);
}
