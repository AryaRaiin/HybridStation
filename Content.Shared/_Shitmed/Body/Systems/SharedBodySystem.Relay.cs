using Content.Shared._Goobstation.DoAfter;
using Content.Shared._Shitmed.Body.Part;

namespace Content.Shared.Body;

public sealed partial class BodySystem
{
    private void InitializePartRelay()
    {
        SubscribeLocalEvent<BodyComponent, GetDoAfterDelayMultiplierEvent>(RelayPartEventToBody);
    }

    protected void RelayPartEventToBody<T>(EntityUid uid, BodyComponent component, T args) where T : IBodyPartRelayEvent
    {
      RelayPartEvent((uid, component), ref args);
    }

    public void RelayPartEvent<T>(Entity<BodyComponent> body, ref T args) where T : IBodyPartRelayEvent
    {
        // this copies the by-ref event if it is a struct
        var ev = new BodyPartRelayedEvent<T>(args);
        foreach (var part in GetBodyChildrenOfType(body.Owner, args.TargetBodyPart, body.Comp))
        {
            RaiseLocalEvent(part.Id, ev);
        }

        // and now we copy it back
        args = ev.Args;
    }
}

public sealed class BodyPartRelayedEvent<TEvent> : EntityEventArgs
{
    public TEvent Args;

    public BodyPartRelayedEvent(TEvent args)
    {
        Args = args;
    }
}

/// <summary>
///     Events that should be relayed to body parts should implement this interface.
/// </summary>
public interface IBodyPartRelayEvent
{
    /// <summary>
    ///     What body part should this event be relayed to, if any?
    /// </summary>
    public BodyPartType TargetBodyPart { get; }
}
