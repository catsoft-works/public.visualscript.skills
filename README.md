# Visual Script - Skills

AI Skills for [Visual Script](https://assetstore.unity.com/packages/tools/visual-scripting/visual-script-426026). They teach an AI agent how to extend Visual Script with C#: write custom nodes, and use its runtime APIs from your own scripts.

A skill is a folder with a `SKILL.md` file. An agent reads the skill's description, decides whether it fits the request, and loads the rest only when it does. The skills are text: they run nothing in your project.

These skills cover scripting. To let an agent build Events, variables and other Visual Script logic in your scenes, use the [Agents module](https://docs.visualscript.dev/agents).

## Requirements

- Unity 6000.7 or newer.
- Visual Script 1.0.8 or newer.

## Skills

| Skill | Use it to |
| :--- | :--- |
| `visual-script-setup-and-overview` | Check the install, place scripts so they compile, and choose an extension point. |
| `visual-script-node-conventions` | Apply the attributes, fields, names and titles every node shares. |
| `visual-script-custom-instructions` | Write an Instruction: an action in an Event. |
| `visual-script-custom-conditions` | Write a Condition: a yes or no check. |
| `visual-script-custom-triggers` | Write a Trigger: what starts an Event. |
| `visual-script-custom-signals` | Write a signal source: a new option in a value dropdown. |
| `visual-script-args-and-parameters` | Use the execution context and pass values into a chain. |
| `visual-script-run-logic-from-code` | Host Instructions and Conditions on your own components, and run Events. |
| `visual-script-variables-from-code` | Read, write, list and watch variables. |
| `visual-script-custom-variable-types` | Let variables store your own type. |
| `visual-script-save-custom-state` | Save your own state, and save and load from code. |
| `visual-script-custom-save-backends` | Write a custom Storage, Serializer or Encryption. |
| `visual-script-custom-settings` | Add a section to the Settings window. |
| `visual-script-pooling-from-code` | Spawn game objects through the pool. |
| `visual-script-audio-from-code` | Play sounds and control volumes. |
| `visual-script-publish-to-registry` | Prepare a node for the Registry. |

Every skill name starts with the product it belongs to. Skills for other Catsoft Works packages will be added to this package with their own prefix, and each skill checks that its product is installed before doing anything.

## Use the skills with Unity AI

Unity AI finds the skills by itself once this package is installed. That is why the **Unity Assistant** row of the Skills section reads "auto-detected" and is always installed.

1. Open **Preferences > AI > Skills** (the Preferences window is in the **Edit** menu on Windows and in the **Unity** menu on macOS).
2. Find the skills whose name starts with `visual-script-`.
3. Set each one you want to **Allow**. A skill that was just discovered is off until you allow it.

Each skill declares that it requires `works.catsoft.visualscript`.

## Use the skills with a coding agent

Coding agents such as Claude Code, Codex, Cursor and GitHub Copilot do not look inside `Packages/`. They read their own folder at the root of the project, so the skills are copied there:

1. Open **Window > Visual Script > Settings** and select **Skills**.
2. Click **Install** next to the agent you use.

| Row | Folder | Read by |
| :--- | :--- | :--- |
| Claude Code | `.claude/skills/` | Claude Code |
| Agents | `.agents/skills/` | Codex and other agents that follow the Agent Skills standard |
| Cursor | `.cursor/skills/` | Cursor |
| GitHub Copilot | `.github/skills/` | GitHub Copilot |

Install only the folders you need. Cursor and GitHub Copilot also read `.agents/skills/` and `.claude/skills/`, so an agent that finds the skills in two folders may list each one twice.

The light next to each row shows its state:

- **Off:** the skills are not installed there.
- **Green:** the skills are installed and match this package.
- **Blue:** the copies differ from this package. Either the package or the packages installed in the project changed (click **Update**), or a copied file was edited or deleted (click **Reinstall**).

A dot on the **Skills** entry of the Settings window means an installed folder has an update.

Only the skills whose product is installed in the project are copied. Installing a product later turns the light blue, and **Update** adds its skills.

**Remove** deletes the skills that were copied, and nothing else in that folder. Each folder keeps a `.visualscript-skills.json` file that lists the copied files, which is how updates and removals leave your other skills alone. You are asked before a file you edited is replaced or deleted.

These folders are outside `Assets`. Commit them to share the skills with your team, or ignore them in version control to keep them on your machine.

### Other agents

For an agent that reads another folder, copy every folder inside `AIAssistantSkills/` by hand, with its `SKILL.md` and its `references/` folder when it has one. The `.meta` files are Unity's and are not needed. When the package was installed from a registry or a tarball, its files are under `Library/PackageCache/works.catsoft.visualscript-skills@<hash>/` and not under `Packages/`. Copy them again after updating this package.

`unity skill install` does not install these skills: the Unity CLI only installs its own.

## Support

- Documentation: [docs.visualscript.dev/skills](https://docs.visualscript.dev/skills)
- Contact: [visualscript.dev/contact](https://visualscript.dev/contact)
