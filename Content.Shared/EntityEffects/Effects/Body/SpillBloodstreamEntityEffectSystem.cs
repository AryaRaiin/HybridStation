using Content.Shared.Body;
using Content.Shared.Body.Components;

namespace Content.Shared.EntityEffects.Effects.Body;

/// <summary>
/// Spills all bloodstream solutions from this entity.
/// </summary>
/// <inheritdoc cref="EntityEffectSystem{T, TEffect}"/>
public sealed partial class SpillBloodstreamEntityEffectSystem : EntityEffectSystem<BloodstreamComponent, SpillBloodstream>
{
    [Dependency] private BloodstreamSystem _bloodstream = default!;

    protected override void Effect(Entity<BloodstreamComponent> entity, ref EntityEffectEvent<SpillBloodstream> args)
    {
        _bloodstream.SpillAllSolutions(entity.AsNullable());
    }
}

/// <inheritdoc cref="EntityEffect"/>
public sealed partial class SpillBloodstream : EntityEffectBase<SpillBloodstream>;
