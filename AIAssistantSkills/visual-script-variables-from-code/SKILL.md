---
name: visual-script-variables-from-code
description: "Use this skill whenever C# code needs to read, write, list or watch Visual Script variables: the Local Variable component on a game object or the Variable asset shared by the project. Typical requests are 'read a Visual Script variable from C#', 'set a variable from my script', 'add an item to a variable list', 'find a variable by its tag', 'react when a variable changes', 'let the designer pick which variable my component uses' or 'my number variable returns zero'. Covers the Variable interface, typed Get and Set, tags, list operations, VariablesManager lookups, change subscriptions and variable picker fields. Do NOT use for a new kind of value a variable can hold (see visual-script-custom-variable-types) or for saving variables to disk (see visual-script-save-custom-state)."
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

# Read and Write Variables from Code

A Visual Script variable is an ordered list of typed values. A variable with one value is a single value; one with many is a list. It comes in two forms that share the `Variable` interface: the `LocalVariable` component, which lives on a game object, and the `GlobalVariable` asset, which the whole project shares. Any value in the list can carry a tag, a name used to find it.

## When to use this skill

- A C# system must read or change values that designers also use in Events.
- Code needs to add, remove or reorder the items of a variable list.
- Code must find variables by tag without a direct reference.
- Code should react when a variable changes.
- A component should let the designer choose which variable it uses.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Variable values exist in Play mode. Reading them in Edit mode returns the authored defaults or nothing.

## Quick start

1. Reference a variable and use the typed accessors.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeScoreBoard : MonoBehaviour
{
    [SerializeField] private LocalVariable m_Score;

    public void AddPoints(int points)
    {
        if (this.m_Score == null) return;

        double current = this.m_Score.Get<double>();
        this.m_Score.Set(current + points);
    }
}
```

2. Add a **Visual Script > Local Variable** component to a game object, give it one number value, and assign it to the field.
3. In Play mode, call `AddPoints`. Events that read the same variable see the new value.

`Get<T>()` and `Set<T>(value)` with no index act on the first value, which is the whole variable when it holds one.

## Workflows

### Workflow: Read and write one value

**Goal:** typed access to a value in a variable.

**Steps:**
1. Hold the variable in a field typed `LocalVariable` (a component) or `GlobalVariable` (an asset). Both implement `Variable`, so helper methods can take a `Variable` parameter.
2. Read with `Get<T>()` or `Get<T>(index)`. The value converts when the stored type differs: a number read as `string` gives its text, a number read as `int` is truncated. An index out of range returns `default`.
3. Write with `Set<T>(value)` or `Set<T>(index, value)`.
4. Use the stored type when writing. Numbers are stored as `double`: writing a `double` updates the value in place, while writing a `float` or an `int` replaces the stored value with a new one each time.
5. Only write types a variable can hold. The built-in value types are in the package folder `Runtime/Variables/Variables/Values/`. For anything else, see `visual-script-custom-variable-types`.

**Expected result:** code and Events read the same value, and a write from either side is seen by the other.

### Workflow: Work with a variable as a list

**Goal:** add, remove and reorder values.

**Steps:**
1. Read the size with `Count`, or test `IsEmpty`.
2. Choose the operation:

| Call | Does |
| :--- | :--- |
| `Set(index, value)` | Replaces the value at `index`. **Appends** when `index` is out of range, negative included. |
| `Replace(index, value)` | Replaces the value at `index`. Does nothing when out of range. |
| `Insert(index, value)` | Inserts before `index`. Use `Count` to append. |
| `Remove(index)` | Removes the value at `index`. |
| `Move(from, to)` / `Swap(a, b)` | Reorders values. |
| `Contains(value)` | Tests for a value. |
| `Clear()` | Removes every value. |

3. When replacing must never grow the list, call `Replace`, not `Set`.
4. Loop by index. When the loop removes values, walk backwards.

```cs
using UnityEngine;
using VisualScript.Runtime;

public static class AcmeVariableLists
{
    public static double Sum(Variable variable)
    {
        if (variable == null) return 0d;

        double total = 0d;
        for (int i = 0; i < variable.Count; ++i)
        {
            total += variable.Get<double>(i);
        }

        return total;
    }

    public static void RemoveMissing(Variable variable)
    {
        if (variable == null) return;

        for (int i = variable.Count - 1; i >= 0; --i)
        {
            if (variable.Get<GameObject>(i) == null) variable.Remove(i);
        }
    }

    public static void Append<T>(Variable variable, T value)
    {
        if (variable == null) return;
        variable.Insert(variable.Count, value);
    }
}
```

**Expected result:** the list changes are visible in the variable's Inspector during Play mode and in every Event that reads it.

### Workflow: Use tags

**Goal:** address a value by name instead of position.

**Steps:**
1. Turn a tag into a position with `TagToIndex(tag)`. It returns `-1` when the variable has no value with that tag.
2. Read or write with that index. Check for `-1` first: `Set` with `-1` would append.
3. Read or change the tag of a position with `GetTag(index)` and `SetTag(index, tag)`.
4. Tags are `IdString` values. A string converts implicitly, and the id only keeps letters, digits, `-` and `_`.

```cs
using UnityEngine;
using VisualScript.Runtime;

public static class AcmeVariableTags
{
    private static readonly IdString TAG_HEALTH = new IdString("health");

    public static bool TryGetHealth(Variable variable, out double health)
    {
        health = 0d;
        if (variable == null) return false;

        int index = variable.TagToIndex(TAG_HEALTH);
        if (index < 0) return false;

        health = variable.Get<double>(index);
        return true;
    }
}
```

**Expected result:** the value is found whatever its position in the list.

### Workflow: Find variables without a reference

**Goal:** reach variables by tag from anywhere.

**Steps:**
1. Call `VariablesManager.Get(tag)` for the first variable that has a value with that tag, or `VariablesManager.GetList(tag)` for all of them. Both are Play mode calls.
2. Know what is searched: every Variable asset registered in the Visual Script settings, and every enabled `LocalVariable` component. A disabled component is not found.
3. `Get` returns `null` when nothing matches. `GetList` returns an empty view.
4. The result is the variable, not the value. Call `TagToIndex` on it to reach the tagged value.
5. Loop the list view with `foreach` or by index. It is a read-only view, not an `IEnumerable`, so LINQ does not apply.

```cs
using VisualScript.Runtime;

public static class AcmeVariableLookup
{
    private static readonly IdString TAG_COINS = new IdString("coins");

    public static double TotalCoins()
    {
        double total = 0d;

        foreach (Variable variable in VariablesManager.GetList(TAG_COINS))
        {
            int index = variable.TagToIndex(TAG_COINS);
            if (index >= 0) total += variable.Get<double>(index);
        }

        return total;
    }
}
```

**Expected result:** the code finds every active variable that carries the tag, with no scene search.

### Workflow: React when a variable changes

**Goal:** run code on a change without polling.

**Steps:**
1. Call `Subscribe(callback, args)` on the variable and keep the returned `Guid`.
2. Pass a context for the callback. The variable keeps its own copy, so a temporary `Args` in a `using` declaration is correct.
3. Call `Unsubscribe(id)` with the same `Guid` when done. Pair them in `OnEnable` and `OnDisable`.
4. The callback runs when a value is added, removed, reordered or set to a different value. Setting the same value again does not notify.

```cs
using System;
using UnityEngine;
using VisualScript.Runtime;

public class AcmeScoreLabel : MonoBehaviour
{
    [SerializeField] private LocalVariable m_Score;

    private Guid m_SubscriptionId;

    private void OnEnable()
    {
        if (this.m_Score == null) return;

        using Args args = Args.Get(this.gameObject, this.m_Score.gameObject);
        this.m_SubscriptionId = this.m_Score.Subscribe(this.OnChange, args);
    }

    private void OnDisable()
    {
        if (this.m_Score == null) return;
        this.m_Score.Unsubscribe(this.m_SubscriptionId);
    }

    private void OnChange(Args args)
    {
        Debug.Log($"Score is now {this.m_Score.Get<double>()}", this);
    }
}
```

**Expected result:** the callback runs once per change while the component is enabled.

### Workflow: Let the designer pick the variable

**Goal:** a component field with the same variable dropdown that nodes use.

**Steps:**
1. For "which variable", declare a `GetVariable` field. `Get(args)` returns the `Variable`, or `null`.
2. For "which value of which variable", declare a `GetVariableValue` field to read and a `SetVariableValue` field to write. Each draws the variable and a selector for the position (first, last, an index, a tag).
3. Resolve them with an `Args`, like any signal.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeDamageReceiver : MonoBehaviour
{
    [SerializeField] private SetVariableValue m_Health = new SetVariableValue();

    public void Damage(double amount, GameObject attacker)
    {
        using Args args = Args.Get(this.gameObject, attacker);

        double health = this.m_Health.Get<double>(args);
        this.m_Health.Set(System.Math.Max(0d, health - amount), args);
    }
}
```

**Expected result:** the Inspector shows a variable picker, and the component works with a Local Variable, a Variable asset or any other variable source the designer chooses.

## Verification

- Unity recompiles with no errors.
- In Play mode, a value written from code shows in the variable's Inspector.
- An Event that logs the variable prints the value the code wrote.
- A subscription callback logs once when an Event changes the variable, and not at all after the subscriber is disabled.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `Variable` | Interface | Shared API of both variable forms. |
| `LocalVariable` | Component | A variable on a game object. Menu **Visual Script > Local Variable**. |
| `GlobalVariable` | ScriptableObject | A project-wide variable. Menu **Create > Visual Script > Variable**. |
| `Get<T>()` / `Get<T>(int)` | Methods | Read the first value or the one at an index, converted to `T`. |
| `Set<T>(T)` / `Set<T>(int, T)` | Methods | Write the first value or the one at an index. Appends when out of range. |
| `Replace`, `Insert`, `Remove`, `Move`, `Swap`, `Contains`, `Clear` | Methods | List operations. |
| `Count` / `IsEmpty` / `IsLocal` | Properties | Size, emptiness and form. |
| `TagToIndex(IdString)` / `GetTag(int)` / `SetTag(int, IdString)` | Methods | Tag lookups and edits. |
| `Subscribe(Action<Args>, Args)` / `Unsubscribe(Guid)` | Methods | Change notifications. |
| `VariablesManager.Get(IdString)` / `GetList(IdString)` | Static methods | Find active variables by tag. |
| `GetVariable` | Signal field | Lets the designer pick a variable. |
| `GetVariableValue` / `SetVariableValue` | Field types | Let the designer pick a variable and a position; `Get<T>(args)`, `Set<T>(value, args)`. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| A read returns `0`, `null` or `false` | The index is out of range, the tag is missing, or the code ran in Edit mode. | Check `Count` and the `TagToIndex` result, and run in Play mode. |
| The list grows on every write | `Set` was called with an index out of range, often `-1` from a missing tag. | Check the index, or call `Replace`. |
| `VariablesManager.Get` returns `null` for an asset | The Variable asset is not registered in the Visual Script settings. | Ask the user to add it under **Window > Visual Script > Settings**, in the Variables section. |
| `VariablesManager.Get` misses a Local Variable | Its component or game object is disabled. | Enable it, or keep a direct reference. |
| Writing a custom class does nothing useful | The type has no variable value class. | Use a built-in type or see `visual-script-custom-variable-types`. |
| The change callback runs after the object is gone | `Unsubscribe` was not called. | Unsubscribe in `OnDisable` with the stored `Guid`. |
| `CS1061` on LINQ methods over `GetList` | The result is a read-only view. | Loop with `foreach` or by index. |

## Boundaries

- **New value types for variables.** See `visual-script-custom-variable-types`.
- **Saving variables.** Variable assets have their own save options, and Local Variables are saved through the Remember component. Custom saved state is in `visual-script-save-custom-state`.
- **Temporary named values without a component or asset** are the Memos module, a separate package.
- **Creating variables and their values in a scene or asset** is done by the user in the Inspector or by the Agents module.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/runtime/variables.md`.
