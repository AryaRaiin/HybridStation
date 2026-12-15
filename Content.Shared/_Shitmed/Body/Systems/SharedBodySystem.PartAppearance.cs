using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Robust.Shared.Prototypes;

namespace Content.Shared.Body;

public sealed partial class BodySystem
{
  [Dependency] private readonly SharedVisualBodySystem _visualBody = default!; // Shitmed

  /// <summary>
  /// Adds or removes a marking on one of a body part's visual organ layers.
  /// </summary>
  public void ModifyMarkings(EntityUid part,
    HumanoidVisualLayers layer,
    ProtoId<MarkingPrototype> markingId,
    bool remove = false)
  {
    if (!TryComp<VisualOrganMarkingsComponent>(part, out var visual))
      return;

    _visualBody.ModifyOrganMarking((part, visual), layer, markingId, remove);
  }
}
