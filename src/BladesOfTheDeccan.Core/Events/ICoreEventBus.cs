namespace BladesOfTheDeccan.Core.Events;

using System;

/// <summary>Contract for a synchronous, engine-independent event bus.</summary>
public interface ICoreEventBus
{
    /// <summary>Subscribes a handler to an event type.</summary>
    /// <typeparam name="TEvent">Event payload type.</typeparam>
    /// <param name="handler">Handler to invoke when the event is published.</param>
    void Subscribe<TEvent>(Action<TEvent> handler);

    /// <summary>Removes a previously subscribed handler.</summary>
    /// <typeparam name="TEvent">Event payload type.</typeparam>
    /// <param name="handler">Handler to remove.</param>
    void Unsubscribe<TEvent>(Action<TEvent> handler);

    /// <summary>Publishes an event to handlers subscribed to its concrete type.</summary>
    /// <typeparam name="TEvent">Event payload type.</typeparam>
    /// <param name="eventData">Event payload to publish.</param>
    void Publish<TEvent>(TEvent eventData);
}
