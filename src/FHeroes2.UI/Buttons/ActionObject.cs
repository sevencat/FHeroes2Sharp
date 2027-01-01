namespace FHeroes2.UI.Buttons;

/// <summary>
/// Minimal observer base for the button widgets, the equivalent of <c>fheroes2::ActionObject</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_base.h:26-54</c>).
/// </summary>
public abstract class ActionObject
{
    private ActionObject? _receiver;

    public void Subscribe(ActionObject receiver) => _receiver = receiver;

    public void Unsubscribe() => _receiver = null;

    protected void NotifySubscriber() => _receiver?.OnSenderUpdate(this);

    /// <summary><c>ActionObject::senderUpdate( const ActionObject * )</c> (ui_base.cpp: the default is empty).</summary>
    internal virtual void OnSenderUpdate(ActionObject sender)
    {
    }
}
