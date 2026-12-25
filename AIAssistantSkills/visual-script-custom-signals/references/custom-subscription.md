# Custom subscriptions for a signal source

Use `SubscriptionMode.Custom` when the value's owner already knows when it changes. Nothing is polled: the owner tells subscribers itself.

## The three rules

1. **Copy the context.** The `Args` passed to `OnSubscribe` is pooled and is disposed by the caller right after the call. Keep your own copy with `Args.Get(args)` and dispose that copy on unsubscribe. Hand each callback a fresh copy of it, so a callback cannot change what the next one receives.
2. **Notify over a snapshot.** A callback can unsubscribe, or subscribe something else, while you are notifying. Copy the ids first, then look each one up again before calling it.
3. **Remember who you subscribed to.** `OnUnsubscribe` only receives the id. The source object may have changed or been destroyed by then, so store the owner of each id at subscribe time.

## The owner

The component that holds the value keeps the subscriptions.

```cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using VisualScript.Runtime;

public class AcmeStamina : MonoBehaviour
{
    private readonly struct Subscription
    {
        public readonly Action<Args> Callback;
        public readonly Args Args;

        public Subscription(Action<Args> callback, Args args)
        {
            this.Callback = callback;
            this.Args = Args.Get(args);
        }
    }

    [SerializeField] private float m_Value = 100f;

    private readonly Dictionary<Guid, Subscription> m_Subscriptions = new Dictionary<Guid, Subscription>();

    public float Value
    {
        get => this.m_Value;
        set
        {
            if (Mathf.Approximately(this.m_Value, value)) return;

            this.m_Value = value;
            this.Notify();
        }
    }

    public Guid Subscribe(Action<Args> callback, Args args)
    {
        Guid id = Guid.NewGuid();
        this.m_Subscriptions.Add(id, new Subscription(callback, args));

        return id;
    }

    public void Unsubscribe(Guid id)
    {
        if (!this.m_Subscriptions.Remove(id, out Subscription subscription)) return;
        subscription.Args.Dispose();
    }

    private void Notify()
    {
        List<Guid> ids = ListPool<Guid>.Get();

        try
        {
            foreach (Guid id in this.m_Subscriptions.Keys) ids.Add(id);

            foreach (Guid id in ids)
            {
                if (!this.m_Subscriptions.TryGetValue(id, out Subscription subscription)) continue;

                using Args args = Args.Get(subscription.Args);
                subscription.Callback.Invoke(args);
            }
        }
        finally
        {
            ListPool<Guid>.Release(ids);
        }
    }

    private void OnDestroy()
    {
        foreach (KeyValuePair<Guid, Subscription> entry in this.m_Subscriptions)
        {
            entry.Value.Args.Dispose();
        }

        this.m_Subscriptions.Clear();
    }
}
```

## The source

The signal source forwards to the owner and remembers which owner each id belongs to.

```cs
using System;
using System.Collections.Generic;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Get, Set]

[Title("Stamina")]
[Category("Acme/Stamina")]

[Description("The current stamina of a game object")]
[Image(typeof(IconNumber), ColorTheme.Type.Yellow)]

[Parameter("Source", "The game object with the Stamina component")]
[MadeWithAI]

[Serializable]
public class TypeNumberAcmeStamina : TypeNumber
{
    [SerializeField] private GetGameObject m_Source = new GetGameObject();

    [NonSerialized] private Dictionary<Guid, AcmeStamina> m_Owners;

    protected override SubscriptionMode Subscription => SubscriptionMode.Custom;

    public override double Get(Args args)
    {
        AcmeStamina stamina = this.m_Source.Get<AcmeStamina>(args);
        return stamina != null ? stamina.Value : 0d;
    }

    public override void Set(double value, Args args)
    {
        AcmeStamina stamina = this.m_Source.Get<AcmeStamina>(args);
        if (stamina != null) stamina.Value = (float) value;
    }

    protected override Guid OnSubscribe(Action<Args> callback, Args args)
    {
        AcmeStamina stamina = this.m_Source.Get<AcmeStamina>(args);
        if (stamina == null) return Guid.Empty;

        Guid id = stamina.Subscribe(callback, args);

        this.m_Owners ??= new Dictionary<Guid, AcmeStamina>();
        this.m_Owners[id] = stamina;

        return id;
    }

    protected override void OnUnsubscribe(Guid subscriptionId)
    {
        if (this.m_Owners == null) return;
        if (!this.m_Owners.Remove(subscriptionId, out AcmeStamina stamina)) return;

        if (stamina != null) stamina.Unsubscribe(subscriptionId);
    }

    public override string ToString() => $"{this.m_Source} Stamina";
}
```

## Limits to tell the user about

- The owner is resolved once, when the subscription starts. If the **Source** field later resolves to another object, the subscription keeps watching the first one until the Event is disabled and enabled again.
- A source whose owner is missing at subscribe time returns `Guid.Empty` and never notifies.
- A built-in example of this mode is `TypeNumberAudioUnityVolumeMusic` in the package folder `Runtime/Signals/Types/Number/`, which forwards to `VolumeManager.Music`.
