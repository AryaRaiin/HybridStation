using System.Linq;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Chemistry;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Explosion.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Content.Shared.Body.Systems;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Components;
using Content.Shared.Radiation.Events;
using Content.Shared.Rejuvenate;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Shared.Damage.Systems;

public sealed partial class DamageableSystem : EntitySystem
{
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly INetManager _netMan = default!;
    [Dependency] private readonly MobThresholdSystem _mobThreshold = default!;
    [Dependency] private readonly IConfigurationManager _config = default!;
    [Dependency] private readonly SharedChemistryGuideDataSystem _chemistryGuideData = default!;
    [Dependency] private readonly SharedExplosionSystem _explosion = default!;
    [Dependency] private readonly SharedBodySystem _bodySystem = default!; // Shitmed
    [Dependency] private readonly IRobustRandom _random = default!; // Shitmed
    [Dependency] private readonly IGameTiming _timing = default!; // Shitmed

    [Dependency] private readonly EntityQuery<AppearanceComponent> _appearanceQuery = default!;
    [Dependency] private readonly EntityQuery<DamageableComponent> _damageableQuery = default!;
    [Dependency] private readonly EntityQuery<InjurableComponent> _injurableQuery = default!;

    public float UniversalAllDamageModifier { get; private set; } = 1f;
    public float UniversalAllHealModifier { get; private set; } = 1f;
    public float UniversalMeleeDamageModifier { get; private set; } = 1f;
    public float UniversalProjectileDamageModifier { get; private set; } = 1f;
    public float UniversalHitscanDamageModifier { get; private set; } = 1f;
    public float UniversalReagentDamageModifier { get; private set; } = 1f;
    public float UniversalReagentHealModifier { get; private set; } = 1f;
    public float UniversalExplosionDamageModifier { get; private set; } = 1f;
    public float UniversalThrownDamageModifier { get; private set; } = 1f;
    public float UniversalTopicalsHealModifier { get; private set; } = 1f;
    public float UniversalMobDamageModifier { get; private set; } = 1f;

    private Dictionary<ProtoId<DamageContainerPrototype>, HashSet<ProtoId<DamageTypePrototype>>> _supportedTypesByContainer = new();

    /// <summary>
    ///     If the damage in a DamageableComponent was changed this function should be called.
    /// </summary>
    /// <remarks>
    ///     This updates cached damage information, flags the component as dirty, and raises a damage changed event.
    ///     The damage changed event is used by other systems, such as damage thresholds.
    /// </remarks>
    private void OnEntityDamageChanged(
        Entity<DamageableComponent> ent,
        DamageSpecifier? damageDelta = null,
        bool interruptsDoAfters = true,
        EntityUid? origin = null
    )
    {
        ent.Comp.Damage.GetDamagePerGroup(ProtoMan, ent.Comp.DamagePerGroup);
        ent.Comp.TotalDamage = ent.Comp.Damage.GetTotal();
        Dirty(ent);

        if (damageDelta != null && _appearanceQuery.TryGetComponent(ent, out var appearance))
        {
            _appearance.SetData(
                ent,
                DamageVisualizerKeys.DamageUpdateGroups,
                new DamageVisualizerGroupData(ent.Comp.DamagePerGroup.Keys.ToList()),
                appearance
            );

            if (ent.Comp.Displacement != null)
            {
                _appearance.SetData(
                    ent,
                    DamageVisualizerKeys.Displacement,
                    ent.Comp.Displacement.Value.Id,
                    appearance
                );
            }
            else
            {
                _appearance.RemoveData(ent, DamageVisualizerKeys.Displacement);
            }
        }

        // TODO DAMAGE
        // byref struct event.
        RaiseLocalEvent(ent, new DamageChangedEvent(ent.Comp, damageDelta, interruptsDoAfters, origin));
    }

    /// <summary>
    /// Goes through an entity damage's and saves them inside a dictionary if the value is higher than 0
    /// The dictionary is structured with a string for the name of the damage type, and a FixedPoint2 for the numeric damage value
    /// </summary>
    public Dictionary<ProtoId<DamageTypePrototype>, FixedPoint2> GetDamages(Dictionary<ProtoId<DamageGroupPrototype>, FixedPoint2> damagePerGroup, DamageSpecifier damage)
    {
        var damageTypes = new Dictionary<ProtoId<DamageTypePrototype>, FixedPoint2>();

        foreach (var (damageGroupId, _) in damagePerGroup)  //go through each group
        {
            var group = ProtoMan.Index<DamageGroupPrototype>(damageGroupId);  //get group
            foreach (var type in group.DamageTypes) //go through each type inside that group
            {
                if (!damage.DamageDict.TryGetValue(type, out var damageValue) || damageValue == 0) //get value and make sure it isn't 0
                    continue;

                damageTypes.Add(type, damageValue);
            }
        }
        return damageTypes;
    }

    /// <summary>
    ///     Applies damage specified via a <see cref="DamageSpecifier"/>.
    /// </summary>
    public DamageSpecifier? TryChangeDamage(
        EntityUid? uid,
        DamageSpecifier damage,
        bool ignoreResistances = false,
        bool interruptsDoAfters = true,
        DamageableComponent? damageable = null,
        EntityUid? origin = null,
        bool? canSever = true,
        bool? canEvade = false,
        float? partMultiplier = 1.00f,
        TargetBodyPart? targetPart = null)
    {
        if (!uid.HasValue || !_damageableQuery.Resolve(uid.Value, ref damageable, false))
        {
            // TODO BODY SYSTEM pass damage onto body system
            return null;
        }

        if (damage.Empty)
        {
            return damage;
        }

        var before = new BeforeDamageChangedEvent(damage, origin, TargetPart: targetPart); // Shitmed
        RaiseLocalEvent(uid.Value, ref before);

        if (before.Cancelled)
            return null;

        // Shitmed Change Start
        var partDamage = new TryChangePartDamageEvent(damage, origin, TargetPart: targetPart,
            CanSever: canSever ?? true, CanEvade: canEvade ?? false, PartMultiplier: partMultiplier ?? 1.00f); // Shitmed
        RaiseLocalEvent(uid.Value, ref partDamage);

        if (partDamage.Evaded || partDamage.Cancelled)
            return null;

        // Shitmed Change End
        // Apply resistances
        if (!ignoreResistances)
        {
            if (damageable.DamageModifierSetId != null &&
                ProtoMan.TryIndex<DamageModifierSetPrototype>(damageable.DamageModifierSetId, out var modifierSet))
            {
                // TODO DAMAGE PERFORMANCE
                // use a local private field instead of creating a new dictionary here..
                // TODO: We need to add a check to see if the given armor covers the targeted part (if any) to modify or not.
                damage = DamageSpecifier.ApplyModifierSet(damage, modifierSet);
            }

            var ev = new DamageModifyEvent(damage, origin, targetPart: targetPart); // Shitmed
            RaiseLocalEvent(uid.Value, ev);
            damage = ev.Damage;

            if (damage.Empty)
            {
                return damage;
            }
        }

        // TODO DAMAGE PERFORMANCE
        // Consider using a local private field instead of creating a new dictionary here.
        // Would need to check that nothing ever tries to cache the delta.
        var delta = new DamageSpecifier();
        delta.DamageDict.EnsureCapacity(damage.DamageDict.Count);

        var dict = damageable.Damage.DamageDict;
        foreach (var (type, value) in damage.DamageDict)
        {
            // CollectionsMarshal my beloved.
            if (!dict.TryGetValue(type, out var oldValue))
                continue;

            var newValue = FixedPoint2.Max(FixedPoint2.Zero, oldValue + value);
            if (newValue == oldValue)
                continue;

            dict[type] = newValue;
            delta.DamageDict[type] = newValue - oldValue;
        }

        if (delta.DamageDict.Count > 0)
            OnEntityDamageChanged((uid.Value, damageable), delta, interruptsDoAfters, origin);// Shitmed

        return delta;
    }

    /// <summary>
    ///     Shitmed: sets damage on an entity and, if it has targeting, on each of its body parts.
    /// </summary>
    public void SetAllDamage(EntityUid uid, DamageableComponent component, FixedPoint2 newValue)
    {
        foreach (var type in component.Damage.DamageDict.Keys)
        {
            component.Damage.DamageDict[type] = newValue;
        }

        // Setting damage does not count as 'dealing' damage, even if it is set to a larger value, so we pass an
        // empty damage delta.
        OnEntityDamageChanged((uid, component), new DamageSpecifier()); // shitmed

        // Shitmed Change Start
        if (HasComp<TargetingComponent>(uid))
        {
            foreach (var (part, _) in _bodySystem.GetBodyChildren(uid))
            {
                if (!TryComp(part, out DamageableComponent? damageComp))
                    continue;

                SetAllDamage(part, damageComp, newValue);
            }
        }
        // Shitmed Change End
    }

    public void SetDamageModifierSetId(EntityUid uid, string damageModifierSetId, DamageableComponent? comp = null)
    {
        if (!_damageableQuery.Resolve(uid, ref comp))
            return;

        comp.DamageModifierSetId = damageModifierSetId;
        Dirty(uid, comp);
    }

    public void CopyComponent(Entity<DamageableComponent?> entity, EntityUid clone)
    {
        if (!Resolve(entity, ref entity.Comp, false))
            return;

        // Don't clone current damage values.
        var cloneComp = EnsureComp<DamageableComponent>(clone);
        cloneComp.Displacement = entity.Comp.Displacement;
        cloneComp.DamageModifierSetId = entity.Comp.DamageModifierSetId;
        cloneComp.RadiationDamageTypeIDs = new (entity.Comp.RadiationDamageTypeIDs);
        Dirty(clone, cloneComp);
    }
}