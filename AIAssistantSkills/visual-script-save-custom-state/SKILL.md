---
name: visual-script-save-custom-state
description: "Use this skill whenever custom game state must be saved and loaded through Visual Script's save system from C#: a Memory that the Remember component uses to store one aspect of a game object, an ISaveLoad implementation that makes your own component or asset save itself, or calls to SaveLoadManager to save, load, delete and query profiles. Typical requests are 'save my component with Visual Script', 'add a custom memory to Remember', 'make my manager persist between sessions', 'save the game from code', 'check if a save slot exists', 'my data is not restored after loading' or 'state leaks into a new game'. Do NOT use for changing where or how save data is written (see visual-script-custom-save-backends) or for reading variables (see visual-script-variables-from-code)."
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

# Save and Load Custom State

Visual Script's save system asks every registered participant for its data, writes the result under a profile (a save slot), and hands the data back on load. Custom state joins in one of two ways: a **Memory**, which a designer adds to a **Remember** component to save one aspect of a game object, or the **`ISaveLoad`** interface, which makes your own component or asset a participant. `SaveLoadManager` is the code entry point for saving, loading and deleting.

## When to use this skill

- A component the user does not own (Unity's or a third party's) should be saved per object.
- The user's own manager, component or asset should save itself.
- Code must save, load, delete or query profiles.
- Saved data is not restored, or old state survives into a new game.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Saving and loading run in Play mode only.

## Quick start

1. Choose the form:

| Write a | When |
| :--- | :--- |
| **Memory** | The state is on a component you do not own, or saving should be opt-in per object. |
| **`ISaveLoad`** | It is your own component or asset and should always save itself. |

2. For your own component, implement `ISaveLoad`:

```cs
using System;
using UnityEngine;
using VisualScript.Runtime;

public class AcmeScoreKeeper : MonoBehaviour, ISaveLoad
{
    [Serializable]
    public class Data
    {
        public int version = 1;
        public int score;
    }

    [SerializeField] private SaveOptions m_SaveOptions = new SaveOptions();
    [SerializeField] private int m_Score;

    private void Awake() => SaveLoadManager.Subscribe(this);
    private void OnDestroy() => SaveLoadManager.Unsubscribe(this);

    IdString ISaveLoad.Id => this.m_SaveOptions.Id;
    Type ISaveLoad.Type => typeof(Data);

    bool ISaveLoad.CanSave => this.m_SaveOptions.CanSave;
    bool ISaveLoad.IsShared => this.m_SaveOptions.Location == SaveLocation.Shared;
    bool ISaveLoad.IsPersistent => false;

    void ISaveLoad.OnReset() => this.m_Score = 0;

    object ISaveLoad.OnSave() => new Data { score = this.m_Score };

    Awaitable ISaveLoad.OnLoad(object value)
    {
        if (value is Data data) this.m_Score = data.score;
        return AwaitableUtils.DontAwait;
    }
}
```

3. Save and let Unity recompile. The component shows a **Save Options** block with its id and location.
4. In Play mode, `SaveLoadManager.Save(0)` writes profile 0 and `await SaveLoadManager.Load(0)` restores it.

## Workflows

### Workflow: Write a Memory

**Goal:** designers can add a new kind of saved state to any Remember component.

**Steps:**
1. Derive from `Memory` and add `[Serializable]`, `[Title]`, `[Category]`, `[Image]` and `[Description]`. Name the class `Memory<Tag><What>`.
2. Nest a `[Serializable]` class derived from `Memory.Data`. It holds everything needed to restore the state:
   - Only values Unity can serialize, and only values that still mean something in a later session: numbers, strings, vectors, ids, names. No object references, no indices into runtime lists.
   - A public parameterless constructor, required to read it back.
   - `OnLoad(GameObject gameObject)`, which applies the values to the object. Return `AwaitableUtils.DontAwait` when nothing needs to be awaited.
3. Override `OnSave(GameObject gameObject)` to capture the state into a new `Data`.
4. Override `Title` with the label shown in the Remember component.
5. Restore defensively. The object being loaded may have changed since the save: null-check every component and leave state alone when data is missing. An exception inside `OnLoad` aborts the load.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Audio Source Levels")]
[Category("Acme/Audio Source Levels")]

[Description("Stores the volume and pitch of the Audio Source component")]
[Image(typeof(IconHeadset), ColorTheme.Type.Yellow)]
[MadeWithAI]

[Serializable]
public class MemoryAcmeAudioSourceLevels : Memory
{
    [Serializable]
    public class DataLevels : Data
    {
        [SerializeField] private bool m_HasValue;
        [SerializeField] private float m_Volume;
        [SerializeField] private float m_Pitch;

        public DataLevels()
        { }

        public DataLevels(AudioSource source)
        {
            this.m_HasValue = true;
            this.m_Volume = source.volume;
            this.m_Pitch = source.pitch;
        }

        public override Awaitable OnLoad(GameObject gameObject)
        {
            if (!this.m_HasValue) return AwaitableUtils.DontAwait;

            AudioSource source = gameObject.Get<AudioSource>();
            if (source != null)
            {
                source.volume = this.m_Volume;
                source.pitch = this.m_Pitch;
            }

            return AwaitableUtils.DontAwait;
        }
    }

    protected override string Title => "Audio Source Levels";

    public override Data OnSave(GameObject gameObject)
    {
        AudioSource source = gameObject.Get<AudioSource>();
        return source != null ? new DataLevels(source) : new DataLevels();
    }
}
```

**Expected result:** the memory appears in the Remember component's dropdown, and an object with it restores its values on load.

### Workflow: Make your own type save itself

**Goal:** a component or asset is saved without a Remember component.

**Steps:**
1. Implement `ISaveLoad` as in the Quick start. Use explicit interface members so they do not clutter the type's public API.
2. Serialize a `SaveOptions` field. It gives the Inspector the same id, save toggle and location controls as Remember, and supplies `Id`, `CanSave` and `Location`.
3. Return a dedicated, flat data class from `OnSave`, and its type from `Type`. Do not return the component itself.
4. In `OnLoad`, test the type with `is` instead of casting: a save from an older version may hold something else.
5. Set the two scope properties:

| Property | `true` | `false` |
| :--- | :--- | :--- |
| `IsShared` | One copy for every profile (settings, unlocks). | One copy per profile. |
| `IsPersistent` | The object survives scene loads (a manager, an asset). It is restored before scenes load, and reset on a new game. | The object belongs to a scene. It is restored when it subscribes. |

6. Subscribe and unsubscribe:

| Kind | Subscribe in | Unsubscribe in |
| :--- | :--- | :--- |
| `MonoBehaviour` | `Awake` | `OnDestroy` |
| `ScriptableObject` | Its initialization | Never |

7. Implement `OnReset` to restore authored defaults. It runs on persistent participants when the game returns to a new-game state.
8. Override `Priority` only when another participant must be restored first. Higher values load earlier.
9. Know two behaviors of subscribing:
   - `Subscribe` calls `OnLoad` at once when loaded data already exists for the id. This is how scene objects get their state after a scene loads.
   - `Unsubscribe` captures the object's state one last time, so a scene object that is destroyed keeps its data for the next save.

**Expected result:** the type's state is written by every save of its scope and restored on load.

### Workflow: Keep saves compatible

**Goal:** saves from an earlier version still load.

**Steps:**
1. Treat the id as permanent. Stored data is matched by id: changing it makes old data unreachable, with no error.
2. Give every participant its own id. Two objects with the same id are treated as one, and the last to subscribe wins.
3. Put a version number in the data class from the first release.
4. Add fields; never change the meaning of an existing one. A field missing from an old save keeps its initializer.
5. Do not rename the data class, or move it to another namespace or assembly, once saves exist. Each saved entry records the full type name of its data, and an entry whose type no longer exists is skipped on load.

**Expected result:** a save written before a code change still restores correctly afterward.

### Workflow: Save, load and delete from code

**Goal:** menus and game flow drive the save system.

**Steps:**
1. Query before acting:
   - `SaveLoadManager.HasAnyProfileSaved()` and `HasProfileSaved(profile)`.
   - `GetLastSavedProfile()` for a **Continue** button.
   - `GetProfileDate(profile)` for a slot label. It returns text.
2. Save with `SaveLoadManager.Save(profile)`. It is synchronous and writes per-profile participants. `SaveShared()` writes the shared ones.
3. Load with `await SaveLoadManager.Load(profile)`. It does nothing when the profile has no save or a load is already running. Check `IsLoading` before starting another operation.
4. Delete with `await SaveLoadManager.Delete(profile, sceneIndex)`. When the deleted profile is the one in use, the game resets and loads the scene at that build index.
5. Return to a new-game state with `await SaveLoadManager.Unload(sceneIndex)`.
6. Subscribe to the static events for UI and side effects: `EventBeforeSaveProfile` / `EventAfterSaveProfile`, `EventBeforeLoad` / `EventAfterLoad`, `EventBeforeDelete` / `EventAfterDelete`, `EventBeforeReset` / `EventAfterReset`, and the shared pair. Unsubscribe when the listener is disabled.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeSaveMenu : MonoBehaviour
{
    [SerializeField] private int m_Profile;

    private void OnEnable() => SaveLoadManager.EventAfterSaveProfile += this.OnSaved;
    private void OnDisable() => SaveLoadManager.EventAfterSaveProfile -= this.OnSaved;

    public void Save()
    {
        if (SaveLoadManager.IsLoading) return;
        SaveLoadManager.Save(this.m_Profile);
    }

    public async Awaitable Continue()
    {
        if (!SaveLoadManager.HasAnyProfileSaved()) return;

        int profile = SaveLoadManager.GetLastSavedProfile();
        await SaveLoadManager.Load(profile);
    }

    public string GetSlotLabel()
    {
        return SaveLoadManager.HasProfileSaved(this.m_Profile)
            ? SaveLoadManager.GetProfileDate(this.m_Profile)
            : "Empty";
    }

    private void OnSaved(int profile)
    {
        Debug.Log($"Saved profile {profile}", this);
    }
}
```

**Expected result:** the menu saves, continues from the latest profile and labels its slot.

## Verification

- Unity recompiles with no errors.
- A new Memory appears in the dropdown of a Remember component. An `ISaveLoad` component shows its Save Options in the Inspector.
- In Play mode: change the state, save, change it again, load. The state returns to the saved value.
- Stop and start Play mode, then load: the state is still restored, which proves it went through storage.
- After `Unload`, a persistent participant shows its default state.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `Memory` | Abstract class | One saved aspect of a game object, used by Remember. |
| `Memory.OnSave(GameObject)` | Abstract method | Captures state into a `Memory.Data`. |
| `Memory.Data.OnLoad(GameObject)` | Abstract method | Restores the state. Returns `Awaitable`. |
| `Memory.Title` | Protected abstract property | The label in the Remember component. |
| `ISaveLoad` | Interface | A save participant: `Id`, `Type`, `Priority`, `CanSave`, `IsShared`, `IsPersistent`, `OnReset()`, `OnSave()`, `OnLoad(object)`. |
| `SaveOptions` | Class | Serialized id, save toggle and `Location` (`SaveLocation.Profile` or `Shared`). |
| `SaveLoadManager.Subscribe(ISaveLoad)` / `Unsubscribe(ISaveLoad)` | Static methods | Register and remove a participant. |
| `SaveLoadManager.Save(int)` / `SaveShared()` | Static methods | Write a profile or the shared data. |
| `SaveLoadManager.Load(int)` / `LoadShared()` | Static methods | Read them back. Return `Awaitable`. |
| `SaveLoadManager.Delete(int, int)` / `Unload(int)` | Static methods | Delete a profile; return to a new game. Return `Awaitable`. |
| `SaveLoadManager.HasAnyProfileSaved()`, `HasProfileSaved(int)`, `GetLastSavedProfile()`, `GetProfileDate(int)` | Static methods | Queries. |
| `SaveLoadManager.IsLoading` / `IsLoaded` / `CurrentProfile` | Static properties | Current state. |
| `AwaitableUtils.DontAwait` | Static property | The value to return from a synchronous `OnLoad`. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| State is not restored | The id changed, or the object never subscribed. | Keep the id stable; subscribe in `Awake`. |
| A scene object is restored, then loses its state | `IsPersistent` is `true` on an object the scene load destroys. | Return `false` for scene objects. |
| Two objects load the same data | They share an id (a duplicated object or prefab instance). | Give each its own id, or set Save Options to a random id for spawned objects. |
| Old state appears in a new game | `OnReset` is empty on a persistent participant. | Restore defaults in `OnReset`. |
| The load stops halfway | An `OnLoad` threw. | Null-check and never throw from `OnLoad`. |
| `InvalidCastException` after an update | `OnLoad` casts the value. | Use `if (value is Data data)`. |
| A reference is `null` after loading | `Data` stored a live object reference. | Store an id or name and resolve it in `OnLoad`. |
| Nothing is written | `CanSave` is `false`, or the participant's scope does not match the call (`Save` against `SaveShared`). | Check Save Options and call the matching method. |

## Boundaries

- **Storage, format and encryption.** Where and how the data is written is in `visual-script-custom-save-backends`.
- **Variables.** Variable assets save themselves, and Local Variables are saved by a built-in Memory.
- **Save and load from Events.** Visual Script ships Instructions, Conditions and Triggers for saving. Wiring them is done by the user or the Agents module.
- **AES-256 encryption** is a separate module.
- Online pages: `https://docs.visualscript.dev/docs/scripting-api/extending/save/index.md` and `https://docs.visualscript.dev/docs/scripting-api/runtime/save-load.md`.
