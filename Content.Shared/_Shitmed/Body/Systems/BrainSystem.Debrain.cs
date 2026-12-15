using System.Linq;
using Content.Shared.Body.Components;
using Content.Shared._Shitmed.Body.Organ;

namespace Content.Shared.Body.Systems;

public sealed partial class BrainSystem
{
  [Dependency] private readonly BodySystem _bodySystem = default!;

  private void InitializeDebrain()
  {
    SubscribeLocalEvent<BodyComponent, OrganInsertedIntoEvent>(OnOrganInserted);
    SubscribeLocalEvent<BodyComponent, OrganRemovedFromEvent>(OnOrganRemoved);
  }

  private void OnOrganRemoved(Entity<BodyComponent> ent, ref OrganRemovedFromEvent args)
  {
    if (!TryComp<BrainComponent>(args.Organ, out var brain) || TerminatingOrDeleted(ent))
      return;

    brain.SetActive(false);
    if (!CheckOtherBrains(ent))
      EnsureComp<DebrainedComponent>(ent);
  }

  private void OnOrganInserted(Entity<BodyComponent> ent, ref OrganInsertedIntoEvent args)
  {
    if (!TryComp<BrainComponent>(args.Organ, out var brain) || TerminatingOrDeleted(ent))
      return;

    brain.SetActive(true);
    if (!CheckOtherBrains(ent))
      RemComp<DebrainedComponent>(ent);
  }

  private bool CheckOtherBrains(Entity<BodyComponent> body)
  {
    if (HasComp<BrainComponent>(body))
      return true;

    return _bodySystem.TryGetOrgansWithComponent<BrainComponent>(body, out var brains)
           && brains.Any(brain => brain.Comp.Active);
  }
}
