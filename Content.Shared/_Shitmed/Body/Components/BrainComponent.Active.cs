namespace Content.Shared.Body.Components;

public sealed partial class BrainComponent
{
  /// <summary>
  ///     Shitmed Change: Is this brain currently controlling the entity?
  /// </summary>
  [DataField]
  public bool Active = true;

  /// <summary>
  ///     Sets whether this brain is currently inside a body and functioning.
  /// </summary>
  public void SetActive(bool active)
  {
    Active = active;
  }
}
