using Content.Shared.Construction.Prototypes;
using Content.Shared.DeviceLinking;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared.Singularity.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class EmitterComponent : Component
{

    [DataField]
    public List<EntProtoId> SelectableTypes = new();

    /// <summary>
    /// Map of signal ports to entity prototype IDs of the entity that will be fired.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<SinkPortPrototype>, EntProtoId> SetTypePorts = new();

    // UNKNOWN START
    /// <summary>
    /// The base amount of time between each shot during a burst.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan BaseFireInterval = TimeSpan.FromSeconds(2);
    /// <summary>

    /// The base minimum delay between shot bursts.
    /// Used for machine part rating calculations.
    /// </summary>
    [DataField]
    public TimeSpan BaseFireBurstDelayMin = TimeSpan.FromSeconds(4);

    /// <summary>
    /// The base maximum delay between shot bursts.
    /// Used for machine part rating calculations.
    /// </summary>
    [DataField]
    public TimeSpan BaseFireBurstDelayMax = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The multiplier for the base delay between shot bursts as well as
    /// the fire interval
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float FireRateMultiplier = 0.8f;

    /// <summary>
    /// The machine part that affects burst delay.
    /// </summary>
    [DataField]
    public ProtoId<MachinePartPrototype> MachinePartFireRate = "Capacitor";
    // UNKNOWN END
}
