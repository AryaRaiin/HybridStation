using Content.Shared.Polymorph;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype;

namespace Content.Shared.EntityEffects.Effects;

// HS: This once existed on upstream, but has been removed. It's critical for Monolith's letoferol gameplay.

/// <inheritdoc cref="EntityEffect"/>
public sealed partial class RevertPolymorph : EntityEffectBase<RevertPolymorph>
{
    /// <summary>
    ///     Unused by the effect; kept so existing YAML still loads.
    /// </summary>
    [DataField("prototype", customTypeSerializer: typeof(PrototypeIdSerializer<PolymorphPrototype>))]
    public string PolymorphPrototype { get; set; } = default!;

    public override string EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => Loc.GetString("entity-effect-guidebook-revert-polymorph", ("chance", Probability));
}
