
using Content.Shared.Blocking.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Item.ItemToggle.Components; // Mono
using Content.Shared._Mono.Blocking; // Mono
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;

namespace Content.Shared.Blocking;

public sealed partial class BlockingSystem : SharedBlockingSystem // Mono
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    [SubscribeLocalEvent]
    private void OnParentChanged(Entity<BlockingUserComponent> entity, ref EntParentChangedMessage args)
    {
        UserStopBlocking(entity);
    }

    [SubscribeLocalEvent]
    private void OnInsertAttempt(Entity<BlockingUserComponent> entity, ref ContainerGettingInsertedAttemptEvent args)
    {
        UserStopBlocking(entity);
    }

    [SubscribeLocalEvent]
    private void OnAnchorChanged(Entity<BlockingUserComponent> entity, ref AnchorStateChangedEvent args)
    {
        if (args.Anchored)
            return;

        UserStopBlocking(entity);
    }

    [SubscribeLocalEvent]
    private void OnUserDamageModified(Entity<BlockingUserComponent> entity, ref DamageModifyEvent args)
    {
        // Mono: Require an activated toggle and a valid blocking component.
        if (entity.Comp.BlockingItem is not { } item)
            return;

        if (!TryComp<ItemToggleComponent>(item, out var toggleComponent) || !toggleComponent.Activated)
            return;

        if (!_blockQuery.TryComp(item, out var blocking))
            return;

        if (args.Damage.GetTotal() <= 0)
            return;

        // A shield should only block damage it can itself absorb.
        if (!TryComp<DamageableComponent>(item, out var dmgComp))
            return;

        var blockFraction = blocking.IsRaised
            ? blocking.ActiveBlockFraction
            : blocking.PassiveBlockFraction;

        blockFraction = Math.Clamp(blockFraction, 0, 1);

        // Damage the shield attempts to absorb.
        var split = args.OriginalDamage * blockFraction;

        // Goob: Preserve armor penetration when damaging the shield.
        _damageable.TryChangeDamage(
            (item, dmgComp),
            split,
            armorPenetration: args.ArmorPenetration);

        // Upstream: Calculate damage that passes through the shield's
        // own damage modifiers.
        var modifier = GetBlockingModifier((item, blocking));

        // Goob: Preserve armor penetration when calculating blowthrough.
        var blowthrough = DamageSpecifier.ApplyModifierSet(
            split,
            DamageSpecifier.PenetrateArmor(modifier, args.ArmorPenetration));

        args.Damage *= 1f - blockFraction;
        args.Damage += blowthrough;

        if (blocking.IsRaised && !args.Damage.Equals(args.OriginalDamage))
            _audio.PlayPvs(blocking.BlockSound, entity);
    }

    [SubscribeLocalEvent]
    private void OnEntityTerminating(Entity<BlockingUserComponent> entity, ref EntityTerminatingEvent args)
    {
        if (!_blockQuery.TryComp(entity.Comp.BlockingItem, out var blockComponent))
            return;

        StopBlocking((entity.Comp.BlockingItem.Value, blockComponent), entity.Owner);
    }

    [SubscribeLocalEvent]
    private void OnDamageModified(Entity<BlockingComponent> entity, ref DamageModifyEvent args)
    {
        // Preserve the shield's own passive/active damage resistance.
        var modifier = entity.Comp.IsRaised
            ? entity.Comp.ActiveBlockModifier ?? entity.Comp.PassiveBlockModifier
            : entity.Comp.PassiveBlockModifier;

        args.Damage = DamageSpecifier.ApplyModifierSet(args.Damage, modifier);
    }

    /// <summary>
    /// Check for the shield and have the user stop blocking.
    /// Used where you'd like the user to stop blocking, but also don't want
    /// to remove the <see cref="BlockingUserComponent"/>.
    /// </summary>
    /// <param name="entity">The user blocking.</param>
    private void UserStopBlocking(Entity<BlockingUserComponent> entity)
    {
        if (!_blockQuery.TryComp(entity.Comp.BlockingItem, out var blockComponent))
            return;

        LowerShield((entity.Comp.BlockingItem.Value, blockComponent), entity.Owner);
    }
}
