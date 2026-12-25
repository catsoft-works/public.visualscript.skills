---
name: visual-script-pooling-from-code
description: "Use this skill whenever C# code should spawn game objects through Visual Script's object pool instead of Instantiate and Destroy, using PoolManager. Typical requests are 'spawn bullets from a pool', 'use the Visual Script pool from code', 'return an object to the pool', 'prewarm the pool at level start', 'my pooled object keeps its old state', 'my pooled object disappears by itself' or 'stop the stutter when many effects spawn'. Covers Pick and its overloads, automatic and manual return, prewarming, resetting reused state, sizing and clearing a pool. Do NOT use for pooling Instruction runners (see visual-script-run-logic-from-code) or for objects created once, which should use Instantiate."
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

# Pool Game Objects from Code

`PoolManager` keeps inactive copies of a prefab ready and hands one out on request, so spawning does not create a new object each time. It is the same pool the **Instantiate from Pool** Instruction uses, so code and Events share instances. A pool is keyed by its prefab and created the first time that prefab is picked. An instance goes back to its pool when it is disabled.

## When to use this skill

- Code spawns the same prefab many times: projectiles, hit effects, damage numbers, decals, enemies in waves.
- Spawning causes frame spikes.
- A pooled object shows state from its previous use, or returns to the pool unexpectedly.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Pooling runs in Play mode only.

## Quick start

1. Replace `Instantiate` with `PoolManager.Pick`.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeImpactSpawner : MonoBehaviour
{
    [SerializeField] private GameObject m_ImpactPrefab;

    public void SpawnImpact(Vector3 position, Vector3 normal)
    {
        if (this.m_ImpactPrefab == null) return;

        PoolManager.Pick(
            this.m_ImpactPrefab,
            position,
            Quaternion.LookRotation(normal),
            8,
            0.5f,
            TimeMode.GameTime
        );
    }
}
```

2. Assign a prefab and call `SpawnImpact` in Play mode. The first call creates a pool of 8 instances; each instance is active for half a second and then returns to the pool.

## Workflows

### Workflow: Pick an instance

**Goal:** get an active instance of a prefab.

**Steps:**
1. Choose the overload:

| Call | Use when |
| :--- | :--- |
| `Pick(prefab, count)` | The caller places the instance and returns it manually. |
| `Pick(prefab, count, duration, timeMode)` | The instance returns by itself after `duration` seconds. |
| `Pick(prefab, position, rotation, count, duration, timeMode)` | The instance is placed, and returns by itself when `duration` is positive. |

2. Understand the arguments:
   - `prefab` identifies the pool. Always pass the same prefab asset, not an instance.
   - `count` is how many instances are prepared when the pool is first created. It is ignored on later calls.
   - `duration` in seconds. Zero or negative means the instance stays until it is disabled.
   - `timeMode` chooses game time or real time for the duration.
3. Use the returned `GameObject`. It is already active, so its components' `OnEnable` has run.
4. `PoolManager.GetLastPicked(prefab)` returns the most recent instance handed out for that prefab.
5. When the pool has no instance ready, it creates one more. The call never returns `null` for a valid prefab.

**Expected result:** an active instance at the requested place, with no new object created once the pool is warm.

### Workflow: Return an instance

**Goal:** the instance goes back to its pool.

**Steps:**
1. Disable it: `instance.SetActive(false)`. That is the whole return. There is no release method.
2. Or pass a positive `duration` to `Pick` and let it return by itself.
3. Do not call `Destroy` on a pooled instance. It works, but the instance leaves the pool for good and the pool has to create another.
4. Do not keep using an instance after disabling it: the next `Pick` may hand it to someone else.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeProjectile : MonoBehaviour
{
    [SerializeField] private float m_Speed = 20f;
    [SerializeField] private float m_MaxDistance = 50f;

    private float m_Travelled;

    public static AcmeProjectile Launch(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        GameObject instance = PoolManager.Pick(prefab, position, rotation, 16, -1f, TimeMode.GameTime);
        return instance != null ? instance.Get<AcmeProjectile>() : null;
    }

    private void OnEnable()
    {
        this.m_Travelled = 0f;
    }

    private void Update()
    {
        float step = this.m_Speed * Time.deltaTime;

        this.transform.position += this.transform.forward * step;
        this.m_Travelled += step;

        if (this.m_Travelled >= this.m_MaxDistance) this.gameObject.SetActive(false);
    }

    private void OnCollisionEnter(Collision collision)
    {
        this.gameObject.SetActive(false);
    }
}
```

**Expected result:** the instance disappears and is reused by a later `Pick`.

### Workflow: Reset state on reuse

**Goal:** a reused instance starts clean.

**Steps:**
1. Assume everything carries over between uses: field values, Rigidbody velocity, animator state, particle systems, material changes, trail renderers, child objects that were toggled.
2. Reset that state in `OnEnable`, which runs every time the instance leaves the pool. `Awake` and `Start` run only once, the first time the instance is used.
3. Stop what the instance started in `OnDisable`: coroutines, sounds, tweens.
4. For objects built by designers, an **On Enable** Trigger on an Event can do the same reset.

**Expected result:** the tenth use of an instance behaves like the first.

### Workflow: Size and prewarm a pool

**Goal:** no instance is created during a busy moment.

**Steps:**
1. Estimate the peak number of instances alive at once: spawn rate multiplied by lifetime, plus some headroom. Ten spawns a second that live half a second peak at five; eight is a safe count.
2. Pass that number as `count` in every `Pick` call for the prefab, so whichever call runs first creates the right size.
3. To pay the creation cost at a chosen time (a loading screen), call `PoolManager.Prewarm(prefab, count)`. It creates the pool, or tops up the ready instances of an existing one to `count`.
4. A pool that is too small still works: it grows by one instance each time it runs dry.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmePoolWarmup : MonoBehaviour
{
    [SerializeField] private GameObject[] m_Prefabs = System.Array.Empty<GameObject>();
    [SerializeField] private int m_Count = 16;

    private void Start()
    {
        foreach (GameObject prefab in this.m_Prefabs)
        {
            PoolManager.Prewarm(prefab, this.m_Count);
        }
    }
}
```

**Expected result:** the Hierarchy shows one container per prefab under the `PoolManager (Singleton)` object in Play mode, holding the prepared instances.

### Workflow: Keep the hierarchy safe

**Goal:** instances are not lost through parenting.

**Steps:**
1. Know where instances live: each pool has a container object under the `PoolManager (Singleton)` object, and its instances are children of that container, both while ready and while in use.
2. Prefer leaving instances there and placing them by position and rotation.
3. If an instance must follow another object, parenting it is allowed, with two consequences:
   - The pool does not move it back when it returns. Re-parent it yourself, or accept that it stays under the new parent.
   - If the parent is destroyed, the instance is destroyed with it and leaves the pool. If the parent is disabled, the instance counts as returned.
4. To remove a pool and all its instances, in use or not, call `PoolManager.Destroy(prefab)`.

**Expected result:** the number of instances in a pool stays stable over a long session.

## Verification

- Unity recompiles with no errors.
- In Play mode the Hierarchy shows a container named after the prefab with "(pooled)" under the `PoolManager (Singleton)` object.
- After the pool is warm, repeated spawns do not increase the number of children in that container.
- An instance with a duration becomes inactive after that time.
- A reused instance starts with reset state.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `PoolManager.Pick(prefab, count)` | Static method | Returns an active instance that stays until disabled. |
| `PoolManager.Pick(prefab, count, duration, timeMode)` | Static method | Same, returning by itself after the duration. |
| `PoolManager.Pick(prefab, position, rotation, count, duration, timeMode)` | Static method | Same, placed in the world. |
| `PoolManager.GetLastPicked(prefab)` | Static method | The latest instance handed out for the prefab. |
| `PoolManager.Prewarm(prefab, count)` | Static method | Creates the pool or tops up its ready instances. |
| `PoolManager.Destroy(prefab)` | Static method | Destroys the pool and every instance. |
| `gameObject.SetActive(false)` | Unity method | Returns a pooled instance to its pool. |
| `TimeMode` | Enum | `GameTime` or `RealTime`, for the duration. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| The instance shows old state | Nothing resets it between uses. | Reset in `OnEnable`. |
| Setup code runs only for the first use | It is in `Awake` or `Start`. | Move per-use setup to `OnEnable`. |
| The instance vanishes early | A positive duration was passed, or something disabled it or its parent. | Pass `-1f` for manual return and check what disables it. |
| The pool keeps growing | Instances are never disabled, or they are destroyed instead of disabled. | Return them with `SetActive(false)`. |
| Two systems control the same object | A reference was kept after the instance returned. | Drop the reference when disabling it. |
| A second pool appears for the same thing | `Pick` was given an instance or a prefab variant, not the same prefab asset. | Always pass the same prefab reference. |
| Frame spike on the first spawn | The pool is created on first use. | Call `Prewarm` during loading. |

## Boundaries

- **Pooled Instruction runners** are a different pool, covered in `visual-script-run-logic-from-code`.
- **Spawning from Events** uses the **Instantiate from Pool** Instruction, set up by the user or the Agents module.
- **Objects created once** (the player, level geometry) gain nothing from pooling.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/runtime/pooling.md`.
