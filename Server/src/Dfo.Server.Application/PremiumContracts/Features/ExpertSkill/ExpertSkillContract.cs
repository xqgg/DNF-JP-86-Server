using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts.Features;

internal static class ExpertSkillContract
{
    internal static readonly ContractId Id = new("expert-skill");
    internal static readonly ContractDefinition Definition = new(Id, PremiumServiceType.ExpertSkillContract,
        InitializationName: "达人之契约", SoldDirectly: true, Benefit: PremiumBenefit.LearnSkillsEarly);
}
