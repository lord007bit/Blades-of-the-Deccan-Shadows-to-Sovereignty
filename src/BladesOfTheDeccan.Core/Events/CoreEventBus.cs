namespace BladesOfTheDeccan.Core.Events;

using System;
using System.Collections.Generic;

/// <summary>A small immutable event payload for Core-level notifications.</summary>
/// <param name="Channel">Stable event channel name.</param>
/// <param name="SourceId">Identifier of the event source.</param>
/// <param name="Magnitude">Optional numeric event magnitude.</param>
public readonly record struct CoreEvent(string Channel, int SourceId, float Magnitude);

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

/// <summary>
/// Synchronous Core event bus with multicast delegates and no per-publish allocation.
/// Subscription changes allocate; publishers should not subscribe or unsubscribe during publication.
/// </summary>
public sealed class CoreEventBus : ICoreEventBus
{
    private readonly Dictionary<Type, Delegate> _handlers = new();

    /// <inheritdoc />
    public void Subscribe<TEvent>(Action<TEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Type key = typeof(TEvent);
        if (_handlers.TryGetValue(key, out Delegate? existing))
        {
            _handlers[key] = Delegate.Combine(existing, handler) ?? handler;
            return;
        }

        _handlers.Add(key, handler);
    }

    /// <inheritdoc />
    public void Unsubscribe<TEvent>(Action<TEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Type key = typeof(TEvent);
        if (!_handlers.TryGetValue(key, out Delegate? existing) || existing is not Action<TEvent> typedHandler)
        {
            return;
        }

        Action<TEvent>? remaining = (Action<TEvent>?)Delegate.Remove(typedHandler, handler);
        if (remaining is null)
        {
            _handlers.Remove(key);
        }
        else
        {
            _handlers[key] = remaining;
        }
    }

    /// <inheritdoc />
    public void Publish<TEvent>(TEvent eventData)
    {
        if (_handlers.TryGetValue(typeof(TEvent), out Delegate? handler) && handler is Action<TEvent> typedHandler)
        {
            typedHandler(eventData);
        }
    }
}
