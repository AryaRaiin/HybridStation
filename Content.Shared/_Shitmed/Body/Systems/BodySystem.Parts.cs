using System;
using System.Collections.Generic;
using System.Linq;
using Content.Shared._Shitmed.Body.Events;
using Content.Shared._Shitmed.Body.Part;
using Content.Shared.Inventory;

namespace Content.Shared.Body;

public sealed partial class BodySystem
{
    /// <summary>
    /// Gets every body part in a body by walking the part tree from the body's root container.
    /// </summary>
    public IEnumerable<(EntityUid Id, BodyPartComponent Component)> GetBodyChildren(
        EntityUid bodyId,
        BodyComponent? body = null)
    {
        if (!Resolve(bodyId, ref body, logMissing: false) || body.Organs is not { } root)
            yield break;

        foreach (var ent in root.ContainedEntities.ToArray())
        {
            foreach (var part in GetPartTree(ent))
                yield return part;
        }
    }

    private IEnumerable<(EntityUid Id, BodyPartComponent Component)> GetPartTree(EntityUid uid)
    {
        if (!TryComp<BodyPartComponent>(uid, out var part))
            yield break;

        yield return (uid, part);

        foreach (var slotId in part.Children.Keys)
        {
            foreach (var child in GetContained(uid, GetPartSlotContainerId(slotId)))
            {
                foreach (var sub in GetPartTree(child))
                    yield return sub;
            }
        }
    }

    private IEnumerable<EntityUid> GetContained(EntityUid uid, string containerId)
    {
        if (!_container.TryGetContainer(uid, containerId, out var container))
            return Array.Empty<EntityUid>();

        return container.ContainedEntities.ToArray();
    }

    public IEnumerable<(EntityUid Id, BodyPartComponent Component)> GetBodyChildrenOfType(
        EntityUid bodyId,
        BodyPartType type,
        BodyComponent? body = null,
        BodyPartSymmetry? symmetry = null)
    {
        foreach (var part in GetBodyChildren(bodyId, body))
        {
            if (part.Component.PartType == type
                && (symmetry == null || part.Component.Symmetry == symmetry))
                yield return part;
        }
    }

    public int GetBodyPartCount(EntityUid bodyId, BodyPartType partType)
    {
        return GetBodyChildrenOfType(bodyId, partType).Count();
    }

    /// <summary>
    /// Returns true if <paramref name="bodyId"/> owns <paramref name="partId"/>.
    /// </summary>
    public bool BodyHasChild(EntityUid bodyId, EntityUid partId)
    {
        return TryComp<OrganComponent>(partId, out var organ) && organ.Body == bodyId;
    }

    private bool TryGetPartSlotContainerName(BodyPartType partType, out HashSet<string> containerNames)
    {
        containerNames = partType switch
        {
            BodyPartType.Hand => new() { "gloves" },
            BodyPartType.Foot => new() { "shoes" },
            BodyPartType.Head => new() { "eyes", "ears", "head", "mask" },
            _ => new()
        };
        return containerNames.Count > 0;
    }

    /// <summary>
    /// Drops clothing in the slots this part covers, if it is the body's last part of its type.
    /// </summary>
    public void DropSlotContents(Entity<BodyPartComponent> partEnt)
    {
        var body = GetPartBody(partEnt);
        if (body is { } bodyUid
            && TryComp<InventoryComponent>(bodyUid, out var inventory) // Prevent error for non-humanoids
            && GetBodyPartCount(bodyUid, partEnt.Comp.PartType) == 1
            && TryGetPartSlotContainerName(partEnt.Comp.PartType, out var containerNames))
        {
            foreach (var containerName in containerNames)
                _inventory.DropSlotContents(bodyUid, containerName, inventory);
        }
    }

    private void OnAmputateAttempt(Entity<BodyPartComponent> partEnt, ref AmputateAttemptEvent args)
    {
        DropPart(partEnt);
    }
}
