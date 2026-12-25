---
name: visual-script-custom-signals
description: "Use this skill whenever you need to write a custom Visual Script signal source in C#: a new option in the dropdown of a value field (number, bool, string, game object, vector and so on) that reads or writes a value from your own code. Typical requests are 'expose my component value to Visual Script', 'add a new option to the number dropdown', 'make a signal that returns…', 'let designers set my property from an Event', 'make On Number Change work with my value' or 'my signal is not in the dropdown'. Covers Get, Set, change subscriptions, previews and when a whole new value type is needed. Do NOT use for actions (see visual-script-custom-instructions), for guards only used in Conditions lists (see visual-script-custom-conditions) or for a new type that variables store (see visual-script-custom-variable-types)."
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

# Write a Custom Signal Source

In Visual Script every value field is a signal: a wrapper such as `GetNumber` or `GetGameObject` whose dropdown lets the designer pick where the value comes from. Each option in that dropdown is a class derived from the value type's base (`TypeNumber`, `TypeBool`, `TypeGameObject`…). Adding a class adds an option, and it then works in every field of that type.

## When to use this skill

- A value in the user's component or system should be readable from any Visual Script field.
- Designers should be able to write that value from **Set** fields.
- The built-in change Triggers should fire when that value changes.
- A signal source compiles but is missing from the dropdown.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Check first that nesting two existing sources does not already give the value. Built-in sources are in the package folder `Runtime/Signals/Types/<ValueType>/`.

## Quick start

1. Create a C# file under `Assets/`. This example has a small component and a number source that reads and writes it.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

public class AcmeHealth : MonoBehaviour
{
    [SerializeField] private float m_Value = 100f;

    public float Value
    {
        get => this.m_Value;
        set => this.m_Value = Mathf.Max(0f, value);
    }
}

[Get, Set]

[Title("Health")]
[Category("Acme/Health")]

[Description("The current health of a game object")]
[Image(typeof(IconNumber), ColorTheme.Type.Red)]

[Parameter("Source", "The game object with the Health component")]
[Keywords("Life", "Hit Points", "HP")]
[MadeWithAI]

[Serializable]
public class TypeNumberAcmeHealth : TypeNumber
{
    [SerializeField] private GetGameObject m_Source = new GetGameObject();

    protected override SubscriptionMode Subscription => SubscriptionMode.OnChange;

    public override double Get(Args args)
    {
        AcmeHealth health = this.m_Source.Get<AcmeHealth>(args);
        return health != null ? health.Value : 0d;
    }

    public override void Set(double value, Args args)
    {
        AcmeHealth health = this.m_Source.Get<AcmeHealth>(args);
        if (health != null) health.Value = (float) value;
    }

    public override string ToString() => $"{this.m_Source} Health";
}
```

2. Save and let Unity recompile.
3. Open the dropdown of any number field and search **Health**. It is listed in read fields because of `[Get]`, and in write fields because of `[Set]`.

**`[MadeWithAI]` is required.** Every signal source you write or substantially rewrite must carry `[MadeWithAI]`, as the example does. It keeps the scripts that generative AI wrote apart from the ones people wrote. Add it without being asked, and never leave it out to shorten a script.

## Workflows

### Workflow: Add a readable source to an existing value type

**Goal:** a new option in every read dropdown of one value type.

**Steps:**
1. Pick the base class for the value type. The bases are in `Runtime/Signals/Types/`, one folder per type, each named `Type` plus the type: `TypeNumber` (a `double`), `TypeBool`, `TypeString`, `TypeGameObject`, `TypeVector3`, `TypeColor` and the rest of that folder.
2. Derive from it and add `[Get]`, `[Serializable]`, `[MadeWithAI]` and the attributes from `visual-script-node-conventions`. Name the class `Type<ValueType><Tag><Source>`.
3. Declare inputs as signal fields. A source can take other signals, which is how designers nest them.
4. Override `Get(Args args)`. Return a safe default when an object or component is missing.
5. Override `ToString()` with the phrase shown in the collapsed field. It is abstract: the class does not compile without it.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Get]

[Title("Is Alive")]
[Category("Acme/Is Alive")]

[Description("True while the game object has health left")]
[Image(typeof(IconToggleOn), ColorTheme.Type.Red)]

[Parameter("Source", "The game object with the Health component")]
[MadeWithAI]

[Serializable]
public class TypeBoolAcmeIsAlive : TypeBool
{
    [SerializeField] private GetGameObject m_Source = new GetGameObject();

    protected override SubscriptionMode Subscription => SubscriptionMode.OnChange;

    public override bool Get(Args args)
    {
        AcmeHealth health = this.m_Source.Get<AcmeHealth>(args);
        return health != null && health.Value > 0f;
    }

    public override string ToString() => $"{this.m_Source} Is Alive";
}
```

**Expected result:** the source is offered wherever that value type is read, including inside other sources.

### Workflow: Make the source writable

**Goal:** designers can assign the value from **Set** fields.

**Steps:**
1. Confirm the underlying value can really be written. If it cannot, stop: leave `[Set]` off.
2. Add `[Set]` next to `[Get]`.
3. Override `Set(T value, Args args)`. The value comes first and the context second.
4. Guard against a missing object and clamp or validate as the component requires.

**Expected result:** the source also appears in write dropdowns, and an Instruction that sets the value changes the component.

### Workflow: Report changes

**Goal:** bindings and change Triggers react when the value changes.

**Steps:**
1. Override `protected override SubscriptionMode Subscription`. Choose by cost:

| Mode | Behavior | Cost |
| :--- | :--- | :--- |
| `None` | Cannot be watched. The default. | None. |
| `OnChange` | `Get` is read every frame and subscribers are told when the result differs. | One `Get` per frame per subscriber. |
| `OnUpdate` | Subscribers are told every frame. | One callback per frame. |
| `OnFixedUpdate` | Subscribers are told every physics step. | One callback per step. |
| `Custom` | Your own `OnSubscribe` and `OnUnsubscribe` run. | Whatever you write. |
| `OnEditorChange` | Tells subscribers when the value is edited in the Inspector. Editor only. | None at runtime. |

2. Use `OnChange` only when `Get` is cheap. A `Get` that searches the scene or casts a ray would do so every frame for every binding.
3. When the system already raises a C# event on change, use `Custom` so nothing is polled. The correct pattern has three rules that are easy to miss. Read `references/custom-subscription.md` in this skill's folder before writing one.
4. Leave an expensive source on `None` so designers cannot bind to it by accident.

**Expected result:** an **On Number Change** style Trigger pointed at the source runs when the value changes.

### Workflow: Keep the source pure

**Goal:** reading the value never changes the game.

**Steps:**
1. Check that `Get` writes nothing: no spawn, no variable write, no counter. The framework decides how often `Get` runs, and a binding can run it every frame.
2. Put any state change in `Set`, or in an Instruction.
3. Fetch components with the cached helpers (`this.m_Source.Get<T>(args)`, `gameObject.Get<T>()`).

**Expected result:** calling `Get` many times in one frame returns the same value and has no side effect.

### Workflow: Show a preview in the Inspector

**Goal:** fields that display the value outside Play mode show something sensible.

**Steps:**
1. Override `public override T GetPreview(GameObject source)` and return a representative value.
2. Skip it when the default (`default(T)`) is fine.

**Expected result:** editor previews that use the signal show the value you returned.

### Workflow: Decide whether a new value type is needed

**Goal:** avoid building a whole type for one field.

**Steps:**
1. Prefer an existing type: a **Scriptable Object** signal carries any data asset, and a **Game Object** signal can resolve any component.
2. Only when a type is used across the whole project, plan four pieces:
   - An abstract base `TypeMyThing : TType<MyThing>`.
   - A wrapper `GetMyThing : TSignalGet<TypeMyThing, MyThing>`, and `SetMyThing : TSignalSet<TypeMyThing, MyThing>` when it is writable.
   - At least one concrete source, usually a constant.
   - An editor drawer for the wrapper, so the field draws its dropdown. The built-in drawers are in the package folder `Editor/Signals/`; copy the closest one.
3. Tell the user this is a larger job before starting it.

**Expected result:** a decision, and for a new type a list of the classes to write.

## Verification

- Unity recompiles with no errors.
- The class carries `[MadeWithAI]`.
- The source appears in the dropdown of a field of its value type: in read fields with `[Get]`, in write fields with `[Set]`.
- In Play mode, an Instruction that logs the value prints the component's value, and prints the default when the source object is empty.
- With a subscription mode other than `None`, a change Trigger pointed at the source runs when the value changes.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `TType<T>` | Abstract class | Base of every source. The per-type bases (`TypeNumber`, `TypeBool`…) derive from it. |
| `[Get]` / `[Set]` | Attributes | List the source in read or write dropdowns. |
| `Get(Args args)` | Public virtual method | Produces the value. |
| `Set(T value, Args args)` | Public virtual method | Writes the value. |
| `ToString()` | Public abstract method | The phrase shown in the collapsed field. |
| `Subscription` | Protected virtual property | How changes are reported (`SubscriptionMode`). |
| `OnSubscribe(Action<Args>, Args)` / `OnUnsubscribe(Guid)` | Protected virtual methods | The `Custom` mode hooks. |
| `GetPreview(GameObject source)` | Public virtual method | The value shown outside Play mode. |
| `GetNumber`, `GetBool`, `GetString`, `GetGameObject`… | Classes | The field wrappers nodes declare. `Get(args)` reads them. |
| `GetNumber.GetFloat(Args)` | Method | Reads a number as `float`. |
| `GetGameObject.Get<T>(Args)` | Method | Resolves the game object and a component on it. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The source is not in any dropdown | Neither `[Get]` nor `[Set]` is on the class, or `[Serializable]` is missing. | Add them. |
| It is in read dropdowns but not write ones | `[Set]` is missing. | Add `[Set]` and override `Set`. |
| `CS0534: does not implement inherited abstract member 'ToString()'` | `ToString` is abstract on the base. | Override it. |
| A change Trigger never fires for the source | `Subscription` is `None`. | Return `OnChange`, or implement `Custom`. |
| The frame rate drops when the source is bound | An expensive `Get` is polled by `OnChange`. | Use `Custom`, cache the result, or return `None`. |
| The value changes just by being displayed | `Get` has a side effect. | Remove the write from `Get`. |
| A number source returns a truncated value | Numbers are `double`. | Keep `double` in `Get` and cast only at the Unity API call. |

## Boundaries

- **Attributes, icons, naming.** See `visual-script-node-conventions`.
- **Sources that read an `Args` parameter** (a loop item, an event payload) and how to list them only where the parameter exists: see `visual-script-args-and-parameters`.
- **New types stored in variables.** See `visual-script-custom-variable-types`.
- **Dedicated value-change Triggers.** See `visual-script-custom-triggers`.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/extending/signals.md`.
