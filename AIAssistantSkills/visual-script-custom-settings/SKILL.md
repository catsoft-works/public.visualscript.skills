---
name: visual-script-custom-settings
description: "Use this skill whenever a project-wide configuration section must be added to the Visual Script Settings window from C#, or code needs to read such settings at runtime. Typical requests are 'add my own section to the Visual Script settings', 'create global settings for my system', 'where do I put project-wide defaults', 'read my settings from code', 'my settings section does not appear' or 'my settings changed by themselves after playing'. Covers the repository class, the asset class, the generated asset, Settings.Get and the read-only rule. Do NOT use for values that change during play or belong to the player (see visual-script-variables-from-code and visual-script-save-custom-state) or for per-object configuration."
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

# Add a Custom Settings Section

The Visual Script Settings window (**Window > Visual Script > Settings**) lists one section per settings asset. A section is made of two classes: a **repository**, a serializable class that holds the values, and an **asset**, a `ScriptableObject` that wraps the repository and tells the window its name, icon and order. The editor creates the asset file by itself, and runtime code reads the repository with `Settings.Get<T>()`.

## When to use this skill

- A system needs values that a designer sets once for the whole project.
- Code must read those values at runtime, in any scene.
- A custom section is missing from the Settings window.
- Settings were changed by code during play.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The scripts live under `Assets/`, in a runtime assembly that references `VisualScript.Runtime.Core` (not an Editor-only one). See `visual-script-setup-and-overview`.
- The values are authored configuration. See "Workflow: Decide what belongs in settings" when unsure.

## Quick start

1. Create the repository in its own file.

```cs
using System;
using UnityEngine;
using VisualScript.Runtime;

[Serializable]
[Repository(ID)]
public class AcmeGameRepository : TRepository<AcmeGameRepository>
{
    public const string ID = "acme.game";

    [SerializeField] private float m_RespawnDelay = 3f;
    [SerializeField] private bool m_SkipIntro;

    public override string Id => ID;

    public float RespawnDelay => this.m_RespawnDelay;
    public bool SkipIntro => this.m_SkipIntro;
}
```

2. Create the asset class in a file with the same name as the class (`AcmeGameAsset.cs`). Unity requires this for a `ScriptableObject`.

```cs
using VisualScript.Icons;
using VisualScript.Runtime;

public class AcmeGameAsset : TAsset<AcmeGameRepository>
{
    public override IIcon Icon => new IconCog(ColorTheme.Type.TextLight);
    public override string Name => "Acme Game";
    public override int Priority => 20;
}
```

3. Save both files and let Unity recompile. After the reload, the editor creates `Assets/Plugins/VisualScript/Resources/acme.game.asset`.
4. Open **Window > Visual Script > Settings**: **Acme Game** is in the sidebar and shows the two fields.
5. Read the values from code with `Settings.Get<AcmeGameRepository>().RespawnDelay`.

## Workflows

### Workflow: Decide what belongs in settings

**Goal:** only authored, project-wide configuration goes in a repository.

**Steps:**
1. Compare the value with this table:

| Settings | Not settings |
| :--- | :--- |
| Project-wide defaults | Per-object configuration (a field on the component) |
| Asset references a system needs everywhere | Runtime state |
| Feature toggles decided before a build | Player preferences (a saved variable) |
| Tuning values shared by every scene | Anything that changes during play |

2. When the value changes during play or belongs to the player, stop and use a variable or saved state instead.

**Expected result:** a list of fields that are safe to treat as read-only at runtime.

### Workflow: Write the repository

**Goal:** a serializable class that holds the values.

**Steps:**
1. Derive from `TRepository<T>` with the class itself as `T`. Add `[Serializable]` and `[Repository(ID)]`.
2. Declare `public const string ID` and return it from `Id`. The id:
   - identifies the section and becomes the asset's file name, so use only characters valid in a file name;
   - must be unique in the project: prefix it with the project or vendor name;
   - must not change once the asset exists, or a new empty asset is created and the old values are orphaned.
3. Declare the values as `[SerializeField] private` fields with inline defaults, and expose them through read-only properties.
4. Keep a public parameterless constructor (the implicit one is enough). The framework creates the class with `new`.
5. Override `OnInitialize()` for work that must run once, the first time the repository is read in Play mode.
6. Use plain values for editor-time configuration. A signal field is evaluated with an empty context here (`Args.None`), so only sources that need no Source or Target make sense.

**Expected result:** the class compiles. Nothing shows yet: the window needs the asset class.

### Workflow: Write the asset

**Goal:** the section appears in the Settings window.

**Steps:**
1. Derive from `TAsset<TRepository>` in a file named after the class.
2. Override the display members:

| Member | Controls |
| :--- | :--- |
| `Icon` | The sidebar icon: `new IconX(ColorTheme.Type.Y)`. Pick a real icon class from the package folder `Runtime/Icons/Icons/`. |
| `Name` | The sidebar label. |
| `Priority` | The sort order. Lower is higher in the list. The default is 10. |
| `IsFullScreen` | Whether the panel uses the full window width. |

3. Do not create the asset file by hand. After the next script reload the editor creates one asset per asset class under `Assets/Plugins/VisualScript/Resources/`, named after the repository id.
4. Tell the user to commit that asset, so the team shares the configuration.

**Expected result:** the section is listed in the window and draws the repository's fields with Unity's default Inspector.

### Workflow: Read settings at runtime

**Goal:** any code reads the configured values.

**Steps:**
1. Call `Settings.Get<AcmeGameRepository>()` and read its properties. `AcmeGameRepository.Get` is the same call.
2. In Play mode and in builds the repository is loaded once and cached. In the Editor outside Play mode it is read again on every call, so Inspector edits apply at once.
3. Treat the result as read-only. Writing to a repository at runtime changes the project asset while in the Editor and does nothing lasting in a build.
4. When no asset exists yet, `Get` returns a repository with the default values, so the call never returns `null` for a correctly declared repository.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeRespawner : MonoBehaviour
{
    public async Awaitable Respawn(GameObject target)
    {
        float delay = Settings.Get<AcmeGameRepository>().RespawnDelay;
        await Awaitable.WaitForSecondsAsync(delay, this.destroyCancellationToken);

        if (target != null) target.SetActive(true);
    }
}
```

**Expected result:** the code uses the value set in the Settings window, in the Editor and in a build.

### Workflow: Customize how the section is drawn

**Goal:** a layout other than the default field list.

**Steps:**
1. Write a `PropertyDrawer` for the repository type in an Editor assembly, with `[CustomPropertyDrawer(typeof(AcmeGameRepository))]`, and build its UI in `CreatePropertyGUI`.
2. Skip this when the default list of fields is good enough: Unity attributes such as `[Header]`, `[Tooltip]` and `[Range]` already work on the fields.

**Expected result:** the section draws with the custom layout.

## Verification

- Unity recompiles with no errors.
- The asset exists at `Assets/Plugins/VisualScript/Resources/<id>.asset`.
- The section appears in **Window > Visual Script > Settings** with its name and icon.
- Changing a value in the window and reading it from code in Play mode returns the new value.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `TRepository<T>` | Abstract class | Base of a settings repository. |
| `[Repository(id)]` | Attribute | Links the repository to its asset by id. |
| `Id` | Abstract property | The id; return the same constant given to the attribute. |
| `OnInitialize()` | Virtual method | Runs once when the repository is first read in Play mode. |
| `TAsset<T>` | Abstract class | The `ScriptableObject` that wraps the repository. |
| `Icon`, `Name`, `Priority`, `IsFullScreen` | Members of the asset | How the section is listed. |
| `Settings.Get<T>()` | Static method | Returns the repository. |
| `TRepository<T>.Get` | Static property | The same, from the repository type. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The section is not in the window | The asset class is missing, or its file name differs from the class name. | Add the `TAsset<T>` class in a file named after it. |
| The window shows defaults and edits are lost | The `[Repository]` id and the `Id` property differ. | Return the same constant from both. |
| A second, empty asset appeared | The id was changed after the first asset was created. | Restore the id, or move the values and delete the old asset with the user's agreement. |
| `CS0310` on `TRepository<T>` | The repository has no public parameterless constructor. | Remove the custom constructor or add a parameterless one. |
| Values changed after a play session | Code wrote to the repository at runtime. | Keep it read-only; move changing values to variables. |
| The settings are missing in a build | The scripts are in an Editor-only assembly. | Move the repository and asset to a runtime assembly. |

## Boundaries

- **Player preferences and runtime values.** Use variables (`visual-script-variables-from-code`) and the save system (`visual-script-save-custom-state`).
- **Built-in sections.** Changing Visual Script's own settings is done by the user in the window.
- **Drawers.** A custom layout is plain Unity editor scripting.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/extending/settings.md`.
