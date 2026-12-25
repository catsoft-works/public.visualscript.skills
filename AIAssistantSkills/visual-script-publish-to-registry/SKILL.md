---
name: visual-script-publish-to-registry
description: "Use this skill whenever a custom Visual Script Instruction, Condition, Trigger or signal source must be prepared for the Visual Script Registry, the public catalog that other developers install nodes from, or an already published node needs an update. Typical requests are 'publish my instruction to the Registry', 'get this node ready to share', 'why is Upload to Registry grayed out', 'my upload was rejected', 'release a new version of my node' or 'check my script before I publish it'. Covers the one-class-per-file rule, required attributes and their limits, vendor prefixes, dependencies, versions, the privacy check and what the user must do themselves. Do NOT use for writing the node (see visual-script-custom-instructions, visual-script-custom-conditions, visual-script-custom-triggers, visual-script-custom-signals) or for installing packages from the Registry."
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

# Prepare a Node for the Registry

The Registry is Visual Script's public catalog of community nodes. A package is one class in one C# file, and its listing is built from the attributes on that class. This skill gets a script ready and checks it. **The upload itself is always done by the user**: it publishes code publicly under their account, and it needs their personal access token.

## When to use this skill

- The user wants to share a node they wrote, or that you wrote for them.
- The **Upload to Registry** menu item is disabled, or an upload was rejected.
- A published node needs a new version.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The node already works. Writing it is covered by the node skills listed under Boundaries.
- The user has, or will create, a free account at `https://visualscript.dev` and has signed in from the **Account** section of **Window > Visual Script > Settings**.

## Rules for the agent

1. **Never upload.** Do not trigger the upload menu item, call the upload code, or automate the dialog. Prepare the file, report the checklist, and tell the user how to upload.
2. **Never handle the Unity Access Token.** Do not ask for it, read it, print it, store it in a file or pass it to a command. The user pastes it into the Settings window themselves.
3. **Nothing private leaves the project by your hand.** Everything published is public. Run the privacy check below and show the user what you found before they upload.
4. **Declare AI authorship.** If you wrote or substantially rewrote the node, it carries `[MadeWithAI]`.

## Quick start

1. Make sure the node is one class in one file under `Assets/`, and that Unity compiles with no errors.
2. Bring its attribute block to this shape:

```cs
using System;
using UnityEngine;
using VisualScript.Icons;
using VisualScript.Runtime;

[Title("Shake Transform")]
[Category("Acme/Transforms/Shake Transform")]

[Description("Moves a game object randomly around its position for a moment, then puts it back")]
[Image(typeof(IconBolt), ColorTheme.Type.Yellow)]

[Parameter("Target", "The game object to shake")]
[Parameter("Strength", "The largest distance from the starting position, in units")]
[Parameter("Duration", "How long the shake lasts, in seconds")]

[Keywords("Wobble", "Rumble", "Impact", "Screen Shake", "Juice")]
[Note("Moves the Transform directly. Do not use it on an object driven by physics")]

[Version(1, 0, 0)]
[MadeWithAI]

[Serializable]
public class InstructionAcmeShakeTransform : Instruction
{
    [SerializeField] private GetGameObject m_Target = new GetGameObject();
    [SerializeField] private GetNumber m_Strength = new GetNumber(0.25f);
    [SerializeField] private GetNumber m_Duration = new GetNumber(0.3f);

    protected override string GetTitle(GameObject source) => $"Shake {this.m_Target} for {this.m_Duration}";

    protected override async Awaitable Run(Args args)
    {
        GameObject target = this.m_Target.Get(args);
        if (target == null) return;

        float strength = this.m_Strength.GetFloat(args);
        float duration = this.m_Duration.GetFloat(args);

        Transform transform = target.transform;
        Vector3 origin = transform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration && !this.ParentCancelToken.Get)
        {
            if (transform == null) return;
            transform.localPosition = origin + UnityEngine.Random.insideUnitSphere * strength;

            await this.NextFrame();
            elapsed += Time.deltaTime;
        }

        if (transform != null) transform.localPosition = origin;
    }
}
```

3. Run the checklist in "Workflow: Run the pre-publish checklist" and report the result.
4. Tell the user to upload: in the Project window, right-click the `.cs` file and choose **Visual Script > Upload to Registry**.

## Workflows

### Workflow: Make the file publishable

**Goal:** the script satisfies the Registry's structural rules.

**Steps:**
1. Confirm what it is. The class's base decides the kind of package:

| The class | Publishes as |
| :--- | :--- |
| Derives from `Instruction` | An Instruction |
| Derives from `Condition` | A Condition |
| Derives from `Trigger` | A Trigger |
| Is a signal source (derives from a `Type…` base) | A Signal |

2. Put everything the node needs in one class in one file. Helper types must be nested in the class or removed. A node that needs a separate component or asset type cannot be a Registry package by itself.
3. Keep the file under `Assets/`. A file inside `Packages/` cannot be uploaded: copy it to `Assets/` first.
4. Name the file with letters, numbers, dots, hyphens and underscores only. No spaces.
5. Prefix the class name with a short vendor tag (`InstructionAcmeShakeTransform`). Class names are unique per project, and a generic name can collide with someone else's package.
6. Fix every compile error in the project. With errors, Unity cannot find the class and the menu item stays disabled.

**Expected result:** a single self-contained `.cs` file under `Assets/` that compiles.

### Workflow: Fill in the listing

**Goal:** the attributes produce a complete, searchable listing.

**Steps:**
1. Check each attribute against its rule:

| Attribute | Becomes | Rule |
| :--- | :--- | :--- |
| `[Title]` | The package name. | Required. Up to 500 characters. |
| `[Category]` | Where the node sits once installed. | Required. |
| `[Description]` | The summary in search results. | Required. Up to 1,000 characters. |
| `[Version]` | The published version. | `0.0.0` when omitted. |
| `[Parameter]` | The documented fields. | Up to 50. |
| `[Keywords]` | Extra search terms. | Up to 50. |
| `[Note]` | Caveats on the listing. | Up to 10. |
| `[Dependency]` | What the node needs, each with a link. | Up to 10. Links are `http(s)` URLs or `git@` remotes. |
| `[Documentation]` | The listing's Docs button. | An `http(s)` URL. |
| `[MadeWithAI]` | A badge for AI-written packages. | Set it when it applies. |
| `[Get]` / `[Set]` | Whether a Signal reads, writes or both. | Signals only. |

2. Each parameter, keyword, note and dependency entry can be up to 1,000 characters. The script can be up to 5 MB.
3. Write the description for someone searching: say what the node does, in the words they would type. *Rotates an object toward another over time* is found; *Custom rotation helper* is not.
4. Add one `[Parameter]` per serialized field, with the same name the Inspector shows.
5. Add a `[Dependency("Name", "https://…")]` for every asset or package the code references beyond Visual Script and Unity's built-in modules. A project without it cannot compile the node.
6. `[Title]` and `[Category]` are fixed by the first upload. Choose them carefully: later uploads do not change them on the listing.

**Expected result:** every required attribute is present and within its limit.

### Workflow: Run the pre-publish checklist

**Goal:** a report the user can read before they upload.

**Steps:**
1. Check each item and record pass or fail with the evidence:
   - The node compiles and works in the project.
   - It depends only on Visual Script, Unity and its declared `[Dependency]` entries. Search the file's `using` lines and type names for anything else.
   - `[Title]`, `[Category]` and `[Description]` are filled in, and `[Parameter]` covers every field.
   - The class name has a vendor prefix.
   - `[Version]` is set.
   - `[MadeWithAI]` is present if generative AI wrote the code.
2. Run the privacy check on the file. Search it for, and report every hit of:
   - API keys, tokens, passwords and other credentials;
   - URLs of private servers and internal endpoints;
   - absolute paths and machine or user names;
   - types that only exist in this project;
   - leftover `Debug.Log` calls and commented-out code;
   - names of people, clients or unreleased projects.
3. Fix what is clearly wrong (a missing attribute, a debug log). Ask the user about anything that needs a decision (a dependency to declare, a name to remove).
4. Give the user the report. Do not proceed past this point yourself.

**Expected result:** the user knows exactly what will become public and whether the upload should pass.

### Workflow: Hand the upload to the user

**Goal:** the user publishes, and knows what happens next.

**Steps:**
1. Tell the user the steps:
   - In the Project window, right-click the script's `.cs` file.
   - Choose **Visual Script > Upload to Registry**.
   - If a *You are not authenticated* dialog appears, sign in from the **Account** section of **Window > Visual Script > Settings** with their Unity Access Token from the website's API settings.
2. Tell them what a success does: Unity moves the script to `Assets/Visual Script/<Kind>/` and renames the file after the new package id. The class name does not change, so scenes keep working.
3. Tell them to leave the file there. That name is how the Registry recognizes later uploads as updates.
4. If you work in the project again later, find the file at its new path before editing it.

**Expected result:** the package is live, and the file sits in `Assets/Visual Script/`.

### Workflow: Diagnose a disabled menu item or a rejected upload

**Goal:** the user can upload.

**Steps:**
1. When **Upload to Registry** is grayed out, check in order:
   - The file is inside `Packages/`.
   - The project has compile errors.
   - The class is not an Instruction, Condition, Trigger or signal source.
   - Another Registry operation is still running.
2. When the upload is rejected, match the message:

| Message | Fix |
| :--- | :--- |
| *Missing package title*, *category* or *description* | Add the missing attribute. |
| *Version must be newer than version: …* | Raise `[Version]` above the published one. |
| *Invalid package filename* | Rename the file without spaces or special characters. |
| *Unauthorized credentials* | The token was regenerated. The user copies the current one and signs in again. |

**Expected result:** the cause is identified, and fixed when it is in the script.

### Workflow: Prepare an update

**Goal:** a new version of a published node that does not break its users.

**Steps:**
1. Edit the file in place, at `Assets/Visual Script/<Kind>/<package-id>.cs`. Do not rename or copy it: a copy under another name publishes as a separate package.
2. Raise `[Version]`. It must be higher than the published one:
   - patch (`1.0.0` to `1.0.1`) for a fix;
   - minor (`1.1.0`) for new behavior that keeps existing setups working;
   - major (`2.0.0`) for a change that breaks them, with a `[Note]` that explains the migration.
3. Do not rename the class, change its namespace or move it to another assembly. Nodes are stored by full type name, so every use in every user's scenes would be emptied. If a rename is unavoidable, add Unity's `[MovedFrom]` attribute. For a renamed field, use `[FormerlySerializedAs]`.
4. Do not remove or retype serialized fields that users have already configured, unless the major version changes.
5. Run the checklist again, then hand the upload to the user.

**Expected result:** users see an Update button, and their existing uses of the node keep their values.

## Verification

- Unity compiles with no errors.
- The file is under `Assets/`, holds one class, and its name has no spaces.
- Every row of the checklist is reported as pass, or the user has decided on each fail.
- The privacy check found nothing, or the user has seen and resolved each hit.
- You did not upload, and you did not see the token.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `[Title]`, `[Category]`, `[Description]` | Attributes | Required listing fields. |
| `[Version(major, minor, patch)]` | Attribute | The published version. |
| `[Parameter]`, `[Keywords]`, `[Note]` | Attributes | Documentation, search and caveats. |
| `[Dependency(name, url)]` | Attribute | A required asset or package. |
| `[Documentation(url)]` | Attribute | A link to external docs. |
| `[MadeWithAI]` | Attribute | Declares AI authorship. |
| **Visual Script > Upload to Registry** | Project window menu item | The upload, run by the user. |
| `Assets/Visual Script/<Kind>/<package-id>.cs` | Path | Where a published script lives afterward. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The menu item is grayed out | See the diagnose workflow. | Fix the first cause that applies. |
| The node needs a helper component | A package is one class in one file. | Nest the helper or redesign the node to work alone. |
| Installing the node breaks compilation for others | An undeclared dependency. | Add `[Dependency]`, or remove the reference. |
| An update published as a new package | The file was renamed or copied. | Update the file the first upload moved and renamed. |
| Users lost their settings after an update | The class or a field was renamed. | Add `[MovedFrom]` or `[FormerlySerializedAs]` and publish a fix. |
| The listing name did not change | Title and category are fixed by the first upload. | Accept it, or publish a new package. |

## Boundaries

- **Writing the node.** See `visual-script-custom-instructions`, `visual-script-custom-conditions`, `visual-script-custom-triggers`, `visual-script-custom-signals` and `visual-script-node-conventions`.
- **The upload, the account and the token** belong to the user.
- **Installing, updating and removing Registry packages**, and building lists, are done in the editor and on the website by the user.
- **Modules** (multi-file packages) are published by the Visual Script team and cannot be uploaded.
- **Deleting a published package** is done by the user on its page at `https://visualscript.dev`.
- Online page: `https://docs.visualscript.dev/docs/registry/contributing.md`.
