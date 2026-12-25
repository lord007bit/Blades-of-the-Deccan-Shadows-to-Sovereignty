namespace BladesOfTheDeccan.Core.Events;

using System;
using System.Collections.Generic;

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
