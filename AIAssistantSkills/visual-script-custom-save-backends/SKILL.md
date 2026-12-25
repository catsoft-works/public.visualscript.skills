---
name: visual-script-custom-save-backends
description: "Use this skill whenever Visual Script's save system must write its data somewhere else or in another form, by writing a custom Storage, Serializer or Encryption class in C#. Typical requests are 'save to a custom folder', 'store saves in the cloud', 'use another JSON library for saves', 'encrypt the save file', 'add a new option to the save Storage dropdown', 'my save is unreadable after changing the encryption' or 'write saves to Steam Cloud'. Covers StorageBase, SerializerBase, EncryptionBase, the order they run in and what changing one does to existing saves. Do NOT use for deciding what gets saved (see visual-script-save-custom-state) or for calling save and load (see visual-script-save-custom-state)."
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

# Write a Custom Save Backend

Visual Script writes a save in three stages, and each stage is a class chosen in the save settings. The **Serializer** turns each saved object into text. The **Encryption** transforms the whole text. The **Storage** writes the result under a key. Loading runs the same stages backwards. Deriving from one of the three base classes adds an option to its dropdown.

## When to use this skill

- Saves must go to a specific folder, a platform service or a cloud provider.
- Saved objects need another text format or another JSON library.
- The save text must be obscured or encrypted.
- A save became unreadable after one of the three settings changed.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Check the built-in options first. They are in the package folder `Runtime/Save/Settings/`, in `Storage/`, `Serialize/` and `Encryption/`.

## Quick start

1. Pick the stage that owns the behavior:

| Need | Extend |
| :--- | :--- |
| Another place to write | `StorageBase` |
| Another format for saved objects | `SerializerBase` |
| Text that players cannot read or edit | `EncryptionBase` |

2. Create a C# file under `Assets/`. This Storage writes each save as a file in a subfolder.

```cs
using System;
using System.IO;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Acme Folder")]
[Category("Acme Folder")]

[Description("Stores saved data as files in a subfolder of the persistent data path")]
[Image(typeof(IconDiskSolid), ColorTheme.Type.Blue)]
[MadeWithAI]

[Serializable]
public class StorageAcmeFolder : StorageBase
{
    [SerializeField] private string m_Folder = "Saves";

    public override bool Exists(string file) => File.Exists(this.GetPath(file));

    public override string Get(string file)
    {
        string path = this.GetPath(file);

        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error reading {path}: {exception.Message}");
            return string.Empty;
        }
    }

    public override void Set(string file, string value)
    {
        string path = this.GetPath(file);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? string.Empty);
            File.WriteAllText(path, value);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error writing {path}: {exception.Message}");
        }
    }

    public override void Delete(string file)
    {
        string path = this.GetPath(file);

        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Error deleting {path}: {exception.Message}");
        }
    }

    private string GetPath(string file)
    {
        return Path.Combine(Application.persistentDataPath, this.m_Folder, $"{file}.save");
    }
}
```

3. Save and let Unity recompile.
4. Ask the user to open **Window > Visual Script > Settings**, select the section named after the project, and choose **Acme Folder** in the save settings' **Storage** dropdown. Changing project settings is the user's decision: saves written with the previous Storage are not moved.

## Workflows

### Workflow: Write a Storage

**Goal:** saves are read from and written to a place you control.

**Steps:**
1. Derive from `StorageBase` and add `[Serializable]`, `[Title]`, `[Category]`, `[Description]` and `[Image]`. Name the class `Storage<Tag><Where>`.
2. Implement the four methods. `file` is a key, not a path: the save system passes a short name per profile plus names for its own shared files. Map each key to a location yourself and accept any key.

| Method | Contract |
| :--- | :--- |
| `Exists(file)` | Whether data exists for the key. |
| `Get(file)` | The stored text, or an empty string when there is none. |
| `Set(file, value)` | Stores the text, replacing what was there. |
| `Delete(file)` | Removes the data. Deleting a missing key is not an error. |

3. Keep every method synchronous and fast. The save system calls them on the main thread and uses the result at once.
4. For a remote service, keep a local copy that the four methods read and write, and synchronize it with the service in the background. A `Get` that waits on the network freezes the game.
5. Catch I/O exceptions, log them and return an empty string from `Get`. An exception that escapes stops the save or load in progress.
6. Add serialized fields for options (a folder name, a key prefix). They show under the dropdown in the settings.
7. Write so that a crash mid-write cannot destroy the previous save when that matters: write to a temporary file, then replace the real one. The built-in file Storage does this.

**Expected result:** saving creates the data in the new location, and a later session loads it from there.

### Workflow: Write a Serializer

**Goal:** saved objects are converted to text with a format you choose.

**Steps:**
1. Derive from `SerializerBase` with the same attributes. Name the class `Serializer<Tag><Format>`.
2. Implement `Serialize(object value)` and `Deserialize(string value, Type type)`. They are called once per saved object, not once per file: each participant's data is serialized on its own, together with its type name.
3. Make sure the format round-trips every type that is saved, including Visual Script's own data such as variable values, which rely on Unity's `[SerializeField]` and `[SerializeReference]` rules. A general-purpose JSON library ignores those attributes unless it is configured for them.
4. Return text. A binary format must be encoded as text, for example Base64.

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Acme Readable Json")]
[Category("Acme Readable Json")]

[Description("Uses Unity's Json serializer with indentation, for saves that are easy to read while developing")]
[Image(typeof(IconUnity), ColorTheme.Type.Blue)]
[MadeWithAI]

[Serializable]
public class SerializerAcmeReadableJson : SerializerBase
{
    public override string Serialize(object value)
    {
        return JsonUtility.ToJson(value, true);
    }

    public override object Deserialize(string value, Type type)
    {
        return JsonUtility.FromJson(value, type);
    }
}
```

**Expected result:** saved entries use the new format, and loading returns objects equal to the ones saved.

### Workflow: Write an Encryption

**Goal:** the stored text is transformed before it is written.

**Steps:**
1. Derive from `EncryptionBase` with the same attributes. Name the class `Encryption<Tag><Method>`.
2. Implement `Encrypt(string input)` and `Decrypt(string input)`. `Decrypt(Encrypt(x))` must return `x` exactly.
3. Return text from both. Encode binary output as text, for example Base64.
4. Handle empty input: return it unchanged.
5. Decide what `Decrypt` does with text it cannot read (a tampered or foreign file). Returning an empty string makes the profile load as empty. Returning unreadable text makes the load throw. Log either way.
6. Be honest with the user about strength. Simple transforms only stop casual editing. For real protection use an established algorithm through .NET's cryptography classes, and remember that a secret shipped inside the game can be extracted from it.

```cs
using System;
using System.Text;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Acme Base64")]
[Category("Acme Base64")]

[Description("Encodes the save as Base64 text. It hides the content from a casual look and protects nothing")]
[Image(typeof(IconKey), ColorTheme.Type.Blue)]
[MadeWithAI]

[Serializable]
public class EncryptionAcmeBase64 : EncryptionBase
{
    public override string Encrypt(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(input));
    }

    public override string Decrypt(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;

        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(input));
        }
        catch (FormatException)
        {
            Debug.LogError("The save data is not valid Base64 and was ignored");
            return string.Empty;
        }
    }
}
```

**Expected result:** the stored text is no longer plain, and loading still restores the game.

### Workflow: Change a backend without losing saves

**Goal:** existing saves survive a change of Storage, Serializer or Encryption.

**Steps:**
1. Tell the user before changing any of the three settings: saves written with the old choice are not converted. A new Storage does not see them, and a new Serializer or Encryption cannot read them.
2. During development, deleting the old saves is usually acceptable. Ask first.
3. For a released game, write a one-time migration: read with the old class, write with the new one, for every key in use. Or make the new class accept both forms on read (try the new form, fall back to the old).
4. Test by saving with the old setup, switching, and loading.

**Expected result:** a player's existing save loads after the change, or the user has knowingly accepted that it does not.

## Verification

- Unity recompiles with no errors.
- The class appears in its dropdown in the save settings.
- With it selected, in Play mode: save, stop Play mode, start it again, load. The state is restored.
- The data is where the Storage should put it, in the form the Serializer and Encryption should produce.
- For Encryption: corrupt one character of the stored text and load. The game logs the problem and does not hang or crash.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `StorageBase` | Abstract class | Where save text is kept. `Exists`, `Get`, `Set`, `Delete`, all keyed by a `string`. |
| `SerializerBase` | Abstract class | Converts one saved object to text and back. `Serialize(object)`, `Deserialize(string, Type)`. |
| `EncryptionBase` | Abstract class | Transforms the save text. `Encrypt(string)`, `Decrypt(string)`. |
| `IStorage`, `ISerializer`, `IEncryption` | Interfaces | The contracts the base classes implement. |
| Save order | Process | Serializer per object, then Encryption on the whole text, then Storage. Loading reverses it. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The class is not in the dropdown | `[Serializable]` is missing or the class is abstract. | Make it a concrete `[Serializable]` class. |
| Old saves disappeared after switching Storage | The new Storage looks in another place. | Migrate the data, or switch back. |
| The load throws after switching Serializer or Encryption | The stored text is in the old form. | Migrate, or accept both forms on read. |
| Variables load empty with a custom Serializer | The library ignores Unity's serialization attributes. | Configure it for them, or keep Unity's serializer for Visual Script data. |
| The game freezes on save or load | The Storage waits on the network or a slow disk call. | Read and write a local copy; synchronize in the background. |
| A save is lost after a crash | The file was being overwritten in place. | Write to a temporary file and replace. |
| Saves work in the Editor and fail in a build | A reflection-based library or cryptography class was stripped from the build. | Reference concrete types directly and test in a build. |

## Boundaries

- **What is saved and when.** Memories, `ISaveLoad` and `SaveLoadManager` are in `visual-script-save-custom-state`.
- **AES-256 encryption** is available as a separate Visual Script module; prefer it to writing your own.
- **Choosing the backend** in the settings window is a project decision for the user.
- **Platform SDK setup** (Steam, consoles, cloud providers) is outside this skill.
- Online pages: `https://docs.visualscript.dev/docs/scripting-api/extending/save/storage.md`, `.../save/serializers.md` and `.../save/encryption.md`.
