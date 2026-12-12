using Robust.Shared.Serialization;

namespace Content.Shared._Shitmed.Body.Part;

/// <summary>
///     Defines the type of a body part. Parts are represented as organs with a matching category.
/// </summary>
[Serializable, NetSerializable]
public enum BodyPartType
{
  Other = 0,
  Torso,
  Head,
  Arm,
  Hand,
  Leg,
  Foot,
  Tail
}
