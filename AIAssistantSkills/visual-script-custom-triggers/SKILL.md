---
name: visual-script-custom-triggers
description: "Use this skill whenever you need to write a custom Visual Script Trigger in C#: a new way to start an Event, such as when your own system raises an event, when a Unity message arrives, or when code sends the Event a named command. Typical requests are 'create a trigger that fires when…', 'start an Event from my C# event', 'add an On … trigger for my system', 'my trigger still fires after the object is disabled', 'trigger an Event by name from code' or 'fire when this value changes'. Covers the enable and disable lifecycle, Source and Target, filters, message handles, command Triggers and value-change Triggers. Do NOT use for actions (see visual-script-custom-instructions), for exposing a value (see visual-script-custom-signals) or for calling Event.Run from a component (see visual-script-run-logic-from-code)."
required_packages:
  works.catsoft.visualscript: ">=1.0.8"
metadata:
  asset: "Visual Script"
  publisher: "Catsoft Works"
  asset-version: "1.0.8"
  skill-version: "1.0.1"
  unity: "6000.7+"
  render-pipelines: "Built-in, URP, HDRP"
  category: "Tools/Visual Scripting"
  asset-store-url: "https://assetstore.unity.com/packages/tools/visual-scripting/visual-script-426026"
  documentation-url: "https://docs.visualscript.dev"
  support-url: "https://visualscript.dev/contact"
  last-verified: "2026-12-25"
---

# Write a Custom Trigger

A Trigger is what starts an Event. It derives from `Trigger`, subscribes to something while its Event component is enabled, and calls `Run(args)` when that thing happens. The `Args` it passes sets the Source and Target that every Instruction in the Event sees.

## When to use this skill

- The user's own system raises C# events and designers should react to them in Events.
- A Unity message (collision, mouse, UI) needs a Trigger that does not exist yet.
- Code should start specific Events by a command name.
- An existing Trigger fires on disabled objects or leaks callbacks.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Check first whether a value-change Trigger plus a signal covers the need: a Trigger only works at the top of an Event, while a signal works in every field.

## Quick start

1. Create a C# file under `Assets/`. This example has a small system with a static event, and the Trigger that listens to it.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

public static class AcmeScore
{
    public static event Action<GameObject> EventScored;

    public static void Raise(GameObject scorer) => EventScored?.Invoke(scorer);
}

[Title("On Score")]
[Category("Acme/Score/On Score")]

[Description("Executed when a game object scores a point")]
[Image(typeof(IconBolt), ColorTheme.Type.Lime)]

[Keywords("Point", "Goal")]
[MadeWithAI]

[Serializable]
public class TriggerAcmeOnScore : Trigger
{
    protected override string GetTitle(GameObject source) => "Score";

    public override void OnEnable()
    {
        base.OnEnable();
        AcmeScore.EventScored += this.OnScored;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        AcmeScore.EventScored -= this.OnScored;
    }

    private void OnScored(GameObject scorer)
    {
        using Args args = Args.Get(this.Component, scorer);
        this.Run(args);
    }
}
```

2. Save and let Unity recompile.
3. In an Event, open the Triggers dropdown and search **On Score**. When code calls `AcmeScore.Raise(someObject)`, the Event runs with that object as Target.

**`[MadeWithAI]` is required.** Every Trigger you write or substantially rewrite must carry `[MadeWithAI]`, as the example does. It keeps the scripts that generative AI wrote apart from the ones people wrote. Add it without being asked, and never leave it out to shorten a script.

## Workflows

### Workflow: Write a Trigger for a C# event

**Goal:** an Event starts whenever a system raises an event.

**Steps:**
1. Derive from `Trigger` and add `[Serializable]`, `[MadeWithAI]` and the attributes from `visual-script-node-conventions`.
2. Override `GetTitle(GameObject source)` and return the event name without "On": the framework prefixes it.
3. Override `public override void OnEnable()`: call `base.OnEnable()`, then subscribe.
4. Override `public override void OnDisable()`: call `base.OnDisable()`, then unsubscribe. Write both halves at the same time.
5. In the callback, get a pooled context with `using Args args = Args.Get(this.Component, other);` and call `this.Run(args)`.
   - `this.Component` is the Event component that owns the Trigger. It is valid from `OnEnable` onward. Using it as the first argument makes the Event's game object the **Source**.
   - The second argument is the **Target**: the other object involved in the event. Pass the most relevant one.
6. Override `protected override void OnDestroy()` only for cleanup that must happen when the component is destroyed.

**Expected result:** the Event runs each time the event is raised while its component is enabled, and stops listening when disabled.

### Workflow: Filter which events run the Trigger

**Goal:** the designer chooses **Any** or one specific value.

**Steps:**
1. Add a `TValueOrAny<T>` field, where `T` is a signal such as `GetGameObject`.
2. In the callback, build the `Args` first: the filter's signal may depend on the context.
3. Skip the run when `IsSpecific` is true and the resolved value does not match.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("On Score By")]
[Category("Acme/Score/On Score By")]

[Description("Executed when a chosen game object scores a point")]
[Image(typeof(IconBolt), ColorTheme.Type.Lime)]

[Parameter("Scorer", "Any game object, or the only one that runs this Trigger")]
[MadeWithAI]

[Serializable]
public class TriggerAcmeOnScoreBy : Trigger
{
    [SerializeField]
    private TValueOrAny<GetGameObject> m_Scorer = new TValueOrAny<GetGameObject>();

    protected override string GetTitle(GameObject source) => $"Score by {this.m_Scorer}";

    public override void OnEnable()
    {
        base.OnEnable();
        AcmeScore.EventScored += this.OnScored;
    }

    public override void OnDisable()
    {
        base.OnDisable();
        AcmeScore.EventScored -= this.OnScored;
    }

    private void OnScored(GameObject scorer)
    {
        using Args args = Args.Get(this.Component, scorer);
        if (this.m_Scorer.IsSpecific && this.m_Scorer.Value.Get(args) != scorer) return;

        this.Run(args);
    }
}
```

**Expected result:** with **Any** the Trigger runs for every scorer; with a specific object it runs only for that one.

### Workflow: React to a Unity message

**Goal:** a Trigger for messages Unity only sends to a `MonoBehaviour`, such as `OnCollisionEnter`.

**Steps:**
1. Find the handle for the message. Handles are small components in the package folder `Runtime/VisualScripting/Events/Handles/`, named `HandleOn…`. Visual Script adds one to the watched game object and removes it when no Trigger needs it.
2. Derive from `TriggerHandleSourceBase<THandle>`. The base class adds a serialized Source field (the game object to watch, the Event's own object by default) and manages the handle.
3. Do not override `OnEnable` or `OnDisable`: the base class seals them.
4. Implement `protected override void OnTrigger(GameObject target)`: build the `Args` and call `this.Run(args)`.
5. Use `this.SourceName` in the title to print the watched object.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("On Hard Collision")]
[Category("Acme/Physics/On Hard Collision")]

[Description("Executed when the game object collides with another one that has a Rigidbody")]
[Image(typeof(IconCollision), ColorTheme.Type.Lime)]

[Keywords("Hit", "Impact", "Crash")]
[MadeWithAI]

[Serializable]
public class TriggerAcmeOnHardCollision : TriggerHandleSourceBase<HandleOnCollisionEnter3D>
{
    protected override string GetTitle(GameObject source) => $"{this.SourceName} Hard Collision";

    protected override void OnTrigger(GameObject target)
    {
        if (target == null || !target.Has<Rigidbody>()) return;

        using Args args = Args.Get(this.Component, target);
        this.Run(args);
    }
}
```

**Expected result:** the Event runs on the message, with the other object as Target, and no extra component has to be added by hand.

### Workflow: Start an Event by a command from code

**Goal:** code starts only the Events that listen for a named command.

**Steps:**
1. Derive from `TriggerCommand` and override `Command` with a `static readonly PropertyName`.
2. Do not subscribe to anything. The Event forwards commands to its Triggers itself.
3. Send the command through the `IEventCommand` interface of the Event. See `visual-script-run-logic-from-code` for the sending side.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("On Open Command")]
[Category("Acme/Commands/On Open Command")]

[Description("Executed when the Event receives the open command")]
[Image(typeof(IconBolt), ColorTheme.Type.Lime)]
[MadeWithAI]

[Serializable]
public class TriggerAcmeOnOpenCommand : TriggerCommand
{
    private static readonly PropertyName COMMAND = new PropertyName("acme-open");

    public override PropertyName Command => COMMAND;

    protected override string GetTitle(GameObject source) => "Open Command";
}
```

**Expected result:** `OnReceiveCommand` with the same name runs the Event; any other command does not.

### Workflow: Fire when a value changes

**Goal:** an Event starts when a value becomes different.

**Steps:**
1. First try without a new Trigger: write a signal source whose `Subscription` reports changes (see `visual-script-custom-signals`). The built-in change Triggers then work with it.
2. If a dedicated Trigger is still wanted, derive from `TriggerCoreBindBase` and return the signal field from `Subscription`. The base class subscribes on enable, unsubscribes on disable and runs the Event when the subscription fires.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("On Watched Number Change")]
[Category("Acme/Bindings/On Watched Number Change")]

[Description("Executed when the chosen number changes")]
[Image(typeof(IconNumber), ColorTheme.Type.Lime)]

[Parameter("Value", "The number to watch")]
[MadeWithAI]

[Serializable]
public class TriggerAcmeOnWatchedNumberChange : TriggerCoreBindBase
{
    [SerializeField] private GetNumber m_Value = new GetNumber();

    protected override ISubscription Subscription => this.m_Value;

    protected override string GetTitle(GameObject source) => $"{this.m_Value} Change";
}
```

3. Remember that only sources that report changes can fire it. A source whose subscription mode is `None` never does.

**Expected result:** the Event runs when the watched value changes, with no polling code of your own.

## Verification

- Unity recompiles with no errors.
- The class carries `[MadeWithAI]`.
- The Trigger appears in an Event's Triggers dropdown under its category, shown with "On" in front of the title.
- In Play mode, raising the event runs the Event's Instructions. A **Debug > Log** style Instruction that prints Target shows the object you passed.
- Disable the Event's game object and raise the event again: nothing runs and the Console shows no errors.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `Trigger` | Abstract class | Base of every Trigger. |
| `OnEnable()` / `OnDisable()` | Public virtual methods | Called with the Event component's enabled state. Subscribe and unsubscribe here. |
| `OnDestroy()` | Protected virtual method | Final cleanup. |
| `Component` | Protected property | The Event component that owns the Trigger. |
| `Run(Args args)` | Protected method | Runs the Event with that context. |
| `GetTitle(GameObject source)` | Protected virtual method | The title, shown after "On". |
| `TValueOrAny<T>` | Class | An **Any** or specific-value filter. `IsSpecific`, `Value`. |
| `TriggerHandleSourceBase<THandle>` | Abstract class | A Trigger fed by a Unity message handle. Implement `OnTrigger(GameObject target)`. |
| `TriggerCommand` | Abstract class | A Trigger that runs on a named command. Override `Command`. |
| `TriggerCoreBindBase` | Abstract class | A Trigger that runs when an `ISubscription` fires. Override `Subscription`. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The Trigger fires after its object was disabled or destroyed | `OnDisable` does not unsubscribe. | Unsubscribe in `OnDisable` from everything subscribed in `OnEnable`. |
| `NullReferenceException` on `this.Component` | It was read in a constructor or field initializer. | Read it from `OnEnable` onward. |
| Target is empty inside the Event | The callback passed the Event's own object twice. | Pass the other object as the second argument of `Args.Get`. |
| Values in the Event are wrong a frame later | The `Args` was stored or not disposed. | Use `using Args args = Args.Get(…)` and never keep it. |
| `CS0239: cannot override sealed member 'OnEnable'` | The base is `TriggerHandleSourceBase` or `TriggerCoreBindBase`. | Remove the override; implement `OnTrigger` or `Subscription` instead. |
| The title reads "On On Score" | `GetTitle` already includes "On". | Return the name without it. |

## Boundaries

- **Attributes, icons, naming.** See `visual-script-node-conventions`.
- **Signal sources that report changes.** See `visual-script-custom-signals`.
- **Sending commands and running Events from code.** See `visual-script-run-logic-from-code`.
- **Pooled contexts and parameters.** See `visual-script-args-and-parameters`.
- **Input and UI Triggers.** Visual Script ships Triggers for the Input System, Unity UI and UI Toolkit. Writing new ones for those systems follows the same pattern but is not detailed here.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/extending/triggers.md`.
