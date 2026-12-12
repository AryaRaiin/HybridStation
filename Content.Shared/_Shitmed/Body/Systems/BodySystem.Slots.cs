using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared._Shitmed.Body.Part;

namespace Content.Shared.Body;

public sealed partial class BodySystem
{
    public const string PartSlotContainerIdPrefix = "part_slot_";
    public const string OrganSlotContainerIdPrefix = "organ_slot_";

    public static string GetPartSlotContainerId(string slotId) => PartSlotContainerIdPrefix + slotId;
    public static string GetOrganSlotContainerId(string slotId) => OrganSlotContainerIdPrefix + slotId;

    /// <summary>
    /// Gets the parent part and this part's slot ID, if it is attached to a part slot.
    /// </summary>
    public (EntityUid Parent, string Slot)? GetParentPartAndSlotOrNull(EntityUid uid)
    {
        if (!_container.TryGetContainingContainer((uid, null, null), out var container))
            return null;

        if (!container.ID.StartsWith(PartSlotContainerIdPrefix, StringComparison.Ordinal))
            return null;

        var slotId = container.ID[PartSlotContainerIdPrefix.Length..];
        var parent = container.Owner;

        if (!TryComp<BodyPartComponent>(parent, out var parentPart) || !parentPart.Children.ContainsKey(slotId))
            return null;

        return (parent, slotId);
    }

    /// <summary>
    /// Returns true if <paramref name="childId"/> is attached directly to <paramref name="parentId"/>.
    /// </summary>
    public bool PartHasChild(EntityUid parentId, EntityUid childId)
    {
        return GetParentPartAndSlotOrNull(childId) is { } parent && parent.Parent == parentId;
    }

    /// <summary>
    /// Gets the organs inserted into a part's organ slots.
    /// </summary>
    public IEnumerable<(EntityUid Id, OrganSlotInfoComponent Component)> GetPartOrgans(EntityUid partId, BodyPartComponent? part = null)
    {
        if (!Resolve(partId, ref part, logMissing: false))
            yield break;

        foreach (var slotId in part.Organs.Keys)
        {
            foreach (var organ in GetContained(partId, GetOrganSlotContainerId(slotId)))
            {
                if (TryComp<OrganSlotInfoComponent>(organ, out var info))
                    yield return (organ, info);
            }
        }
    }

    /// <summary>
    /// Gets the organs of a given component type inside a part.
    /// </summary>
    public bool TryGetBodyPartOrgans(
        EntityUid uid,
        Type type,
        [NotNullWhen(true)] out List<(EntityUid Id, OrganComponent Organ)>? organs,
        BodyPartComponent? part = null)
    {
        organs = null;

        if (!Resolve(uid, ref part, logMissing: false))
            return false;

        var list = new List<(EntityUid Id, OrganComponent Organ)>();
        foreach (var (id, _) in GetPartOrgans(uid, part))
        {
            if (EntityManager.HasComponent(id, type) && TryComp<OrganComponent>(id, out var organ))
                list.Add((id, organ));
        }

        if (list.Count == 0)
            return false;

        organs = list;
        return true;
    }

    public bool CanInsertOrgan(EntityUid partId, string slotId, BodyPartComponent? part = null)
    {
        return Resolve(partId, ref part, logMissing: false) && part.Organs.ContainsKey(slotId);
    }

    public bool CanInsertOrgan(EntityUid partId, OrganSlot slot, BodyPartComponent? part = null)
    {
        return CanInsertOrgan(partId, slot.Id, part);
    }

    public bool InsertOrgan(
        EntityUid partId,
        EntityUid organId,
        string slotId,
        BodyPartComponent? part = null,
        OrganComponent? organ = null)
    {
        if (!Resolve(organId, ref organ, logMissing: false)
            || !Resolve(partId, ref part, logMissing: false)
            || !CanInsertOrgan(partId, slotId, part))
        {
            return false;
        }

        if (!_container.TryGetContainer(partId, GetOrganSlotContainerId(slotId), out var container)
            || !_container.Insert(organId, container))
            return false;

        var info = EnsureComp<OrganSlotInfoComponent>(organId);
        info.SlotId = slotId;
        Dirty(organId, info);

        SetOrganBody(organId, GetPartBody(partId));
        return true;
    }

    /// <summary>
    /// Removes an organ if it is inside a body part.
    /// </summary>
    public bool RemoveOrgan(EntityUid organId, OrganComponent? organ = null)
    {
        if (!_container.TryGetContainingContainer((organId, null, null), out var container))
            return false;

        if (!HasComp<BodyPartComponent>(container.Owner)
            || !_container.Remove(organId, container))
            return false;

        SetOrganBody(organId, null);
        return true;
    }

    public bool TryCreateOrganSlot(
        EntityUid? parent,
        string slotId,
        [NotNullWhen(true)] out OrganSlot? slot,
        BodyPartComponent? part = null)
    {
        slot = null;

        if (parent is not { } uid || !Resolve(uid, ref part, logMissing: false) || part.Organs.ContainsKey(slotId))
            return false;

        var newSlot = new OrganSlot(slotId);
        part.Organs.Add(slotId, newSlot);
        _container.EnsureContainer<Container>(uid, GetOrganSlotContainerId(slotId));
        Dirty(uid, part);

        slot = newSlot;
        return true;
    }

    public bool TryCreatePartSlot(
        EntityUid? partId,
        string slotId,
        BodyPartType partType,
        [NotNullWhen(true)] out BodyPartSlot? slot,
        BodyPartComponent? part = null)
    {
        slot = null;

        if (partId is not { } uid || !Resolve(uid, ref part, logMissing: false) || part.Children.ContainsKey(slotId))
            return false;

        var newSlot = new BodyPartSlot(slotId, partType);
        part.Children.Add(slotId, newSlot);
        _container.EnsureContainer<ContainerSlot>(uid, GetPartSlotContainerId(slotId));
        Dirty(uid, part);

        slot = newSlot;
        return true;
    }

    public bool CanAttachToSlot(EntityUid parentId, string slotId, BodyPartComponent? parentPart = null)
    {
        return Resolve(parentId, ref parentPart, logMissing: false) && parentPart.Children.ContainsKey(slotId);
    }

    public bool AttachPart(
        EntityUid parentPartId,
        string slotId,
        EntityUid partId,
        BodyPartComponent? parentPart = null,
        BodyPartComponent? part = null)
    {
        return Resolve(parentPartId, ref parentPart, logMissing: false)
            && parentPart.Children.TryGetValue(slotId, out var slot)
            && AttachPart(parentPartId, slot, partId, parentPart, part);
    }

    public bool AttachPart(
        EntityUid parentPartId,
        BodyPartSlot slot,
        EntityUid partId,
        BodyPartComponent? parentPart = null,
        BodyPartComponent? part = null)
    {
        if (!Resolve(parentPartId, ref parentPart, logMissing: false)
            || !Resolve(partId, ref part, logMissing: false)
            || !CanAttachToSlot(parentPartId, slot.Id, parentPart))
            return false;

        if (!_container.TryGetContainer(parentPartId, GetPartSlotContainerId(slot.Id), out var container)
            || !_container.Insert(partId, container))
            return false;

        part.SlotId = slot.Id;
        Dirty(partId, part);
        SetOrganBody(partId, GetPartBody(parentPartId));
        return true;
    }

    public bool TrySetOrganUsed(EntityUid organId, bool used, OrganSlotInfoComponent? info = null)
    {
        if (!Resolve(organId, ref info, logMissing: false) || info.Used == used)
            return false;

        info.Used = used;
        Dirty(organId, info);
        return true;
    }

    /// <summary>
    /// Sets the owning body on an organ and every organ or part nested inside it.
    /// </summary>
    private void SetOrganBody(EntityUid uid, EntityUid? body)
    {
        if (TryComp<OrganComponent>(uid, out var organ))
        {
            organ.Body = body;
            Dirty(uid, organ);
        }

        if (!TryComp<BodyPartComponent>(uid, out var part))
            return;

        foreach (var slotId in part.Children.Keys)
        {
            foreach (var child in GetContained(uid, GetPartSlotContainerId(slotId)))
                SetOrganBody(child, body);
        }

        foreach (var slotId in part.Organs.Keys)
        {
            foreach (var child in GetContained(uid, GetOrganSlotContainerId(slotId)))
                SetOrganBody(child, body);
        }
    }
}
