---
name: visual-script-node-conventions
description: "Use this skill whenever you write or review any Visual Script node class (Instruction, Condition, Trigger or signal source) and need its attributes, serialized fields, class name or title to follow the framework's conventions. Typical requests are 'my node does not show in the dropdown', 'which icon and color do I use', 'add a description and parameters to my instruction', 'what should I name this class', 'the node lost its values after I renamed it' or 'how do I get a component inside a node'. Do NOT use for the behavior of a specific node kind (see visual-script-custom-instructions, visual-script-custom-conditions, visual-script-custom-triggers, visual-script-custom-signals) or for publishing (see visual-script-publish-to-registry)."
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

# Follow Visual Script Node Conventions

Every Visual Script node is a plain `[Serializable]` C# class. Attributes on the class tell the editor how to list, search, draw and document it, and the editor finds the class by reflection once Unity compiles it. This skill covers what every node shares: attributes, serialized fields, names, titles and component lookups.

## When to use this skill

- You are about to write any Instruction, Condition, Trigger or signal source.
- A node compiles but is missing from its dropdown, has no icon, or cannot be found by search.
- A node needs a documented parameter list, a caveat, or a dependency notice.
- A class or field was renamed and existing scenes lost their values.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.

## Quick start

1. Start from this template. It is an Instruction, but the attribute block is the same for every node kind.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Set Light Intensity")]
[Category("Acme/Lights/Set Light Intensity")]

[Description("Changes the intensity of a Light component")]
[Image(typeof(IconBolt), ColorTheme.Type.Yellow)]

[Parameter("Light", "The game object with the Light component")]
[Parameter("Intensity", "The new intensity value")]
[Keywords("Brightness", "Lamp", "Glow")]

[Version(1, 0, 0)]
[MadeWithAI]

[Serializable]
public class InstructionAcmeSetLightIntensity : Instruction
{
    [SerializeField] private GetGameObject m_Light = new GetGameObject();
    [SerializeField] private GetNumber m_Intensity = new GetNumber(1f);

    protected override string GetTitle(GameObject source) => $"Set {this.m_Light} intensity to {this.m_Intensity}";

    protected override Awaitable Run(Args args)
    {
        GameObject target = this.m_Light.Get(args);
        if (target == null) return Done;

        Light light = target.Get<Light>();
        if (light != null) light.intensity = this.m_Intensity.GetFloat(args);

        return Done;
    }
}
```

2. Replace the title, category, description, parameters and keywords with the node's own.
3. Pick an icon and a color (see "Workflow: Pick an icon and a color").
4. Rename the class with the pattern for its kind and a vendor prefix (`Acme` above).
5. Save the file and let Unity recompile. No registration step exists.

## Workflows

### Workflow: Fill in the attributes

**Goal:** the node is listed, searchable and documented in the editor.

**Steps:**
1. Add the identity attributes. All four belong on every node.

| Attribute | Supplies |
| :--- | :--- |
| `[Title("…")]` | The display name. |
| `[Category("Path/To/Node")]` | Where it sits in the dropdown, with `/` between folders. It is also searched. |
| `[Description("…")]` | One or two sentences on what it does. |
| `[Image(typeof(IconX), ColorTheme.Type.Y)]` | The icon and its tint. An optional third argument is a badge type. |

2. Add the documentation attributes that apply.

| Attribute | Supplies |
| :--- | :--- |
| `[Parameter("Name", "Description")]` | One per configurable field. Repeatable. |
| `[Keywords("…", "…")]` | Extra search terms. Repeatable. |
| `[Note("…")]` | A caveat shown in the help window, such as a cost warning. Repeatable. |
| `[Dependency("Name", "https://…")]` | Something the node needs that is not Visual Script. Repeatable. |
| `[Version(1, 0, 0)]` | The node's own version. |
| `[Documentation("https://…")]` | A link to external documentation. |
| `[MadeWithAI]` | Declares that generative AI wrote the node. Add it to every node you generate. |

3. Add layout attributes only when the node needs them.

| Attribute | Effect |
| :--- | :--- |
| `[Inline("m_Field")]` | Draws that field inline with the title. |
| `[NestInnerList("m_Field")]` | Draws a nested `Conditions` field inside the node. |
| `[NestOuterList("m_Field")]` | Draws a nested `Instructions` field at the outer indentation. |
| `[Color(ColorName.X)]` | Tints the node's title text. |

4. For a signal source, add `[Get]`, `[Set]` or both. A source with neither appears in no dropdown.
5. Add `[Serializable]` last, directly above the class.
6. Write `[Description]` and `[Parameter]` before the body. If one sentence cannot describe the node, split it into two nodes.

**Expected result:** the node shows under its category, is found by its title, category words and keywords, and the help window lists its parameters.

### Workflow: Pick an icon and a color

**Goal:** a valid `[Image]` that matches the node's meaning.

**Steps:**
1. Icons are classes in the `VisualScript.Icons` namespace, one per file, named `Icon` plus a word. List the file names in the package folder `Runtime/Icons/Icons/` and pick the closest meaning. Do not guess a name: an icon class that does not exist is a compile error.
2. The color is a value of the `ColorTheme.Type` enum, declared in the package file `Runtime/Theme/ColorTheme.cs`. Read the enum and pick one of its values.
3. Optionally add a badge as the third argument. Badges are classes named `Badge` plus a word, in `Runtime/Icons/Badges/`.
4. Look at a built-in node of the same family and reuse its icon and color, so related nodes look alike.

**Expected result:** `[Image(typeof(IconName), ColorTheme.Type.Value)]` compiles and the node shows its icon.

### Workflow: Declare the serialized fields

**Goal:** the designer's choices are stored with the node and survive reloads.

**Steps:**
1. Make every configurable field `[SerializeField] private`, named `m_PascalCase`, and initialize it inline so a new node shows a sensible default.
2. Type fields as signals, not raw values: `GetGameObject` instead of `GameObject`, `GetNumber` instead of `float`, `GetString` instead of `string`. A signal lets the designer pick a constant, a variable, Self, Target or any other source. A raw field accepts one literal.
3. Use `[SerializeReference]` only for a field whose concrete type is chosen from a dropdown (a polymorphic field). Signals, `Instructions` and `Conditions` already handle that internally and take `[SerializeField]`.
4. Read a signal only inside the node's run method, with the `Args` it received: `this.m_Intensity.Get(args)`. Never cache the result in a field: the node instance is shared, and the value depends on the context.
5. Use a plain value (`float`, `bool`, an enum) only for settings that never need a source, such as a mode dropdown.

**Expected result:** the Inspector shows one row per field, each with a source dropdown.

### Workflow: Name the class and write its title

**Goal:** a unique class name and a readable collapsed line.

**Steps:**
1. Name the class by kind, with a short project or vendor tag so it cannot collide with a built-in or Registry node:

| Kind | Pattern | Example |
| :--- | :--- | :--- |
| Instruction | `Instruction<Tag><What>` | `InstructionAcmeSpawnWave` |
| Condition | `Condition<Tag><What>` | `ConditionAcmeIsWaveActive` |
| Trigger | `Trigger<Tag><What>` | `TriggerAcmeOnWaveStart` |
| Signal source | `Type<ValueType><Tag><Source>` | `TypeNumberAcmeWaveIndex` |

2. Override `GetTitle(GameObject source)` on Instructions, Conditions and Triggers. It returns the line shown when the node is collapsed. Interpolate the signal fields: their `ToString()` prints the chosen source.
3. Write a phrase that reads as English: `Set Player intensity to 2`. For a Condition, a statement. For a Trigger, the event without the leading "On": the framework adds it.
4. A signal source overrides `ToString()` instead. It is abstract, so the class does not compile without it.

**Expected result:** the collapsed node reads as a sentence that includes its configured values.

### Workflow: Rename a node without losing data

**Goal:** scenes and prefabs keep the node's values after a rename.

**Steps:**
1. Know the risk: nodes are stored by their full type name (class, namespace, assembly). Renaming any of the three makes every saved use of the node load as empty.
2. Avoid the rename when the node is already used in scenes, prefabs or assets.
3. If it must happen, add Unity's `[MovedFrom]` attribute (namespace `UnityEngine.Scripting.APIUpdating`) to the class with the old name, namespace or assembly. For a renamed field, use `[FormerlySerializedAs]`.
4. Open a scene that used the node and confirm its values are still there before continuing.

**Expected result:** existing uses of the node keep their configuration.

### Workflow: Get a component inside a node

**Goal:** fetch components without a search on every evaluation.

**Steps:**
1. Use the extension methods in `VisualScript.Runtime` on a `GameObject` or `Component`. They cache successful lookups in Play mode.

| Method | Does |
| :--- | :--- |
| `Get<T>()` | Returns the component, or `null`. |
| `TryGet<T>(out T)` | Returns `true` when it exists. |
| `Has<T>()` | Tests for it. A miss is not cached, so do not call it every frame on an object without `T`. |
| `Add<T>()` | Adds one. |
| `Require<T>()` | Returns the component, adding it when missing. |

2. From a `GetGameObject` field, `this.m_Field.Get<T>(args)` resolves the game object and the component in one call.
3. From the context, `args.SourceComponent<T>()` and `args.TargetComponent<T>()` do the same for Source and Target.
4. Always handle `null`: a signal resolves to nothing when the object was destroyed or never set.

**Expected result:** no `GetComponent` call in code that runs every frame.

## Verification

- Unity recompiles with no errors.
- The node appears in the right dropdown under its `[Category]` path, with its icon.
- Typing a keyword in the dropdown's search finds it.
- Collapsed, the node shows the `GetTitle` phrase with the chosen sources.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `[Title]`, `[Category]`, `[Description]`, `[Image]` | Attributes | Identity of a node. |
| `[Parameter]`, `[Keywords]`, `[Note]`, `[Dependency]`, `[Version]`, `[Documentation]`, `[MadeWithAI]` | Attributes | Documentation and search. |
| `[Inline]`, `[NestInnerList]`, `[NestOuterList]`, `[Color]` | Attributes | Layout. |
| `[Get]`, `[Set]` | Attributes | Put a signal source in the read or write dropdowns. |
| `ColorTheme.Type` | Enum | The tint options for `[Image]`. |
| `GetTitle(GameObject source)` | Protected virtual method | The collapsed line of an Instruction, Condition or Trigger. |
| `Get<T>()`, `TryGet<T>()`, `Has<T>()`, `Add<T>()`, `Require<T>()` | Extension methods | Cached component lookups on `GameObject` and `Component`. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The node is not in the dropdown | Missing `[Serializable]`, an abstract class, or a compile error elsewhere. | Add `[Serializable]`, make the class concrete, clear the Console. |
| A signal source is not in the dropdown | Neither `[Get]` nor `[Set]` is on the class. | Add the one that matches the overrides. |
| `CS0246` on an icon name | The icon class does not exist. | List `Runtime/Icons/Icons/` and use a real class name. |
| The node shows a class-like title | `GetTitle` is not overridden. | Override it and interpolate the signal fields. |
| Nodes became empty after a refactor | The class, namespace or assembly was renamed. | Restore the name or add `[MovedFrom]`. |
| A field only takes a fixed object | The field is a raw type. | Change it to the matching signal (`GetGameObject`, `GetNumber`…). |

## Boundaries

- **Behavior of each node kind.** Run methods, waiting, results and subscriptions are in `visual-script-custom-instructions`, `visual-script-custom-conditions`, `visual-script-custom-triggers` and `visual-script-custom-signals`.
- **The execution context.** Source, Target and parameters are in `visual-script-args-and-parameters`.
- **Registry limits.** Attribute length limits and the upload flow are in `visual-script-publish-to-registry`.
- **Custom Inspectors.** Writing a `PropertyDrawer` for a node is plain Unity editor scripting and is not covered.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/conventions.md`.
