---
name: visual-script-custom-variable-types
description: "Use this skill whenever a Visual Script variable must store a type that is not built in, such as your own struct, enum-like value or data class, and designers should be able to pick it in the type dropdown of Local Variables and Variable assets. Typical requests are 'store my struct in a Visual Script variable', 'add a new variable type', 'my type is missing from the variable dropdown', 'writing my class into a variable does nothing' or 'all my enemies share the same variable value'. Covers TVariableValue, registration, the required constructors, Clone, conversion and the companion pieces a full type needs. Do NOT use for reading or writing existing variable types (see visual-script-variables-from-code) or for values computed on the fly (see visual-script-custom-signals)."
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

# Add a Custom Variable Type

Each value in a Visual Script variable is held by a small class derived from `TVariableValue<T>`, one class per storable type. Writing such a class and registering it adds the type to the dropdown of every Local Variable and Variable asset, and lets code write that type into variables.

## When to use this skill

- Designers need to store a project-specific type in variables.
- `Set` with a custom type has no effect, or the type is missing from the variable type dropdown.
- Instances of a prefab unexpectedly share one variable value.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- The type to store is serializable by Unity (a `[Serializable]` struct or class, or a Unity object type).

## Quick start

1. Confirm a new type is really needed (see "Workflow: Decide whether a new type is needed").
2. Create a C# file under `Assets/` with the type and its value class.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Serializable]
public struct AcmeDamage
{
    public float amount;
    public string kind;

    public override string ToString() => $"{this.amount} {this.kind}";
}

[Title("Damage")]
[Category("Acme/Damage")]

[Image(typeof(IconCubeSolid), ColorTheme.Type.Red)]
[Keywords("Hit", "Attack")]
[MadeWithAI]

[Serializable]
public class VariableValueAcmeDamage : TVariableValue<AcmeDamage>
{
    #if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    #endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitializeOnLoad()
    {
        Register(typeof(AcmeDamage), typeof(VariableValueAcmeDamage));
    }

    [SerializeField] private AcmeDamage m_Value;

    public override AcmeDamage Value
    {
        get => this.m_Value;
        set => this.m_Value = value;
    }

    public VariableValueAcmeDamage() : this(default)
    { }

    public VariableValueAcmeDamage(AcmeDamage value) : base(value)
    { }

    public override VariableValueBase Clone() => new VariableValueAcmeDamage(this.m_Value);

    public override string ToString() => this.m_Value.ToString();
}
```

3. Save and let Unity recompile.
4. In a Local Variable, add a value and open its type dropdown: **Damage** is listed under **Acme**.

## Workflows

### Workflow: Decide whether a new type is needed

**Goal:** avoid maintaining a type that an existing one covers.

**Steps:**
1. Check the alternatives:

| The data is | Use instead |
| :--- | :--- |
| A data asset of your own | **Scriptable Object**, which accepts any asset. |
| A component | **Game Object**, then resolve the component. |
| A small struct | Several tagged values in one variable. |
| An enum | A **Number** or a **String**. |

2. Write a new type only when designers must store, list and save the value as one unit across several systems.
3. Tell the user that a complete type needs more than the value class (see "Workflow: Complete the type for designers").

**Expected result:** a decision, with the cheaper alternative used when it fits.

### Workflow: Write the value class

**Goal:** the type is storable and listed.

**Steps:**
1. Derive from `TVariableValue<T>` and add `[Serializable]`, `[Title]`, `[Category]` and `[Image]`. Name the class `VariableValue<Tag><Type>`.
2. Add the registration method exactly as in the Quick start: a private static method with both `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` and, inside `#if UNITY_EDITOR`, `[UnityEditor.InitializeOnLoadMethod]`. It calls `Register(typeof(T), typeof(ThisClass))`.
3. Add a `[SerializeField] private T m_Value;` field and override `Value` to read and write it.
4. Add both constructors, public: a parameterless one, and one that takes `T` and passes it to `base`. The framework creates values by calling the second one through reflection.
5. Override `Clone()` and `ToString()`. Both are abstract.
6. Each part has a job:

| Member | Without it |
| :--- | :--- |
| `Register` call | Writing a `T` into a variable has no class to create, so the write stores nothing. |
| Constructor taking `T` | Creating the value from code throws. |
| Parameterless constructor | Unity cannot create the class from the type dropdown or from serialized data. |
| `Clone()` | The class does not compile. Variables copy their authored values through it when they wake. |
| `ToString()` | The class does not compile. It is the text shown for the value. |

7. To register more than one C# type for the same class (a base type and its subtypes, for example), call `Register` once per type.

**Expected result:** the type appears in the variable type dropdown, and `variable.Set(new AcmeDamage { … })` stores it.

### Workflow: Clone correctly

**Goal:** prefab instances and repeated plays do not share a value.

**Steps:**
1. Determine whether `T` is a struct or a class.
2. For a struct, or an immutable class, passing `this.m_Value` to the constructor is a correct copy.
3. For a mutable class, create a new object in `Clone()` and copy its fields. Copying the reference would make every variable cloned from the same authored value point to one object, so changing it on one enemy changes it on all.
4. For a Unity object reference (an asset, a component), copy the reference. The value is the reference, not the object.

```cs
using System;
using System.Collections.Generic;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Serializable]
public class AcmeLoadout
{
    public string title = string.Empty;
    public List<string> items = new List<string>();

    public AcmeLoadout Copy()
    {
        return new AcmeLoadout
        {
            title = this.title,
            items = new List<string>(this.items)
        };
    }
}

[Title("Loadout")]
[Category("Acme/Loadout")]

[Image(typeof(IconCubeSolid), ColorTheme.Type.Blue)]
[MadeWithAI]

[Serializable]
public class VariableValueAcmeLoadout : TVariableValue<AcmeLoadout>
{
    #if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    #endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitializeOnLoad()
    {
        Register(typeof(AcmeLoadout), typeof(VariableValueAcmeLoadout));
    }

    [SerializeField] private AcmeLoadout m_Value = new AcmeLoadout();

    public override AcmeLoadout Value
    {
        get => this.m_Value;
        set => this.m_Value = value ?? new AcmeLoadout();
    }

    public VariableValueAcmeLoadout() : this(new AcmeLoadout())
    { }

    public VariableValueAcmeLoadout(AcmeLoadout value) : base(value)
    { }

    public override VariableValueBase Clone() => new VariableValueAcmeLoadout(this.m_Value.Copy());

    public override string ToString() => this.m_Value.title;
}
```

**Expected result:** changing the value on one instance leaves the others untouched.

### Workflow: Read and write the type from code

**Goal:** code uses the new type like a built-in one.

**Steps:**
1. Write with `variable.Set(value)` or `variable.Insert(index, value)`. The registered class is created for you.
2. Read with `variable.Get<AcmeDamage>()`. When the stored value has another type, the read goes through the framework's conversion and returns `default` when no conversion exists.
3. Reading the custom type as `string` returns its text; make the type's own `ToString` meaningful.

**Expected result:** a round trip through a variable returns the value that was written.

### Workflow: Complete the type for designers

**Goal:** designers can use the stored value, not only hold it.

**Steps:**
1. List what the type still lacks. A value class alone lets designers store and list the value. To act on it they also need:

| Also write | So that |
| :--- | :--- |
| A signal type with sources that read and write a variable | Fields in Instructions can take the value. See `visual-script-custom-signals`. |
| A Condition that compares two values | Designers can branch on it. See `visual-script-custom-conditions`. |
| A `PropertyDrawer` for `T`, when Unity's default drawing is not enough | The value is easy to edit in the Inspector. |

2. Offer the smaller option again if the list is too long: a **Scriptable Object** value already has all of these.
3. Check saving. Variable values are saved with their variable, so a type Unity's serializer handles is saved with no extra work. A value that references a scene object cannot be restored from text and needs its own save logic (`visual-script-save-custom-state`).

**Expected result:** an agreed list of the classes to write for the type.

## Verification

- Unity recompiles with no errors.
- The type appears in the type dropdown of a Local Variable's value.
- In Play mode, `variable.Set(value)` followed by `variable.Get<T>()` returns the value written.
- Two instances of one prefab with the variable hold independent values after one of them changes it.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `TVariableValue<T>` | Abstract class | Base of a storable value of type `T`. |
| `Value` | Abstract property | Reads and writes the stored value. |
| `Register(Type, Type)` | Protected static method | Maps a C# type to its value class. |
| `Clone()` | Abstract method | Returns an independent copy. |
| `ToString()` | Abstract method | The text shown for the value. |
| `TryConvert<U>()` | Method | Converts the value to another type; overridable. |
| `VariableValueBase` | Abstract class | Non-generic base, the return type of `Clone`. |
| `[Inline(nameof(m_Value))]` | Attribute | Draws that single field inline with the type name, as the built-in types do. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The type is not in the dropdown | `[Serializable]` is missing, or the class is abstract or generic. | Make it a concrete `[Serializable]` class. |
| `Set` from code stores nothing | `Register` never ran: the method lacks one of its two attributes or is not static. | Copy the registration block exactly. |
| `MissingMethodException` when writing from code | The constructor that takes `T` is missing or not public. | Add `public VariableValueX(T value) : base(value)`. |
| All instances share the value | `Clone()` copies a reference to a mutable class. | Deep-copy in `Clone()`. |
| The value resets after loading a save | `T` holds something the serializer cannot write, such as a scene reference. | Store plain data, or save it with a Memory. |
| `NullReferenceException` in `ToString` or `Clone` | A class-typed value is `null`. | Initialize the field and guard the setter, as in the Loadout example. |

## Boundaries

- **Using variables.** Reading, writing, tags and lists are in `visual-script-variables-from-code`.
- **Signal types and sources for the new type.** See `visual-script-custom-signals`.
- **Saving state that plain serialization cannot handle.** See `visual-script-save-custom-state`.
- **Inspector drawers** are plain Unity editor scripting and are not covered.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/extending/variables.md`.
