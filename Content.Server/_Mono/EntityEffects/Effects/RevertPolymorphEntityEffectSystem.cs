using Content.Server.Polymorph.Components;
using Content.Server.Polymorph.Systems;
using Content.Shared.EntityEffects;
using Content.Shared.EntityEffects.Effects;

namespace Content.Server.EntityEffects.Effects;

// HS: This once existed on upstream, but has been removed. It's critical for Monolith's letoferol gameplay.

/// <inheritdoc cref="EntityEffectSystem{T,TEffect}"/>
public sealed partial class RevertPolymorphEntityEffectSystem : EntityEffectSystem<PolymorphedEntityComponent, RevertPolymorph>
{
    [Dependency] private readonly PolymorphSystem _polymorph = default!;

    protected override void Effect(Entity<PolymorphedEntityComponent> entity, ref EntityEffectEvent<RevertPolymorph> args)
    {
        _polymorph.Revert(entity.AsNullable());
    }
}
