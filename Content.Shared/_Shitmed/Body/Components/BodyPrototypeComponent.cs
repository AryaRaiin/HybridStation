using Content.Shared._Shitmed.Body.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Shitmed.Body.Components;

/// <summary>
/// The body template this entity was built from. Used by surgery conditions and body rejuvenation.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BodyPrototypeComponent : Component
{
  [DataField, AutoNetworkedField]
  public ProtoId<BodyPrototype>? Prototype;
}
