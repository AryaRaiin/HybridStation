using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Shared.Body;

public abstract partial class SharedVisualBodySystem
{
  /// <summary>
  /// Adds or removes a marking on a visual organ's layer. Owned here so the organ component is only written by its own system.
  /// </summary>
  public void ModifyOrganMarking(Entity<VisualOrganMarkingsComponent> organ,
    HumanoidVisualLayers layer,
    ProtoId<MarkingPrototype> markingId,
    bool remove = false)
  {
    if (!organ.Comp.MarkingData.Layers.Contains(layer))
      return;

    var markings = organ.Comp.Markings;
    if (!markings.TryGetValue(layer, out var list))
    {
      list = new List<Marking>();
      markings[layer] = list;
    }

    if (remove)
    {
      list.RemoveAll(m => (string) m.MarkingId == markingId);
    }
    else
    {
      if (!_marking.TryGetMarking(new Marking(markingId, new List<Color>()), out var proto))
        return;

      // Skin and eye colors come from the body profile, so they're null here.
      var colors = MarkingColoring.GetMarkingLayerColors(proto, null, null, list);
      list.Add(new Marking(markingId, colors));
    }

    Dirty(organ);
  }
}
