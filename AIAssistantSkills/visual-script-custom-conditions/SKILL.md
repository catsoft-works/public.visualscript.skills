---
name: visual-script-custom-conditions
description: "Use this skill whenever you need to write a custom Visual Script Condition in C#: a yes or no check that designers add to a Conditions list (If, Else If, While, Wait Until and similar). Typical requests are 'create a condition that checks…', 'add a custom check to Visual Script', 'make a condition for my component', 'my condition throws when the object is missing' or 'my condition changes the game every time it is checked'. Covers the bool Run method, purity, cost and null safety. Do NOT use for actions (see visual-script-custom-instructions), for a boolean value that should also work in other fields (see visual-script-custom-signals) or for attribute and naming rules (see visual-script-node-conventions)."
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

# Write a Custom Condition

A Condition answers one yes or no question. It derives from `Condition` and implements a synchronous `bool Run(Args)`. Whatever holds the Conditions list decides how often the question is asked, which can be every frame, so a Condition must only read.

## When to use this skill

- The user wants a new check that designers can use in **If**, **While**, **Wait Until** and other Conditions lists.
- A check on the user's own component or system must be usable from Events.
- An existing Condition throws on a missing object, is slow, or changes state.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Check first that no built-in Condition does the job: search `Runtime/VisualScripting/Conditions/Collection/` and `Runtime/Generated/` in the package by keyword.

## Quick start

1. Create a C# file under `Assets/` with one class per file.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Is Within Distance")]
[Category("Acme/Math/Is Within Distance")]

[Description("Returns true if two game objects are closer than a distance")]
[Image(typeof(IconCompass), ColorTheme.Type.Green)]

[Parameter("From", "The first game object")]
[Parameter("To", "The second game object")]
[Parameter("Distance", "The maximum distance between them")]
[Keywords("Near", "Close", "Range", "Radius")]
[MadeWithAI]

[Serializable]
public class ConditionAcmeIsWithinDistance : Condition
{
    [SerializeField] private GetGameObject m_From = new GetGameObject();
    [SerializeField] private GetGameObject m_To = new GetGameObject();
    [SerializeField] private GetNumber m_Distance = new GetNumber(5f);

    protected override string GetTitle(GameObject source) => $"{this.m_From} is within {this.m_Distance} of {this.m_To}";

    protected override bool Run(Args args)
    {
        GameObject from = this.m_From.Get(args);
        GameObject to = this.m_To.Get(args);
        if (from == null || to == null) return false;

        float distance = this.m_Distance.GetFloat(args);
        Vector3 offset = to.transform.position - from.transform.position;

        return offset.sqrMagnitude <= distance * distance;
    }
}
```

2. Save and let Unity recompile.
3. In an **If** Instruction, open the Conditions dropdown and search **Is Within Distance**.

**`[MadeWithAI]` is required.** Every Condition you write or substantially rewrite must carry `[MadeWithAI]`, as the example does. It keeps the scripts that generative AI wrote apart from the ones people wrote. Add it without being asked, and never leave it out to shorten a script.

## Workflows

### Workflow: Write a Condition

**Goal:** a check that designers can drop into any Conditions list.

**Steps:**
1. Derive from `Condition` and add `[Serializable]`, `[MadeWithAI]` and the attributes from `visual-script-node-conventions`.
2. Declare each input as a signal field, `[SerializeField] private`, initialized inline.
3. Override `GetTitle(GameObject source)` with a statement, such as `Player is within 5 of Door`.
4. Implement `protected override bool Run(Args args)`:
   - Resolve the signals with `args`.
   - Return `false` when a needed object or component is missing. Do not throw.
   - Compute and return the answer.
5. Do not handle negation. The editor's invert toggle flips the result after `Run` returns.

**Expected result:** the Condition appears in every Conditions dropdown and can be inverted from the Inspector.

### Workflow: Keep a Condition pure

**Goal:** the result does not depend on how often the Condition is checked.

**Steps:**
1. Read `Run` line by line and confirm it writes nothing: no counter, no variable write, no spawn, no `Set` on a signal, no state change on a component.
2. If the logic needs to change something, split it: an Instruction changes the state, and the Condition reads it.
3. Do not rely on call order or call count. **While** and **Wait Until** evaluate every frame, and a list with `OR` stops at the first Condition that passes.

**Expected result:** checking the Condition ten times in a row returns the same answer and changes nothing.

### Workflow: Keep a Condition cheap

**Goal:** the Condition is safe to evaluate every frame.

**Steps:**
1. Prefer comparisons, component reads and variable reads.
2. Avoid scene searches, physics queries, large loops and anything that allocates.
3. Fetch components with the cached helpers (`gameObject.Get<T>()`, `this.m_Field.Get<T>(args)`), not `GetComponent`.
4. When an expensive operation cannot be avoided, add a `[Note("…")]` to the class that says so, so designers do not put it in **Wait Until**.

**Expected result:** no allocation and no search in the usual path of `Run`.

### Workflow: Decide between a Condition and a boolean signal

**Goal:** write the form designers can reuse the most.

**Steps:**
1. Ask where the answer is useful.
   - Only as a guard in a Conditions list: write a Condition.
   - Also in boolean fields, in other signals, stored in a variable, or watched by a change Trigger: write a `TypeBool` source instead (see `visual-script-custom-signals`).
2. When both read well, prefer the signal. It still works as a guard through the built-in Condition that takes a boolean value.

**Expected result:** one class, in the form that fits where the check is used.

## Verification

- Unity recompiles with no errors.
- The class carries `[MadeWithAI]`.
- The Condition appears in an **If** Instruction's Conditions dropdown under its category.
- In Play mode, an **If** with the Condition runs its Instructions only when the Condition is true, and the invert toggle flips that.
- With the input objects left empty, the Event still runs and the Console shows no exception.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `Condition` | Abstract class | Base of every Condition. |
| `Run(Args args)` | Protected abstract method | Returns the answer. Synchronous. |
| `GetTitle(GameObject source)` | Protected virtual method | The collapsed line. |
| `Check(Args args)` | Public method | Evaluates one Condition, applying its enabled state and invert toggle. |
| `Conditions.Check(Args, Conditions.Operation)` | Method | Evaluates a whole list with `AND` or `OR`. |
| `Conditions.DEFAULT_OPERATION` | Constant | `Operation.AND`. |
| `[Note("…")]` | Attribute | A caveat shown in the help window, such as a cost warning. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| `NullReferenceException` inside `Run` | A signal resolved to no object. | Return `false` when an input is `null`. |
| The game state changes while an Event waits | The Condition writes something in `Run`. | Move the write to an Instruction. |
| Frame rate drops while a **Wait Until** is active | The Condition searches the scene or casts rays every frame. | Make it cheaper, or warn with `[Note]`. |
| The Condition is async or needs to wait | Conditions are synchronous. | Use an Instruction that waits, then a Condition that reads the outcome. |
| The check is needed in a number or boolean field | Conditions only fit Conditions lists. | Write a signal source instead. |

## Boundaries

- **Attributes, icons, naming.** See `visual-script-node-conventions`.
- **Boolean values that compose.** See `visual-script-custom-signals`.
- **Running a Conditions list from your own component** (`RunnerConditions`): see `visual-script-run-logic-from-code`.
- **Adding the Condition to an Event in a scene** is done by the user in the Inspector or by the Agents module.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/extending/conditions.md`.
