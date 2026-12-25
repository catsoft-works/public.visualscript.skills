---
name: visual-script-run-logic-from-code
description: "Use this skill whenever your own C# component or asset needs to run Visual Script logic: host a list of Instructions or Conditions that designers fill in the Inspector, start or stop an Event component from code, send an Event a command, or cancel a run. Typical requests are 'add an On Hit instruction list to my component', 'let designers add conditions to my script', 'run a Visual Script Event from C#', 'wait for the Event to finish', 'stop the instructions when my object dies', 'trigger Events by a command name' or 'my runner instructions share state between objects'. Covers RunnerInstructions, RunnerConditions, pooled runners, Fire, Event.Run and Schedule, IEventCommand and ICancelToken. Do NOT use for writing the nodes themselves (see visual-script-custom-instructions, visual-script-custom-conditions, visual-script-custom-triggers) or for the context object (see visual-script-args-and-parameters)."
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

# Run Visual Script Logic from Code

Your own components and assets can hold Visual Script logic and run it when they decide. A `RunnerInstructions` field shows an Instructions list in the Inspector, and a `RunnerConditions` field shows a Conditions list. Code can also drive the `Event` component directly: run it, wait for it, stop it or send it a command.

## When to use this skill

- A component should expose hooks such as **On Hit**, **On Open** or **Can Use** that designers fill with Instructions or Conditions.
- Code must start, await or stop an Event that exists in the scene.
- Code should start every Event that listens for a named command.
- Running logic must stop when its owner is disabled or destroyed.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- You know how to get and dispose an `Args`. See `visual-script-args-and-parameters`.

## Quick start

1. Add a `RunnerInstructions` field to a component and run it from a method.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeDoor : MonoBehaviour
{
    [SerializeField] private RunnerInstructions m_OnOpen = new RunnerInstructions();

    public void Open(GameObject opener)
    {
        using Args args = Args.Get(this.gameObject, opener);
        this.m_OnOpen.Run(args).Fire(null, this);
    }
}
```

2. Save and let Unity recompile.
3. Select a game object with the component: the Inspector shows an **On Open** list where Instructions can be added.
4. Call `Open` from code. The list runs with the door as Source and the opener as Target.

`Fire` starts an `Awaitable` without awaiting it and logs any exception against the object passed as context. Without it, an exception in a list that nobody awaits is lost.

## Workflows

### Workflow: Host Instructions on a component or asset

**Goal:** designers attach actions to a moment your code defines.

**Steps:**
1. Declare `[SerializeField] private RunnerInstructions m_OnSomething = new RunnerInstructions();`. It works on a `MonoBehaviour`, a `ScriptableObject` and any `[Serializable]` class inside them.
2. In the method that marks the moment, get an `Args` with the objects involved.
3. Choose how to run:
   - **Start and move on:** `this.m_OnSomething.Run(args).Fire(null, this);`
   - **Wait for it:** make the method `async Awaitable` and `await this.m_OnSomething.Run(args);`
4. Dispose the `Args` as usual. The runner copies it before its first wait.
5. Know what a runner does on each call: it runs a fresh copy of the list, so two calls that overlap never share state. An empty list returns at once and costs nothing.

**Expected result:** the Instructions run each time the method is called, including while an earlier call is still waiting.

### Workflow: Reuse runner copies with a pool id

**Goal:** a list that runs often stops creating a copy per run.

**Steps:**
1. Keep an `IdString` that is stable for the owner. An asset usually serializes one: `[SerializeField] private IdString m_Id = IdString.Unique;`.
2. Pass it as the second argument: `this.m_OnSomething.Run(args, this.m_Id)`.
3. Give every runner field its own id. Two lists that share an id would be handed each other's copies.
4. Never create the id per run (`IdString.Unique` inside the method, a counter, a timestamp). The pool keeps one entry per id for the whole session and never removes it.

```cs
using UnityEngine;
using VisualScript.Runtime;

[CreateAssetMenu(menuName = "Acme/Ability")]
public class AcmeAbility : ScriptableObject
{
    [SerializeField] private IdString m_Id = IdString.Unique;

    [SerializeField] private RunnerConditions m_CanUse = new RunnerConditions();
    [SerializeField] private RunnerInstructions m_OnUse = new RunnerInstructions();

    public async Awaitable<bool> Use(GameObject user, GameObject target)
    {
        using Args args = Args.Get(user, target);
        if (!this.m_CanUse.Run(args)) return false;

        await this.m_OnUse.Run(args, this.m_Id);
        return true;
    }
}
```

**Expected result:** after the first runs, repeated calls reuse copies instead of creating and destroying one each time.

### Workflow: Host Conditions

**Goal:** designers decide whether your code may proceed.

**Steps:**
1. Declare `[SerializeField] private RunnerConditions m_CanSomething = new RunnerConditions();`.
2. Call `bool pass = this.m_CanSomething.Run(args);`. It is synchronous.
3. An empty list passes. Check `IsEmpty` first when "no conditions" must mean something else.
4. Use the overload with a pool id under the same rules as Instructions.

**Expected result:** the method continues only when every Condition in the list passes.

### Workflow: Run, await and stop an Event component

**Goal:** code controls an Event that a designer built in the scene.

**Steps:**
1. Get the component: a serialized `Event` field, or `gameObject.Get<VisualScript.Runtime.Event>()`. When the file also imports `UnityEngine`, write the full name or add `using Event = VisualScript.Runtime.Event;`, because Unity has an `Event` class too.
2. Choose the call:

| Call | Does |
| :--- | :--- |
| `Run()` | Starts the Instructions with the Event's own object as Source and Target. Returns at once. |
| `Run(args)` | Starts them with your context. Returns at once. |
| `Schedule()` / `Schedule(args)` | Starts them and returns an `Awaitable` that completes when they finish. |
| `Stop()` | Cancels the run. The Instruction that was executing gets `OnCancel`. |

3. Calling these skips the Event's Triggers and runs its Instructions directly.
4. An Event runs one pass at a time. A `Run` while it is already running is ignored, so check `IsRunning` when that matters.
5. Read `IsRunning` and `RunningIndex`, or subscribe to `EventInstructionStartRunning`, `EventInstructionEndRunning` and `EventInstructionRun`, to follow its progress.

```cs
using UnityEngine;
using VisualScript.Runtime;
using Event = VisualScript.Runtime.Event;

public class AcmeCutscene : MonoBehaviour
{
    [SerializeField] private Event m_Intro;
    [SerializeField] private Event m_Outro;

    public async Awaitable Play(GameObject viewer)
    {
        if (this.m_Intro == null || this.m_Outro == null) return;

        using Args args = Args.Get(this.gameObject, viewer);

        await this.m_Intro.Schedule(args);
        await this.m_Outro.Schedule(args);
    }

    public void Skip()
    {
        if (this.m_Intro != null) this.m_Intro.Stop();
        if (this.m_Outro != null) this.m_Outro.Stop();
    }
}
```

**Expected result:** the second Event starts only after the first one finishes, and `Skip` ends whichever is running.

### Workflow: Start Events by a command

**Goal:** code starts only the Events whose Trigger listens for a name.

**Steps:**
1. Make sure a command Trigger exists for the name. Writing one is in `visual-script-custom-triggers`.
2. Keep the name in a `static readonly PropertyName`.
3. Get the Event as `IEventCommand` and call `OnReceiveCommand(name)` or `OnReceiveCommand(name, args)`. The methods are explicit interface members, so the cast is required.
4. An Event with no Trigger for that command does nothing.

```cs
using UnityEngine;
using VisualScript.Runtime;
using Event = VisualScript.Runtime.Event;

public class AcmeCommandSender : MonoBehaviour
{
    private static readonly PropertyName COMMAND_OPEN = new PropertyName("acme-open");

    [SerializeField] private Event[] m_Events = System.Array.Empty<Event>();

    public void SendOpen(GameObject sender)
    {
        using Args args = Args.Get(this.gameObject, sender);

        foreach (Event target in this.m_Events)
        {
            if (target == null) continue;
            ((IEventCommand) target).OnReceiveCommand(COMMAND_OPEN, args);
        }
    }
}
```

**Expected result:** only Events with a matching command Trigger run.

### Workflow: Cancel a run with your own token

**Goal:** hosted Instructions stop when their owner says so.

**Steps:**
1. Implement `ICancelToken` on the owner. It has one member, `bool Get`, which is true once the run must stop.
2. Pass the owner as the last argument: `this.m_OnSomething.Run(args, this)`.
3. Instructions check the token between steps and inside their waits, so the list ends shortly after `Get` turns true.
4. Without a token, a runner only stops when the application exits.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeTurret : MonoBehaviour, ICancelToken
{
    [SerializeField] private RunnerInstructions m_OnFire = new RunnerInstructions();

    private bool m_IsCancelled;

    bool ICancelToken.Get => this.m_IsCancelled || this == null;

    private void OnEnable() => this.m_IsCancelled = false;
    private void OnDisable() => this.m_IsCancelled = true;

    public void Fire(GameObject target)
    {
        using Args args = Args.Get(this.gameObject, target);
        this.m_OnFire.Run(args, this).Fire(null, this);
    }
}
```

**Expected result:** disabling or destroying the turret ends any Instructions it started.

## Verification

- Unity recompiles with no errors.
- The Inspector of the component shows the runner fields as Instructions and Conditions lists.
- In Play mode, calling the method runs the list: put a log Instruction in it and check the Console.
- For an awaited call, code after the `await` runs only once the list has finished, including its waits.
- With a cancel token, disabling the owner during a wait prevents the Instructions after the wait from running.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `RunnerInstructions` | Class | A serializable Instructions list for your own types. |
| `RunnerInstructions.Run(Args, ICancelToken = null)` | Method | Runs a fresh copy. Returns `Awaitable`. |
| `RunnerInstructions.Run(Args, IdString, ICancelToken = null)` | Method | Runs a pooled copy kept under that id. |
| `RunnerConditions` | Class | A serializable Conditions list for your own types. |
| `RunnerConditions.Run(Args)` / `Run(Args, IdString)` | Methods | Returns whether the Conditions pass. |
| `RunnerConditions.IsEmpty` | Property | True when the list has no Conditions. |
| `Fire(onFinish = null, context = null)` | Extension method on `Awaitable` | Starts it without awaiting and logs exceptions. |
| `Event.Run()` / `Run(Args)` | Methods | Start an Event's Instructions. |
| `Event.Schedule()` / `Schedule(Args)` | Methods | Start them and return an `Awaitable`. |
| `Event.Stop()` | Method | Cancels the run. |
| `Event.IsRunning` / `RunningIndex` | Properties | Whether it runs, and which Instruction. |
| `IEventCommand.OnReceiveCommand(PropertyName[, Args])` | Interface methods | Deliver a command to an Event's Triggers. |
| `ICancelToken` | Interface | `Get` is true once a run must stop. |
| `IdString` | Struct | A serializable id. `IdString.Unique` creates one. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| `CS0104: 'Event' is an ambiguous reference` | `UnityEngine.Event` and `VisualScript.Runtime.Event` are both imported. | Add `using Event = VisualScript.Runtime.Event;`. |
| An exception in the list never shows up | The `Awaitable` was dropped. | Call `.Fire(null, this)` or `await` it. |
| `OnReceiveCommand` is not found on `Event` | It is an explicit interface member. | Cast to `IEventCommand`. |
| The second `Run` on an Event does nothing | The Event is still running. | Wait for it, `Stop()` it first, or use a runner, which allows overlapping runs. |
| Instructions keep running after the owner was destroyed | No cancel token was passed. | Implement `ICancelToken` on the owner and pass it. |
| Memory grows while the game runs | A pool id is created per run. | Use one stable id per runner field. |
| Two lists run each other's Instructions | They share a pool id. | Give each runner field its own id. |

## Boundaries

- **Writing Instructions, Conditions and Triggers.** See `visual-script-custom-instructions`, `visual-script-custom-conditions`, `visual-script-custom-triggers`.
- **Passing data into the list** and scoping the signals that read it: see `visual-script-args-and-parameters`.
- **Filling the lists** in a scene or asset is done by the user in the Inspector or by the Agents module, not from this skill.
- **Reusable lists shared by many Events** are the Functions module, a separate package.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/runtime/events-and-runners.md`.
