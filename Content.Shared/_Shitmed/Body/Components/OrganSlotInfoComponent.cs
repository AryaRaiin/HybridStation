using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Shitmed.Body.Part;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class OrganSlotInfoComponent : Component
{
    [DataField, AutoNetworkedField]
    public string SlotId = "";

    [DataField, AutoNetworkedField]
    public bool? Used;

    [DataField, AutoNetworkedField]
    public EntityUid? OriginalBody;

    [DataField, AlwaysPushInheritance]
    public ComponentRegistry? OnAdd;

    [DataField, AlwaysPushInheritance]
    public ComponentRegistry? OnRemove;
}
