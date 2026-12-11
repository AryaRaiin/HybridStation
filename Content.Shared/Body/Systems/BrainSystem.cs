using Content.Shared.Body.Components;
using Content.Shared.Ghost.Components;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Pointing;
using Content.Server.Body.Components; // Shitmed
using Content.Shared._Shitmed.Body.Organ; // Shitmed

namespace Content.Shared.Body.Systems;

public sealed partial class BrainSystem : EntitySystem
{
    [Dependency] private SharedMindSystem _mindSystem = default!;
    [Dependency] private readonly SharedBodySystem _bodySystem = default!; // Shitmed

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BrainComponent, OrganGotInsertedEvent>((uid, _, args) => HandleMind(args.Target, uid));
        SubscribeLocalEvent<BrainComponent, OrganGotRemovedEvent>((uid, _, args) => HandleMind(uid, args.Target));
        SubscribeLocalEvent<BrainComponent, PointAttemptEvent>(OnPointAttempt);
    }

    // Shitmed Start
    private void HandleRemoval(EntityUid uid, BrainComponent brain, ref OrganRemovedFromBodyEvent args)
    {
        if (TerminatingOrDeleted(uid) || TerminatingOrDeleted(args.OldBody))
            return;

        brain.Active = false;
        if (!CheckOtherBrains(args.OldBody))
        {
            // Prevents revival, should kill the user within a given timespan too.
            EnsureComp<DebrainedComponent>(args.OldBody);
            HandleMind(uid, args.OldBody);
        }
    }

    private void HandleAddition(EntityUid uid, BrainComponent brain, ref OrganAddedToBodyEvent args)
    {
        if (TerminatingOrDeleted(uid) || TerminatingOrDeleted(args.Body))
            return;

        brain.Active = true;
        if (!CheckOtherBrains(args.Body))
        {
            RemComp<DebrainedComponent>(args.Body);
            HandleMind(args.Body, uid);
        }
    }
    // Shitmed End

    private void HandleMind(EntityUid newEntity, EntityUid oldEntity)
    {
        if (TerminatingOrDeleted(newEntity) || TerminatingOrDeleted(oldEntity))
            return;

        EnsureComp<MindContainerComponent>(newEntity);
        EnsureComp<MindContainerComponent>(oldEntity);

        var ghostOnMove = EnsureComp<GhostOnMoveComponent>(newEntity);
        ghostOnMove.MustBeDead = HasComp<MobStateComponent>(newEntity); // Don't ghost living players out of their bodies.

        if (!_mindSystem.TryGetMind(oldEntity, out var mindId, out var mind))
            return;

        _mindSystem.TransferTo(mindId, newEntity, mind: mind);
    }

    // Shitmed Start
    private bool CheckOtherBrains(EntityUid entity)
    {
        if (!TryComp<BodyComponent>(entity, out var body))
            return false;

        if (HasComp<BrainComponent>(entity))
            return true;

        foreach (var (organ, _) in _bodySystem.GetBodyOrgans(entity, body))
        {
            if (TryComp<BrainComponent>(organ, out var brain) && brain.Active)
                return true;
        }

        return false;
    }
    // Shitmed End

    private void OnPointAttempt(Entity<BrainComponent> ent, ref PointAttemptEvent args)
    {
        args.Cancel();
    }
}
