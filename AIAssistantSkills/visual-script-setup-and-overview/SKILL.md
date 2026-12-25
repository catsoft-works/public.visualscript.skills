---
name: visual-script-setup-and-overview
description: "Use this skill whenever a task involves Visual Script by Catsoft Works and you need to check that it is installed, decide where a C# script that extends it goes, or pick the right extension point. Typical requests are 'add a custom node to Visual Script', 'which base class do I use', 'my script cannot find VisualScript.Runtime', 'set up an assembly definition for my nodes' or 'how do I extend Visual Script'. It also lists every other Visual Script skill. Do NOT use for writing one specific kind of node or integration (see the skill named for it, such as visual-script-custom-instructions) or for building Events inside scenes and prefabs (see Boundaries)."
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

# Set Up Visual Script for Scripting

Visual Script lets designers build game logic from Events: Triggers decide when an Event runs, and Instructions decide what it does. Every part of it can be extended from C#. This skill checks the install, places your scripts so they compile, and routes you to the skill for the kind of extension you need.

## When to use this skill

- Before the first Visual Script scripting task in a project, to confirm the package and the Unity version.
- When a script that uses `VisualScript.Runtime` does not compile.
- When you know what the user wants ("a new action", "a value designers can pick", "save my component") but not which base class or skill covers it.

## Prerequisites

- **Visual Script 1.0.8 or newer is installed.** The package is `works.catsoft.visualscript`. It is installed when it appears in `Packages/manifest.json` or has a folder under `Packages/`. If it is missing, stop and tell the user to install it from the Unity Asset Store (`https://assetstore.unity.com/packages/tools/visual-scripting/visual-script-426026`) through `Window > Package Manager > My Assets`. Do not write Visual Script code into a project that does not have it.
- **Unity 6000.7 or newer.**
- **The Input System package is enabled.** Unity installs it as a dependency and asks to restart the Editor; the user must accept.

## Quick start

1. Confirm `works.catsoft.visualscript` is in `Packages/manifest.json`, or that `Packages/works.catsoft.visualscript/` exists.
2. Pick the extension point from the table in "Workflow: Choose the extension point".
3. Create the script under `Assets/`, for example `Assets/Scripts/VisualScript/`. A script in a folder with no assembly definition compiles against Visual Script with no extra setup.
4. Open the skill named in the table and follow its quick start.
5. Let Unity recompile and check that the Console shows no errors from the new file.

## Workflows

### Workflow: Check the install

**Goal:** know that Visual Script is present and which version it is.

**Steps:**
1. Read `Packages/manifest.json` and look for `works.catsoft.visualscript`. An embedded copy has no manifest entry: look for the folder `Packages/works.catsoft.visualscript/` instead.
2. Read the version from that package's `package.json`. On disk the package is at `Packages/works.catsoft.visualscript/` when embedded, or at `Library/PackageCache/works.catsoft.visualscript@<hash>/` when installed from the Asset Store.
3. If the version is lower than 1.0.8, tell the user that these skills were verified against 1.0.8 and that some types may differ.

**Expected result:** the package name and version, or a clear message that Visual Script is not installed.

### Workflow: Place a script so it compiles

**Goal:** a new script can use `VisualScript.Runtime` types.

**Steps:**
1. Create the script under `Assets/`. Never create or edit files inside `Packages/works.catsoft.visualscript/` or `Library/PackageCache/`: the package is read-only for customers and an update replaces it.
2. Check whether the folder, or a parent folder, contains an `.asmdef` file.
   - **No `.asmdef`:** nothing else to do. Visual Script's assemblies are auto-referenced.
   - **An `.asmdef` exists:** add `VisualScript.Runtime.Core` to its `references`. Editor-only code (drawers, windows) needs an editor assembly that references both `VisualScript.Runtime.Core` and `VisualScript.Editor.Core`.
3. Add the `using` lines the script needs: `VisualScript.Runtime` for almost everything, and `VisualScript.Icons` for the icon classes used by `[Image]`.
4. Keep anything that uses `UnityEditor` out of runtime assemblies, or guard it with `#if UNITY_EDITOR`. Otherwise the player build fails.

A minimal assembly definition for a folder of runtime nodes:

```json
{
    "name": "MyGame.VisualScript",
    "references": ["VisualScript.Runtime.Core"],
    "autoReferenced": true
}
```

**Expected result:** Unity recompiles with no `CS0246` errors for `VisualScript` namespaces.

### Workflow: Choose the extension point

**Goal:** pick the narrowest base class that matches the behavior, and the skill that covers it.

**Steps:**
1. Find the row that matches what the user asked for.

| The user wants | Derive from or use | Skill |
| :--- | :--- | :--- |
| A new action in an Instructions list | `Instruction` | `visual-script-custom-instructions` |
| A new check in a Conditions list | `Condition` | `visual-script-custom-conditions` |
| A new way to start an Event | `Trigger` | `visual-script-custom-triggers` |
| A new source for a value in a dropdown | A `Type…` base such as `TypeNumber` | `visual-script-custom-signals` |
| The right attributes, names and titles on any node | `[Title]`, `[Category]`, `[Image]`… | `visual-script-node-conventions` |
| To pass Source, Target or extra data through a chain | `Args` | `visual-script-args-and-parameters` |
| To run designer-made logic from their own component | `Event`, `RunnerInstructions` | `visual-script-run-logic-from-code` |
| To read or write variables from C# | `Variable`, `VariablesManager` | `visual-script-variables-from-code` |
| A new type that variables can store | `TVariableValue<T>` | `visual-script-custom-variable-types` |
| To save a component's state, or call save and load | `Memory`, `ISaveLoad`, `SaveLoadManager` | `visual-script-save-custom-state` |
| Another save destination, format or cipher | `StorageBase`, `SerializerBase`, `EncryptionBase` | `visual-script-custom-save-backends` |
| A new tab in the Settings window | `TRepository<T>`, `TAsset<T>` | `visual-script-custom-settings` |
| To reuse spawned game objects from C# | `PoolManager` | `visual-script-pooling-from-code` |
| To play sounds or change volumes from C# | `AudioManager`, `VolumeManager` | `visual-script-audio-from-code` |
| To share a node with other developers | The Registry | `visual-script-publish-to-registry` |

2. When two rows fit, prefer the one that composes better:
   - If it **does** something, it is an Instruction. If it **computes** something, it is a signal source.
   - A boolean signal source works in every boolean field and still works as a check. Write a Condition only when the check reads better as a guard.
   - Before writing a Trigger that watches a value, write a signal source that reports changes: the built-in change Triggers can then observe it.
3. Check that the behavior does not exist already (next workflow).

**Expected result:** one base class and one skill to open.

### Workflow: Find a built-in node to copy from

**Goal:** reuse an existing node, or use it as a verified template.

**Steps:**
1. Search the package source by name. The folders are, inside the package:
   - `Runtime/VisualScripting/Instructions/Collection/` for Instructions, one folder per category.
   - `Runtime/VisualScripting/Conditions/Collection/` for Conditions.
   - `Runtime/VisualScripting/Events/Collection/` for Triggers.
   - `Runtime/Signals/Types/<ValueType>/` for signal sources.
   - `Runtime/Generated/` for the nodes generated from the Unity API. There are thousands: search this folder by class or member name, never read it whole.
2. Search by the words a designer would use: every node has a `[Title]`, `[Category]` and `[Keywords]`.
3. If a built-in node already does the job, tell the user its title and category instead of writing a new one.
4. If two existing signals nested in one another give the value, prefer that over a new source.
5. The online reference lists every node with its parameters: `https://docs.visualscript.dev/docs/manual/reference/index.md`.

**Expected result:** either an existing node to use, or a built-in class with the same shape as the one you are about to write.

### Workflow: Import the example scenes

**Goal:** give the user working scenes for each system.

**Steps:**
1. Ask the user to open `Window > Package Manager`, select **Visual Script**, open the **Samples** tab and press **Import** next to **Get Started**.
2. The scenes are copied under `Assets/Samples/`. Each one isolates one behavior.

**Expected result:** a `Get Started` folder under `Assets/Samples/` with numbered folders per topic.

## Verification

- `Packages/manifest.json` or the `Packages/` folder shows `works.catsoft.visualscript`.
- A script with `using VisualScript.Runtime;` compiles with no errors in the Console.
- `Window > Visual Script > Settings` opens the Settings window. If the menu is missing, the package did not compile: read the Console.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `VisualScript.Runtime.Core` | Assembly | Everything that ships in a build. Reference it from runtime assembly definitions. |
| `VisualScript.Editor.Core` | Assembly | Inspectors, drawers, windows. Reference it only from editor assemblies. |
| `VisualScript.Runtime` | Namespace | Almost all of the runtime API. |
| `VisualScript.Runtime.UI` | Namespace | Unity UI helpers. |
| `VisualScript.Runtime.UIToolkit` | Namespace | Runtime UI Toolkit helpers. |
| `VisualScript.Icons` | Namespace | The icon classes that `[Image]` takes. |
| `VisualScript.Editor` | Namespace | Editor-only types. |
| `Event` | Component | Holds Triggers and Instructions. Added by `GameObject > Visual Script > Event`. |
| `Window > Visual Script > Settings` | Menu item | Opens project settings, Global Variables and the Registry. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| `CS0246: The type or namespace name 'VisualScript' could not be found` | The script is in a folder with an `.asmdef` that does not reference Visual Script. | Add `VisualScript.Runtime.Core` to that `.asmdef`. |
| The build fails on `UnityEditor` types, the Editor compiles fine | Editor code is inside a runtime assembly. | Move it to an editor assembly or guard it with `#if UNITY_EDITOR`. |
| A new node does not show in the dropdown | The file has a compile error, or the class has no `[Serializable]`. | Fix the Console errors first. Then see `visual-script-node-conventions`. |
| Changes inside the package folder disappear | The package was updated or re-resolved. | Never edit the package. Keep project code under `Assets/`. |
| Input Triggers do nothing | The Input System is not the active input handling. | The user enables it in Player Settings and restarts the Editor. |

## Boundaries

- **Building Events in scenes and prefabs.** These skills cover C# that extends Visual Script. Adding Events, Triggers and Instructions to game objects is done by the user in the Inspector, or by the separate Agents module (`https://docs.visualscript.dev/docs/agents/index.md`) when it is installed.
- **Other Visual Script modules.** Alias, Memos, Functions, Toasts, Audio Presets, Audio Unity and AES256 are separate packages with their own documentation at `https://docs.visualscript.dev`.
- **Game Creator packages.** Characters, Inventory, Dialogue, Stats and the rest are separate products built on Visual Script. Nothing here describes their API.
- **Unity itself.** For general Unity scripting, UI or build problems, use Unity's own documentation.
