---
name: visual-script-custom-instructions
description: "Use this skill whenever you need to write a custom Visual Script Instruction in C#: a new action that designers add to an Event's Instructions list. Typical requests are 'create an instruction that…', 'add a custom action to Visual Script', 'make an instruction that waits', 'my instruction keeps running after the Event stops', 'run a nested list of instructions' or 'make Else react to my instruction'. Covers the Run method, signal fields, waiting, results, nested lists and cancellation. Do NOT use for checks (see visual-script-custom-conditions), event entry points (see visual-script-custom-triggers), values (see visual-script-custom-signals) or attribute and naming rules (see visual-script-node-conventions)."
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

# Write a Custom Instruction

An Instruction is one action in a list that runs from top to bottom. It derives from `Instruction` and implements `Run(Args)`, which returns an `Awaitable`: the list waits for it before moving on. This skill covers instant and timed Instructions, how they report a result, and how they host nested lists.

## When to use this skill

- The user wants a new action that designers can add to Events.
- An Instruction must wait (seconds, frames, a condition) without blocking the game.
- An Instruction contains its own Conditions or Instructions.
- An Instruction keeps working after its Event was stopped or its object destroyed.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Check first that no built-in Instruction already does the job: search `Runtime/VisualScripting/Instructions/Collection/` and `Runtime/Generated/` in the package by keyword.

## Quick start

1. Create a C# file under `Assets/` with one class per file.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Log Text")]
[Category("Acme/Debug/Log Text")]

[Description("Prints text in the Console")]
[Image(typeof(IconSpeech), ColorTheme.Type.TextLight)]

[Parameter("Text", "The text to print")]
[Keywords("Print", "Console", "Debug")]
[MadeWithAI]

[Serializable]
public class InstructionAcmeLogText : Instruction
{
    [SerializeField] private GetString m_Text = new GetString();

    protected override string GetTitle(GameObject source) => $"Log {this.m_Text}";

    protected override Awaitable Run(Args args)
    {
        Debug.Log(this.m_Text.Get(args));
        return Done;
    }
}
```

2. Save and let Unity recompile.
3. In any Event, open the Instructions dropdown and search **Log Text**. It is under **Acme > Debug**.

`Done` is a shared, already completed awaitable. Return it from an Instruction that finishes at once: it allocates nothing.

**`[MadeWithAI]` is required.** Every Instruction you write or substantially rewrite must carry `[MadeWithAI]`, as the example does. It keeps the scripts that generative AI wrote apart from the ones people wrote. Add it without being asked, and never leave it out to shorten a script.

## Workflows

### Workflow: Write an Instruction that finishes at once

**Goal:** an action that reads its fields and acts in the same frame.

**Steps:**
1. Derive from `Instruction` and add `[Serializable]`, `[MadeWithAI]` and the attributes from `visual-script-node-conventions`.
2. Declare each input as a signal field (`GetGameObject`, `GetNumber`, `GetString`, `GetBool`, `GetVector3`…), `[SerializeField] private`, initialized inline.
3. Override `GetTitle(GameObject source)` and interpolate the fields.
4. Implement `protected override Awaitable Run(Args args)` without `async`:
   - Resolve every signal with `args`: `this.m_Target.Get(args)`, `this.m_Amount.GetFloat(args)`.
   - Guard against `null` game objects and components, then do the work.
   - `return Done;`
5. Do not store resolved values in fields. The same Instruction instance can run for many objects.

**Expected result:** the Instruction runs and the next one in the list starts in the same frame.

### Workflow: Write an Instruction that takes time

**Goal:** an action that waits, and stops waiting when its Event is cancelled.

**Steps:**
1. Declare `Run` as `protected override async Awaitable Run(Args args)`.
2. Wait only with the helpers on `Instruction`. Each one checks for cancellation every frame:

| Helper | Waits until |
| :--- | :--- |
| `NextFrame()` | The next frame. |
| `NextFixedFrame()` | The next physics step. |
| `WaitForSeconds(duration, timeMode)` | The duration passes in game time or real time (`TimeMode.GameTime` by default). |
| `WaitForSeconds(duration, timeScale)` | The duration passes on an `ITimeScale`. |
| `While(func)` / `Until(func)` | The predicate changes. |

3. To let the designer choose the clock, serialize a `TimeScale` field and pass `this.m_Time.GetTimeScale(args)`.
4. After every `await`, check objects again: they can be destroyed while the Instruction waits.
5. In a hand-written loop, test `this.ParentCancelToken.Get` on every pass.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Blink Renderer")]
[Category("Acme/Renderers/Blink Renderer")]

[Description("Hides a Renderer for a moment and shows it again")]
[Image(typeof(IconEye), ColorTheme.Type.Yellow)]

[Parameter("Target", "The game object with the Renderer")]
[Parameter("Duration", "How long the Renderer stays hidden, in seconds")]
[Parameter("Time", "The clock the duration follows")]
[MadeWithAI]

[Serializable]
public class InstructionAcmeBlinkRenderer : Instruction
{
    [SerializeField] private GetGameObject m_Target = new GetGameObject();
    [SerializeField] private GetNumber m_Duration = new GetNumber(0.5f);
    [SerializeField] private TimeScale m_Time = new TimeScale();

    protected override string GetTitle(GameObject source) => $"Blink {this.m_Target} for {this.m_Duration}";

    protected override async Awaitable Run(Args args)
    {
        Renderer renderer = this.m_Target.Get<Renderer>(args);
        if (renderer == null) return;

        renderer.enabled = false;
        await this.WaitForSeconds(this.m_Duration.GetFloat(args), this.m_Time.GetTimeScale(args));

        if (renderer != null) renderer.enabled = true;
    }
}
```

**Expected result:** the list pauses on this Instruction for the duration, and stops waiting when the Event is disabled, destroyed or stopped.

### Workflow: Report a result

**Goal:** tell the list what to do after this Instruction.

**Steps:**
1. Leave the result alone for normal Instructions: it is `Success` by default.
2. Set `this.CurrentResult` inside `Run` to change it:

| Result | Effect |
| :--- | :--- |
| `InstructionResult.Success` | Continue with the next Instruction. |
| `InstructionResult.Failure` | Continue, and mark this Instruction as not having done its job. **Else** and **Else If** react to it. |
| `InstructionResult.Restart` | Jump back to the top of the list. |
| `InstructionResult.Exit` | Stop the list. |

3. Read `this.PreviousResult` to react to what the Instruction before this one reported.
4. `Failure` does not stop the list. Use `Exit` for that.

**Expected result:** an **Else** placed after the Instruction runs only when it reported `Failure`.

### Workflow: Host nested Conditions and Instructions

**Goal:** an Instruction that runs its own list, like **If** does.

**Steps:**
1. Add a `Conditions` field, an `Instructions` field, or both, as `[SerializeField] private` fields.
2. Tell the editor how to draw them with `[NestInnerList(nameof(m_Conditions))]` and `[NestOuterList(nameof(m_Instructions))]` on the class.
3. Check with `this.m_Conditions.Check(args, Conditions.DEFAULT_OPERATION)`.
4. Run the nested list with `await this.m_Instructions.Run(args, this.ParentCancelToken)`. Passing the token makes a cancelled Event cancel the nested list too.
5. Override `OnCancel()`, call `base.OnCancel()`, and cancel the nested list.
6. To hand extra values to the nested list (a loop index, an item), copy the context and set parameters on the copy. See `visual-script-args-and-parameters`.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Run If")]
[Category("Acme/Control/Run If")]

[Description("Runs its Instructions when its Conditions pass")]
[Image(typeof(IconBranch), ColorTheme.Type.Green)]

[Parameter("Conditions", "The checks that must pass")]
[Parameter("Instructions", "The Instructions that run when they do")]
[MadeWithAI]

[NestInnerList(nameof(m_Conditions))]
[NestOuterList(nameof(m_Instructions))]

[Serializable]
public class InstructionAcmeRunIf : Instruction
{
    [SerializeField] private Conditions m_Conditions = new Conditions();
    [SerializeField] private Instructions m_Instructions = new Instructions();

    protected override string GetTitle(GameObject source) => $"Run if {this.m_Conditions}";

    protected override async Awaitable Run(Args args)
    {
        if (!this.m_Conditions.Check(args, Conditions.DEFAULT_OPERATION))
        {
            this.CurrentResult = InstructionResult.Failure;
            return;
        }

        await this.m_Instructions.Run(args, this.ParentCancelToken);
        this.CurrentResult = InstructionResult.Success;
    }

    public override void OnCancel()
    {
        base.OnCancel();
        this.m_Instructions.Cancel();
    }
}
```

**Expected result:** the node shows its Conditions inside and its Instructions below, and an **Else** after it runs when the Conditions fail.

### Workflow: Clean up when the Event is cancelled

**Goal:** leave no half-finished state behind.

**Steps:**
1. Override `public override void OnCancel()` and call `base.OnCancel()` first.
2. Undo or finish what the Instruction started: stop a sound, re-enable a component, cancel a nested list.
3. Remember that `OnCancel` runs only on the Instruction that was executing when the Event stopped. It does not undo Instructions that already finished.

**Expected result:** stopping the Event mid-wait leaves the scene in a valid state.

## Verification

- Unity recompiles with no errors.
- The class carries `[MadeWithAI]`.
- The Instruction appears in an Event's Instructions dropdown under its category.
- In Play mode, the Event runs it: the effect is visible, or a `Debug.Log` placed after it prints.
- For a timed Instruction, disable the Event's game object during the wait: nothing after the wait runs and the Console shows no errors.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `Instruction` | Abstract class | Base of every Instruction. |
| `Run(Args args)` | Protected abstract method | The action. Returns `Awaitable`. |
| `Done` | Protected static property | A completed awaitable for instant Instructions. |
| `GetTitle(GameObject source)` | Protected virtual method | The collapsed line. |
| `CurrentResult` / `PreviousResult` | Protected properties | This Instruction's result and the previous one's. |
| `ParentCancelToken` | Protected property | `Get` is true once the list is cancelled. |
| `OnCancel()` | Public virtual method | Called on the running Instruction when the list is cancelled. |
| `NextFrame()`, `NextFixedFrame()`, `WaitForSeconds(…)`, `While(…)`, `Until(…)` | Protected methods | Waits that respect cancellation. |
| `Instructions.Run(Args, ICancelToken)` / `Cancel()` | Methods | Run and cancel a nested list. |
| `Conditions.Check(Args, Conditions.Operation)` | Method | Evaluate a nested Conditions list with `AND` or `OR`. |
| `TimeScale.GetTimeScale(Args)` | Method | Resolve a designer-chosen clock to an `ITimeScale`. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The Instruction keeps running after the Event stopped | It awaits `Awaitable.WaitForSecondsAsync` or another raw wait. | Use the helpers on `Instruction`, or check `ParentCancelToken.Get` in the loop. |
| `MissingReferenceException` after a wait | The object was destroyed while waiting. | Null-check again after every `await`. |
| Every object gets the same value | A resolved signal was cached in a field. | Resolve signals inside `Run` with the given `args`. |
| **Else** never runs after the Instruction | It never sets `Failure`. | Set `this.CurrentResult = InstructionResult.Failure` when it did not do its job. |
| The nested list keeps running after a stop | The token was not passed, or `OnCancel` does not cancel it. | Pass `this.ParentCancelToken` and call `this.m_Instructions.Cancel()` in `OnCancel`. |
| `CS0161: not all code paths return a value` | A non-async `Run` has a path without `return Done;`. | Return `Done` on every path, or make the method `async`. |

## Boundaries

- **Attributes, icons, naming.** See `visual-script-node-conventions`.
- **Passing parameters into a nested list** and exposing them to the editor: see `visual-script-args-and-parameters`.
- **Checks and values.** A check is a Condition (`visual-script-custom-conditions`); a computed value is a signal source (`visual-script-custom-signals`).
- **Adding the Instruction to an Event in a scene** is done by the user in the Inspector or by the Agents module, not by this skill.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/extending/instructions.md`.
