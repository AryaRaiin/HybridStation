using Content.Shared._Shitmed.Body.Part;
using Content.Shared._Shitmed.Medical.Surgery.Tools;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Body;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Shitmed.Body.Part;

/// <summary>
/// Marks an organ entity as a body part. Hierarchy comes from <see cref="ParentOrganComponent"/>
/// and <see cref="ChildOrganComponent"/>, and the owning body from <see cref="OrganComponent.Body"/>.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(BodySystem))]
public sealed partial class BodyPartComponent : Component, ISurgeryToolComponent
{
    [DataField, AutoNetworkedField]
    public FixedPoint2 VitalDamage = 100;

    [DataField]
    public string ToolName { get; set; } = "A body part";

    [DataField]
    public string SlotId = "";

    [DataField, AutoNetworkedField]
    public bool? Used { get; set; } = null;

    [DataField]
    public float Speed { get; set; } = 1f;

    [DataField]
    public float MinIntegrity;

    [DataField, AutoNetworkedField]
    public bool CanSever = true;

    [DataField, AutoNetworkedField]
    public bool Enabled = true;

    [DataField]
    public bool CanEnable = true;

    [DataField]
    public bool CanAttachChildren = true;

    [DataField]
    public float HealingTime = 30;

    public float HealingTimer;

    [DataField]
    public float SelfHealingAmount = 5;

    [DataField]
    public string ContainerName { get; set; } = "part_slot";

    [DataField, AutoNetworkedField]
    public ItemSlot ItemInsertionSlot = new();

    [DataField, AutoNetworkedField]
    public string Species { get; set; } = "";

    [DataField, AutoNetworkedField]
    public float SeverIntegrity = 130;

    [DataField, AutoNetworkedField, AlwaysPushInheritance]
    public string? BaseLayerId;

    [DataField, AutoNetworkedField]
    public TargetIntegrity EnableIntegrity = TargetIntegrity.ModeratelyWounded;

    [DataField, AutoNetworkedField]
    public Dictionary<TargetIntegrity, float> IntegrityThresholds = new()
    {
        { TargetIntegrity.CriticallyWounded, 90 },
        { TargetIntegrity.HeavilyWounded, 75 },
        { TargetIntegrity.ModeratelyWounded, 60 },
        { TargetIntegrity.SomewhatWounded, 40 },
        { TargetIntegrity.LightlyWounded, 20 },
        { TargetIntegrity.Healthy, 10 },
    };

    [DataField, AutoNetworkedField]
    public BodyPartType PartType = BodyPartType.Other;

    /// <summary>
    /// Whether the owning body dies when this part is removed.
    /// </summary>
    [DataField("vital"), AutoNetworkedField]
    public bool IsVital;

    [DataField, AutoNetworkedField, AlwaysPushInheritance]
    public BodyPartSymmetry Symmetry = BodyPartSymmetry.None;

    /// <summary>
    /// Components ensured on the entity when this part is attached. Removed again on detach.
    /// </summary>
    [DataField, AlwaysPushInheritance]
    public ComponentRegistry? OnAdd;

    /// <summary>
    /// Components ensured on the entity when this part is removed.
    /// </summary>
    [DataField, AlwaysPushInheritance]
    public ComponentRegistry? OnRemove;

    [DataField, AutoNetworkedField]
    public Dictionary<string, BodyPartSlot> Children = new();

    [DataField, AutoNetworkedField]
    public Dictionary<string, OrganSlot> Organs = new();
}

[NetSerializable, Serializable, DataRecord]
public partial struct BodyPartSlot
{
  public string Id;
  public BodyPartType Type;

  public BodyPartSlot(string id, BodyPartType type)
  {
    Id = id;
    Type = type;
  }
};

[NetSerializable, Serializable, DataRecord]
public partial struct OrganSlot
{
  public string Id;

  public OrganSlot(string id)
  {
    Id = id;
  }
};
