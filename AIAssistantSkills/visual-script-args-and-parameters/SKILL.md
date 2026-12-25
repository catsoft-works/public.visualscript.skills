---
name: visual-script-args-and-parameters
description: "Use this skill whenever C# code that works with Visual Script needs to create, read, copy or dispose an Args execution context, set Source and Target, or pass extra values (parameters) into a chain of Instructions. Typical requests are 'what is Args', 'how do I get the Target inside my instruction', 'pass a value to the nested instructions', 'expose a loop index to the designer', 'my values are wrong one frame later', 'Args disposed error' or 'show my parameter signal only inside my instruction'. Covers the pool, Args.Get overloads, parameters, IParameterScope and the scope attributes. Do NOT use for writing the node itself (see visual-script-custom-instructions, visual-script-custom-triggers, visual-script-custom-signals) or for running lists from a component (see visual-script-run-logic-from-code)."
required_packages:
  works.catsoft.visualscript: ">=1.0.8"
metadata:
  asset: "Visual Script"
  publisher: "Catsoft Works"
  asset-version: "1.0.8"
  skill-version: "1.0.0"
  unity: "6000.7+"
  render-pipelines: "Built-in, URP, HDRP"
  category: "Tools/Visual Scripting"
  asset-store-url: "https://assetstore.unity.com/packages/tools/visual-scripting/visual-script-426026"
  documentation-url: "https://docs.visualscript.dev"
  support-url: "https://visualscript.dev/contact"
  last-verified: "2026-12-24"
---

# Use Args and Parameters

`Args` is the execution context that Visual Script passes to every Instruction, Condition, Trigger and signal. It carries two game objects, **Source** and **Target**, plus a set of named, typed values called parameters. `Args` objects are pooled: you borrow one, use it and give it back. Most bugs with `Args` come from keeping one too long.

## When to use this skill

- Code needs a context to run a Trigger, an Event or a Runner.
- A node needs Source, Target or a component on either.
- An Instruction or component must hand extra data to the logic it runs (an item, an index, an amount).
- A signal that reads such data should only be offered where the data exists.
- Values read from an `Args` are wrong, or the Console reports a disposed `Args`.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.

## Quick start

1. Borrow a context with `Args.Get`, in a `using` declaration so it returns to the pool when the scope ends.
2. Pass it to whatever runs the logic.
3. Never store it in a field.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeButton : MonoBehaviour
{
    [SerializeField] private RunnerInstructions m_OnPress = new RunnerInstructions();

    public void Press(GameObject presser)
    {
        using Args args = Args.Get(this.gameObject, presser);
        this.m_OnPress.Run(args).Fire(null, this);
    }
}
```

Inside the Instructions that run, **Self** style sources resolve to this component's game object and **Target** to `presser`.

## Workflows

### Workflow: Get, use and release a context

**Goal:** a correctly owned `Args` for one run.

**Steps:**
1. Choose the overload:

| Call | Use when |
| :--- | :--- |
| `Args.Get(source, target)` | You have both objects. Each can be a `GameObject` or a `Component`. |
| `Args.Get()` | You need an empty context. |
| `Args.Get(args)` | You need an independent copy of an existing context, with its Source, Target and parameters. |
| `Args.None` | You need a shared empty context for a call that reads nothing. Never write to it. |

2. There is no single-object overload. For one object, pass it twice: `Args.Get(this.gameObject, this.gameObject)`.
3. Write `using Args args = …;` so `Dispose()` returns it to the pool at the end of the scope.
4. Pass it on. Instruction lists copy the context before their first wait, so disposing yours right after starting them is safe.
5. Do not keep the reference: not in a field, not in a lambda that outlives the method, not across an `await` of your own. After `Dispose` the same object is handed to someone else.
6. When a context must live longer (for a subscription, for example), make a copy with `Args.Get(args)`, keep the copy, and dispose the copy when the subscription ends.

**Expected result:** no "disposed Args" errors in the Console, and each run sees the objects you passed.

### Workflow: Read Source, Target and their components

**Goal:** a node acts on the right objects.

**Steps:**
1. Read `args.Source` and `args.Target`. Both are `GameObject` and either can be `null`.
2. Prefer a signal field over reading them directly: a `GetGameObject` field lets the designer choose Self, Target or anything else, and `this.m_Field.Get(args)` resolves it.
3. For components on Source or Target, use `args.SourceComponent<T>()` and `args.TargetComponent<T>()`. They use the per-object component cache.
4. To retarget a context you own inside a loop, call `SetSource` or `SetTarget` on it instead of getting a new one per item.

**Expected result:** the node works unchanged whichever object the Trigger or caller supplied.

### Workflow: Pass a parameter into nested Instructions

**Goal:** an Instruction gives its nested list a value that only exists during that run.

**Steps:**
1. Declare the id twice on the producer: a `public const string` (attributes can only take constants) and a `static readonly PropertyName` built from it (used at runtime). Prefix the string with your project or vendor tag.
2. Copy the context with `using Args scoped = Args.Get(args);` and set the parameter on the copy, so the value never leaks into the caller's context.
3. Run the nested list with the copy.
4. Implement `IParameterScope` on the Instruction: return `true` when `member` is the nested list's field name and `parameter` is your id. This is what makes the editor offer the matching signals inside that list.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Repeat")]
[Category("Acme/Control/Repeat")]

[Description("Runs its Instructions a number of times")]
[Image(typeof(IconLoop), ColorTheme.Type.Teal)]

[Parameter("Times", "How many times the Instructions run")]
[Parameter("Instructions", "The Instructions that run each time")]
[MadeWithAI]

[NestOuterList(nameof(m_Instructions))]

[Serializable]
public class InstructionAcmeRepeat : Instruction, IParameterScope
{
    public const string PARAMETER_INDEX = "acme:repeat:index";
    public static readonly PropertyName PARAM_INDEX = PARAMETER_INDEX;

    [SerializeField] private GetNumber m_Times = new GetNumber(3f);
    [SerializeField] private Instructions m_Instructions = new Instructions();

    protected override string GetTitle(GameObject source) => $"Repeat {this.m_Times} times";

    protected override async Awaitable Run(Args args)
    {
        int times = (int) this.m_Times.Get(args);
        using Args scoped = Args.Get(args);

        for (int i = 0; i < times && !this.ParentCancelToken.Get; ++i)
        {
            scoped.SetParameter(PARAM_INDEX, i);
            await this.m_Instructions.Run(scoped, this.ParentCancelToken);
        }
    }

    public override void OnCancel()
    {
        base.OnCancel();
        this.m_Instructions.Cancel();
    }

    bool IParameterScope.ProvidesParameter(string member, PropertyName parameter)
    {
        return member == nameof(this.m_Instructions) && parameter == PARAM_INDEX;
    }
}
```

**Expected result:** code and signals inside the nested list can read the index, and the caller's context is unchanged after the Instruction ends.

### Workflow: Write a signal that reads a parameter

**Goal:** designers can pick the parameter as a value, only where it exists.

**Steps:**
1. Write a signal source for the parameter's value type (see `visual-script-custom-signals`).
2. Read it in `Get` with `args.TryGetParameter(id, out T value)`. The type must match exactly: an `int` was stored, so read an `int`. Use `TryConvertParameter` when a conversion is acceptable.
3. Put it under the reserved `Parameters/` folder: `[Category("Parameters/…")]`.
4. Add `[ScopeByParameter(Producer.PARAMETER_X)]`. The dropdown then lists the signal only inside a list whose owner answers `true` from `IParameterScope.ProvidesParameter`.
5. Leave the subscription mode as `None`: a parameter exists only during a run.

```cs
using System;
using VisualScript.Icons;
using VisualScript.Runtime;

[Get]
[ScopeByParameter(InstructionAcmeRepeat.PARAMETER_INDEX)]

[Title("Repeat Index")]
[Category("Parameters/Repeat Index")]

[Description("The zero based count of the current Repeat cycle")]
[Image(typeof(IconListIndex), ColorTheme.Type.Teal)]
[MadeWithAI]

[Serializable]
public class TypeNumberAcmeParameterRepeatIndex : TypeNumber
{
    public override double Get(Args args)
    {
        return args.TryGetParameter(InstructionAcmeRepeat.PARAM_INDEX, out int index) ? index : 0d;
    }

    public override string ToString() => "Repeat Index";
}
```

**Expected result:** **Repeat Index** is offered in number fields inside a **Repeat** Instruction and nowhere else.

### Workflow: Pass a parameter from a component

**Goal:** a component hands event data to the Instructions it hosts.

**Steps:**
1. Declare the id as in the previous workflow, on the component.
2. In the method that runs the logic, copy or create the context, set the parameter, then run.
3. Scope the signals that read it with `[ScopeByType(typeof(MyComponent))]`, which matches the object being inspected, and optionally `[ScopeByPropertySubpath("m_OnLoot")]`, which matches part of the field path. Every scope attribute on a class must pass.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

public class AcmeChest : MonoBehaviour
{
    public const string PARAMETER_COINS = "acme:chest:coins";
    public static readonly PropertyName PARAM_COINS = PARAMETER_COINS;

    [SerializeField] private int m_Coins = 10;
    [SerializeField] private RunnerInstructions m_OnLoot = new RunnerInstructions();

    public void Loot(GameObject looter)
    {
        using Args args = Args.Get(this.gameObject, looter);
        args.SetParameter(PARAM_COINS, this.m_Coins);

        this.m_OnLoot.Run(args).Fire(null, this);
    }
}

[Get]
[ScopeByType(typeof(AcmeChest))]
[ScopeByPropertySubpath("m_OnLoot")]

[Title("Chest Coins")]
[Category("Parameters/Chest Coins")]

[Description("The coins inside the chest being looted")]
[Image(typeof(IconNumber), ColorTheme.Type.Yellow)]
[MadeWithAI]

[Serializable]
public class TypeNumberAcmeParameterChestCoins : TypeNumber
{
    public override double Get(Args args)
    {
        return args.TryGetParameter(AcmeChest.PARAM_COINS, out int coins) ? coins : 0d;
    }

    public override string ToString() => "Chest Coins";
}
```

**Expected result:** **Chest Coins** is offered only in the **On Loot** list of an `AcmeChest`, and returns the chest's coins while that list runs.

## Verification

- Unity recompiles with no errors.
- In Play mode the Console shows no error about a disposed `Args`. The Editor logs one when a released context is used; builds do not check, so fix every one.
- A scoped signal appears in the dropdown inside its producer's list and is absent from an unrelated Event.
- Logging the parameter signal inside the list prints the value the producer set; outside it prints the default.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `Args.Get()`, `Args.Get(source, target)`, `Args.Get(args)` | Static methods | Borrow an empty, a filled or a copied context. |
| `Args.None` | Static field | A shared, permanently empty context. |
| `Dispose()` | Method | Returns the context to the pool. |
| `Source` / `Target` | Properties | The two game objects. |
| `SetSource(GameObject)` / `SetTarget(GameObject)` | Methods | Retarget a context you own. |
| `SourceComponent<T>()` / `TargetComponent<T>()` | Methods | Cached component lookups. |
| `SetParameter<T>(PropertyName, T)` | Method | Stores a typed value. |
| `TryGetParameter<T>(PropertyName, out T)` | Method | Reads it back; the type must match exactly. |
| `TryConvertParameter<T>(PropertyName, out T)` | Method | Reads it back, converting when needed. |
| `ContainsParameter(PropertyName)` / `ClearParameter(PropertyName)` | Methods | Test for and remove a parameter. |
| `GetParameterGameObject(PropertyName)` | Method | Reads a `GameObject` or `Component` parameter as a game object. |
| `IParameterScope` | Interface | `ProvidesParameter(member, parameter)` tells the editor which nested field receives which parameter. |
| `[ScopeByParameter]`, `[ScopeByType]`, `[ScopeByPropertySubpath]` | Attributes | Limit where a signal source is listed. |
| `ArgsCollectionParameters` | Static class | The item, index and count parameters that **Foreach** sets. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| Values are right at first and wrong later | The `Args` was stored and has been reused by the pool. | Do not store it. Copy with `Args.Get(args)` and dispose the copy when done. |
| The Console reports a disposed `Args` | It was used after its `using` scope ended. | Keep the use inside the scope, or work on a copy you own. |
| `TryGetParameter` returns `false` although the parameter is set | The requested type differs from the stored one (`float` against `int`, for example). | Read the exact type, or call `TryConvertParameter`. |
| A parameter shows up in unrelated logic | It was set on the caller's context. | Set it on a copy made with `Args.Get(args)`. |
| The parameter signal is not listed in the nested list | `IParameterScope` is missing, or `member` does not match the field name. | Implement it and compare with `nameof` of the nested field. |
| `CS0182` on a scope attribute | It was given the `PropertyName` field. | Pass the `const string`. |
| The parameter signal is listed everywhere | No scope attribute on the class. | Add `[ScopeByParameter]` or `[ScopeByType]`. |

## Boundaries

- **Writing the Instruction, Trigger or signal itself.** See `visual-script-custom-instructions`, `visual-script-custom-triggers`, `visual-script-custom-signals`.
- **Runners, Events and cancellation tokens.** See `visual-script-run-logic-from-code`.
- **Lasting data.** Parameters live for one run. Data that must persist belongs in variables (`visual-script-variables-from-code`).
- **Scoped signals in Triggers.** `[ScopeByType]` matches the inspected object, so it does not list a signal inside a generic Event. Data for Events travels through Source, Target or a `[ScopeByParameter]` producer.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/args.md`.
