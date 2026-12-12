using Robust.Shared.Serialization;

namespace Content.Shared._Shitmed.Body.Part;

/// <summary>
///     Defines which side of the body a body part is on.
/// </summary>
[Serializable, NetSerializable]
public enum BodyPartSymmetry
{
  None = 0,
  Left,
  Right
}
