---
name: visual-script-audio-from-code
description: "Use this skill whenever C# code should play, stop, query or adjust sounds through Visual Script's audio system, or read and change its volume settings, using AudioManager and VolumeManager. Typical requests are 'play a sound from code with Visual Script', 'play a sound effect at a position', 'fade out the music', 'stop every sound from this object', 'change the pitch of a playing sound', 'build a volume slider', 'my Audio Source ignores the volume settings' or 'react when the music volume changes'. Covers AudioConfig, channel defaults, sound ids, stopping and fading, IAudio, the six volumes and change notifications. Do NOT use for playing audio from Events with the built-in Instructions, for Unity's Audio Mixer setup, or for custom nodes (see visual-script-custom-instructions)."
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

# Play Audio and Control Volumes from Code

Visual Script plays sounds through `AudioManager`, which owns pooled audio sources and sorts every sound into one of five channels: Sound Effect, Ambient, Music, Voice and UI. `VolumeManager` holds one volume per channel plus a Master volume, and saves them. Code that plays through these managers gets the same channel volumes, defaults and stop commands as the Play Instructions in Events.

## When to use this skill

- Code needs to play a sound that respects the game's volume settings.
- Code must stop, fade or change a sound that is playing.
- A settings menu needs to read and write the volumes.
- A hand-placed `AudioSource` should follow the channel volumes.

## Prerequisites

- `works.catsoft.visualscript` 1.0.8 or newer is installed (listed in `Packages/manifest.json` or present under `Packages/`). If not, stop and tell the user to install Visual Script.
- Unity 6000.7 or newer.
- The script lives under `Assets/`, in an assembly that references `VisualScript.Runtime.Core`. See `visual-script-setup-and-overview`.
- Sounds are `AudioResource` assets (`UnityEngine.Audio`), which includes `AudioClip`.
- Audio plays in Play mode only.

## Quick start

1. Start from a channel's default settings and place the sound.

```cs
using System;
using UnityEngine;
using UnityEngine.Audio;
using VisualScript.Runtime;

public class AcmeHitSound : MonoBehaviour
{
    [SerializeField] private AudioResource m_Sound;

    public Guid PlayAt(Vector3 position)
    {
        if (this.m_Sound == null) return Guid.Empty;

        using Args args = Args.Get(this.gameObject, this.gameObject);

        AudioConfig config = AudioUnityRepository.Get
            .GetConfig(AudioChannel.SoundEffect, args)
            .WithLocation(position);

        return AudioManager.Play(this.m_Sound, config);
    }
}
```

2. Assign an audio clip and call `PlayAt` in Play mode. The sound plays at that point with the Sound Effect channel's settings and volume.
3. Keep the returned `Guid` only if the sound must be stopped or changed later.

## Workflows

### Workflow: Play a sound from the channel defaults

**Goal:** a sound that uses the settings the designer configured for its channel.

**Steps:**
1. Pick the `AudioChannel`: `SoundEffect`, `Ambient`, `Music`, `Voice` or `UI`. It decides which volume applies.
2. Get an `Args` for the object the sound belongs to. The channel settings are signals, so a random pitch or a position based on Source is resolved once, with this context.
3. Call `AudioUnityRepository.Get.GetConfig(channel, args)`.
4. Adjust the result with the `With…` methods. Each returns a modified copy:

| Method | Changes |
| :--- | :--- |
| `WithLoop(bool)` | Whether the sound loops. |
| `WithVolume(float)` / `WithPitch(float)` | The sound's own volume and pitch. |
| `WithLocation(Vector3)` | Plays at a fixed world point. |
| `WithLocation(Transform)` | Follows a transform every frame. |
| `WithTarget(GameObject)` | Marks the sound as belonging to an object, and follows it. |

5. Call `AudioManager.Play(resource, config)`. It returns the sound's id.
6. A sound with a target can later be found by that object (`Stop(GameObject, …)`, `IsPlaying(GameObject)`).

**Expected result:** the sound plays, and changing the channel's volume or Master changes its loudness.

### Workflow: Play a sound with explicit settings

**Goal:** full control, independent of the project's channel settings.

**Steps:**
1. Build an `AudioConfig` with its constructor. Use named arguments: it has many parameters and only the last three (`target`, `locationTransform`, `locationPosition`) are optional.
2. Most arguments map one to one onto `AudioSource` properties. The others:

| Argument | Meaning |
| :--- | :--- |
| `timeScale` | The clock the sound follows: `TimeScale.GameTime`, `TimeScale.RealTime`, or a component that implements `ITimeScale`. |
| `transition` | Fade-in seconds. `0` starts at full volume. |
| `channel` | The channel whose volume applies. |
| `hasTarget` / `target` | Ties the sound to a game object for later lookups. |
| `locationTransform` | A transform to follow. Takes precedence over `locationPosition`. |
| `locationPosition` | A fixed world point. |
| `omniRadius` / `blendDistance` | Distance-based spread. Pass `0` for both to keep `spread` constant. |

```cs
using System;
using UnityEngine;
using UnityEngine.Audio;
using VisualScript.Runtime;

public class AcmeEngineLoop : MonoBehaviour
{
    [SerializeField] private AudioResource m_Loop;

    private Guid m_AudioId;

    private void OnEnable()
    {
        if (this.m_Loop == null) return;

        AudioConfig config = new AudioConfig(
            timeScale: TimeScale.GameTime,
            transition: 0.25f,
            channel: AudioChannel.SoundEffect,
            loop: true,
            priority: 128,
            volume: 0.8f,
            pitch: 1f,
            stereoPan: 0f,
            spatialBlend: 1f,
            reverbZoneMix: 1f,
            volumeRolloff: AudioRolloffMode.Logarithmic,
            minDistance: 1f,
            maxDistance: 60f,
            dopplerLevel: 0f,
            spread: 0f,
            omniRadius: 0f,
            blendDistance: 0f,
            hasTarget: true,
            target: this.gameObject,
            locationTransform: this.transform
        );

        this.m_AudioId = AudioManager.Play(this.m_Loop, config);
    }

    private void OnDisable()
    {
        AudioManager.Stop(this.m_AudioId, 0.25f).Fire(null, this);
    }

    public void SetThrottle(float throttle)
    {
        IAudio audio = AudioManager.GetActive(this.m_AudioId);
        if (audio != null) audio.Pitch = Mathf.Lerp(0.8f, 1.6f, throttle);
    }
}
```

**Expected result:** a looping sound follows the object, changes pitch with the throttle, and fades out when the component is disabled.

### Workflow: Stop and fade sounds

**Goal:** end one sound or a group of sounds.

**Steps:**
1. Choose by what you know:

| Call | Stops | Returns |
| :--- | :--- | :--- |
| `Stop(id)` | That sound, at once. | Nothing |
| `Stop(id, seconds)` | That sound, fading out. | `Awaitable` |
| `Stop(resource, seconds)` | Every sound playing that resource. | `Awaitable` |
| `Stop(gameObject, seconds)` | Every sound whose target is that object. | `Awaitable` |
| `StopChannel(channel, seconds)` | Every sound on that channel. | `Awaitable` |

2. `await` the result when what follows depends on silence (loading a scene after the music fades). Otherwise call `.Fire(null, this)` on it so an exception is still logged.
3. Stop a sound before destroying the object it follows. Destroying the target does not stop the sound: it keeps playing at the last position.
4. Fade-outs run on real time, so they finish even while the game is paused.

**Expected result:** the chosen sounds end, with or without a fade.

### Workflow: Query and change a playing sound

**Goal:** inspect or adjust a sound after it started.

**Steps:**
1. Test with `AudioManager.IsPlaying(id)`, `IsPlaying(resource)` or `IsPlaying(gameObject)`.
2. Get the live sound with `AudioManager.GetActive(id)`. It returns an `IAudio`, or `null` once the sound has ended. Treat `null` as "it ended", not as an error.
3. Read or write its `Volume`, `Pitch` and the other playback properties. The change affects only that sound.
4. Do not keep an id in long-lived state. An id that has ended is not reused, but it no longer resolves.
5. A Play Instruction in an Event can store its sound's id as text. `Guid.TryParse` turns that text back into an id.

**Expected result:** one sound changes while others playing the same resource are unaffected.

### Workflow: Read and change the volumes

**Goal:** a settings menu drives the six volumes.

**Steps:**
1. Reach a volume as a `Volume` object: `VolumeManager.Master`, `SoundEffect`, `Ambient`, `Music`, `Voice`, `UI`. Its `Value` is between 0 and 1, and is clamped on assignment.
2. Or go through the channel: `VolumeManager.Get(channel)` and `VolumeManager.Set(channel, value)`.
3. For a serialized field where a designer picks which volume to change, use the `AudioVolume` enum, which adds `Master` to the five channels. Handle `Master` before casting to `AudioChannel`: the channel methods reject it.
4. React to changes with `VolumeManager.EventChange` (any volume) or a volume's own `EventChange` (its new value). Unsubscribe in `OnDisable`: the events are static and outlive the component.
5. Volumes are saved as shared data, common to every profile. Call `SaveLoadManager.SaveShared()` after the player changes them.
6. A sound's final loudness is its own volume, multiplied by its channel volume, multiplied by Master.

```cs
using UnityEngine;
using VisualScript.Runtime;

public class AcmeVolumeSetting : MonoBehaviour
{
    [SerializeField] private AudioVolume m_Volume = AudioVolume.Master;

    public float Value
    {
        get => this.m_Volume == AudioVolume.Master
            ? VolumeManager.Master.Value
            : VolumeManager.Get((AudioChannel) this.m_Volume);
        set
        {
            if (this.m_Volume == AudioVolume.Master) VolumeManager.Master.Value = value;
            else VolumeManager.Set((AudioChannel) this.m_Volume, value);
        }
    }

    public void Apply(float value)
    {
        this.Value = value;
        SaveLoadManager.SaveShared();
    }
}
```

**Expected result:** moving the control changes the loudness of every sound on that channel, and the value is still there in the next session.

### Workflow: Make a hand-placed Audio Source follow the volumes

**Goal:** an `AudioSource` in the scene respects the channel and Master volumes.

**Steps:**
1. Know why it does not by default: the managers only govern the sources that `AudioManager` creates.
2. Prefer playing the sound through `AudioManager`. When the source must stay in the scene, apply the volumes to it and refresh when they change.

```cs
using UnityEngine;
using VisualScript.Runtime;

[RequireComponent(typeof(AudioSource))]
public class AcmeAudioSourceVolume : MonoBehaviour
{
    [SerializeField] private AudioChannel m_Channel = AudioChannel.Ambient;
    [SerializeField, Range(0f, 1f)] private float m_Volume = 1f;

    private AudioSource m_Source;

    private void OnEnable()
    {
        this.m_Source = this.GetComponent<AudioSource>();

        VolumeManager.EventChange += this.Refresh;
        this.Refresh();
    }

    private void OnDisable()
    {
        VolumeManager.EventChange -= this.Refresh;
    }

    private void Refresh()
    {
        this.m_Source.volume = this.m_Volume * VolumeManager.Get(this.m_Channel) * VolumeManager.Master.Value;
    }
}
```

**Expected result:** the scene's Audio Source gets louder and quieter with the channel and Master volumes.

## Verification

- Unity recompiles with no errors.
- In Play mode the sound is audible when the method runs.
- Lowering the channel volume or Master in the Visual Script audio settings, or from code, lowers the sound.
- `AudioManager.IsPlaying(id)` is true while the sound plays and false after it ends or is stopped.
- After a fading stop, `GetActive(id)` returns `null` once the fade time has passed.

## API quick reference

| Entry point | Type | What it does |
| :--- | :--- | :--- |
| `AudioManager.Play(AudioResource, AudioConfig)` | Static method | Plays a sound and returns its `Guid`. |
| `AudioManager.Stop(…)` / `StopChannel(…)` | Static methods | Stop by id, resource, target object or channel, with an optional fade. |
| `AudioManager.IsPlaying(…)` | Static methods | Query by id, resource or target object. |
| `AudioManager.GetActive(Guid)` | Static method | The live `IAudio`, or `null`. |
| `AudioConfig` | Readonly struct | The settings of one sound. Constructor plus `WithLoop`, `WithVolume`, `WithPitch`, `WithTarget`, `WithLocation`. |
| `AudioUnityRepository.Get.GetConfig(AudioChannel, Args)` | Method | A config built from the channel's project settings. |
| `IAudio` | Interface | A playing sound: `Volume`, `Pitch` and other playback properties. |
| `AudioChannel` | Enum | The five channels. |
| `AudioVolume` | Enum | The five channels plus `Master`, for serialized fields. |
| `VolumeManager.Master`, `SoundEffect`, `Ambient`, `Music`, `Voice`, `UI` | Static properties | The six `Volume` objects. |
| `VolumeManager.Get(AudioChannel)` / `Set(AudioChannel, float)` | Static methods | Channel volume by enum. |
| `VolumeManager.EventChange` | Static event | Raised when any volume changes. |
| `Volume.Value` / `Volume.EventChange` | Members | One volume and its own change event. |

## Common issues

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| A sound keeps playing after its object was destroyed | The target is a reference, not a parent. | Stop the sound in `OnDisable` or before destroying. |
| `ArgumentOutOfRangeException` from `VolumeManager` | `AudioVolume.Master` was cast to `AudioChannel`. | Handle Master through `VolumeManager.Master`. |
| A scene Audio Source ignores the volume settings | It was not created by `AudioManager`. | Play through the manager, or apply the volumes as in the last workflow. |
| `GetActive` returns `null` | The sound ended, or the id was never valid. | Check for `null`; do not store ids long term. |
| The sound is heard everywhere at the same level | `spatialBlend` is 0, or no location was set. | Set a location and a spatial blend of 1 for a 3D sound. |
| Volumes reset next session | The shared data was not saved. | Call `SaveLoadManager.SaveShared()` after a change. |
| Every hit sounds identical | The config was built once and reused. | Call `GetConfig` per sound so random values are resolved each time. |

## Boundaries

- **Playing audio from Events** uses the built-in Play Instructions, set up by the user or the Agents module.
- **Audio Preset assets** come from a separate module; any preset exposes the same `GetConfig` method.
- **Unity's Audio Mixer**, snapshots and effects are Unity features outside this skill.
- **Saving.** The save system itself is in `visual-script-save-custom-state`.
- Online page: `https://docs.visualscript.dev/docs/scripting-api/runtime/audio.md`.
