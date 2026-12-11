using Content.Shared.DeviceLinking.Events;
using Content.Shared.Singularity.Components;
using Content.Shared.Singularity.EntitySystems;
using Content.Shared.Weapons.Ranged.Components;

namespace Content.Server.Singularity.EntitySystems;

/// <inheritdoc/>
public sealed partial class EmitterSystem : SharedEmitterSystem
{
    [SubscribeLocalEvent]
    private void OnSignalReceived(Entity<EmitterComponent> ent, ref SignalReceivedEvent args)
    {
        if (ent.Comp.SetTypePorts.TryGetValue(args.Port, out var boltType)
            && TryComp<NetworkPoweredAmmoProviderComponent>(ent, out var ammoProvider))
        {
            ammoProvider.Prototype = boltType;
            Dirty(ent, ammoProvider);
        }
    }
    // Mono START
    private void OnRefreshParts(EntityUid uid, EmitterComponent component, RefreshPartsEvent args)
    {
        var fireRateRating = args.PartRatings[component.MachinePartFireRate];

        component.FireInterval = component.BaseFireInterval * MathF.Pow(component.FireRateMultiplier, fireRateRating - 1);
        component.FireBurstDelayMin = component.BaseFireBurstDelayMin * MathF.Pow(component.FireRateMultiplier, fireRateRating - 1);
        component.FireBurstDelayMax = component.BaseFireBurstDelayMax * MathF.Pow(component.FireRateMultiplier, fireRateRating - 1);
    }

    private void OnUpgradeExamine(EntityUid uid, EmitterComponent component, UpgradeExamineEvent args)
    {
        args.AddPercentageUpgrade("emitter-component-upgrade-fire-rate", (float) (component.BaseFireInterval.TotalSeconds / component.FireInterval.TotalSeconds));
    }
    // Mono END
}

