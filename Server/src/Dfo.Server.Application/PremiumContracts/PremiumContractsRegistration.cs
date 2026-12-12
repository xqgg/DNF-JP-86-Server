using Dfo.Server.Application.PremiumContracts.Features;
using Microsoft.Extensions.DependencyInjection;

namespace Dfo.Server.Application.PremiumContracts;

internal static class PremiumContractsRegistration
{
    internal static ContractRegistry BuiltIn { get; } = new([
        OverEquipmentContract.Definition,
        ExpertSkillContract.Definition,
        LetheContract.Definition,
        GrowthContract.Definition,
        CrystalContract.Definition,
        FreeGoldCardContract.Definition,
        DoublePotContract.Definition,
        QuestHelperContract.Definition,
        DungeonBuffContract.Definition,
        AutoHpMpRecoveryContract.Definition,
        FreeWeaknessRecoveryContract.Definition,
        AutoRepairContract.Definition,
        FastPotContract.Definition,
    ]);

    internal static void Validate(ContractRegistry registry)
    {
        registry.ValidateServiceLayout();
        registry.RequireDisplay(FreeGoldCardContract.Use, 1);
        registry.RequireDisplay(DoublePotContract.Use, 2);
        registry.RequireDisplay(DungeonBuffContract.Use, 1);
        registry.RequireDisplay(FreeWeaknessRecoveryContract.Use, 1);
        registry.RequireDisplay(AutoRepairContract.Use, 1);
    }

    internal static void AddPremiumContracts(this IServiceCollection services)
    {
        services.AddPremiumContracts(BuiltIn);
    }

    internal static void AddPremiumContracts(this IServiceCollection services, ContractRegistry registry)
    {
        Validate(registry);
        services.AddSingleton(registry);
        foreach (var descriptor in registry.Contributions)
        {
            if (services.Any(x => x.ServiceType == descriptor.ServiceType && !x.IsKeyedService
                && x.ImplementationType == descriptor.ImplementationType))
                throw new InvalidOperationException($"Duplicate contract contribution {descriptor.ImplementationType}.");
            services.Add(descriptor);
        }
    }
}
