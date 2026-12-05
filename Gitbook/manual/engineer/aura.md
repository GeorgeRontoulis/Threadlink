# Aura: Audio

Aura (`com.threadforge.threadlink.aura`) plays `AudioCue` assets on pooled Unity audio sources. No audio component needs to be placed, not even an `AudioListener`: Aura owns the game's one listener (see [Listener](#listener)).

```csharp
Aura.Play(footstep, transform);          // follows the emitter, stops when it is destroyed
Aura.PlayOneShot(footstep, feet.position); // no handle: allocation-free once warm
Aura.Play(explosion, hitPoint);          // at a position
var voice = Aura.Play(chime);            // 2D
if (voice != null)
    await voice.FadeToAsync(0, 1f, stopWhenFinished: true);

Aura.PlayMusic(forestTheme, crossfadeSeconds: 2f);
Aura.SetVolume(AudioCategories.Music, 0.7f);
await Aura.FadeVolumeAsync(AudioCategories.Effects, 0, 0.5f);
```

| API | Behavior |
| --- | --- |
| `Aura.Play(cue[, position \| emitter])` | Returns a `PlaybackHandle`, or null when the category or cue voice limit rejects the voice. |
| `Aura.PlayOneShot(cue[, position \| emitter])` | Plays a voice the caller never controls, such as a footstep or an impact, under the same voice limits; returns whether it started. Its bookkeeping is pooled, so a warm call allocates nothing. |
| `Aura.PlayAsync(ContentAssetId)` | Loads a mapped cue, such as `ContentAssets.Audio.Thunder`; it stays loaded while it plays. |
| `PlaybackHandle` | `IsPlaying`, `RemainingSeconds`, `Stop()`, `FadeToAsync(gain, seconds, stopWhenFinished)`, `WaitAsync()` (how the voice ended). |
| `Aura.PlayMusic(cue, crossfade)` / `StopMusic(fade)` / `CurrentMusic` | One looping music channel with crossfades. Playing the current music again does nothing. |
| `Aura.SetVolume`, `SetMute`, `FadeVolumeAsync`, `SetVoiceLimit` | Per-category player volume, mute and limits, by `AudioCategory`. |

`AuraPlaylist` (a component) crossfades through a list of cues; `AmbienceLayers` keeps several looping layers.

Aura announces on Iris when the music channel changes cue or stops (`MusicChanged`), when a category's volume is set or a volume fade completes (`VolumeChanged`), and when a category is muted or unmuted (`MuteChanged`). A settings menu that subscribes stays in step with volumes changed elsewhere, such as from a loaded save. See [Framework Events](events.md).

## Listener

Aura creates the game's one `AudioListener` when it starts and keeps it for the session. Tell it where to hear from:

```csharp
Aura.FollowListener(cameraTransform);               // every frame, after cameras move
Aura.DriveListener(head.position, head.rotation);   // or place it yourself, every frame if needed
```

| API | Behavior |
| --- | --- |
| `Aura.FollowListener(transform)` | The listener takes the transform's position and rotation every frame, after every other `LateUpdate`, so it hears from where a camera ended up. It snaps at once. Null, or a destroyed target, stops following and leaves it in place. |
| `Aura.DriveListener(position, rotation)`, `DriveListener(position)`, `DriveListener(rotation)` | Places the listener and stops following. Allocation-free. |
| `Aura.Listener`, `Aura.ListenerTarget` | The listener, and the transform it follows (null when driven). |

Unity hears through one listener, so in Play Mode Aura disables every other enabled `AudioListener` in scenes as they load (a camera's default one, say) and logs a warning naming it; it enables them again when it shuts down. Remove those components and follow the object instead. The Runtime Monitor's Aura section shows what the listener follows and how many listeners are active. `Aura.UseListener(listener)` is obsolete: it follows that listener's transform and disables it.

## Categories

Project categories and their voice limits are engineering settings in **Project Settings ▸ Threadlink ▸ Aura**, together with the default scene-music crossfade. Threadlink generates `AudioCategories` from that list (see [Generated IDs](editor-tooling.md#generated-ids)), so code names a category as `AudioCategories.Music` rather than a string, and a cue's **Category** field is a dropdown of the same list. `cue.Category` is the cue's category as an `AudioCategory` (its name is `cue.CategoryName`); `new AudioCategory(name)` covers categories added at runtime.

## Audio zones

An **Audio Zone** (**Add Component ▸ Threadlink ▸ Aura ▸ Audio Zone**) lowers categories as the listener approaches it, and can play a looping cue at its position. Each lowering names a category and the fraction removed at the zone's center; the effect shrinks to nothing at the zone's radius. Where zones overlap, the strongest lowering of each category applies, on top of the player's volume settings. `Aura.ZoneLowering(category)` reports how much zones lower a category now.

## Scene music

Scene music is designer data: add **Scene Music** (**Add Component ▸ Threadlink ▸ Aura ▸ Scene Music**) to an object in the scene and assign a looping cue. When the scene starts, Aura crossfades to it. With Nexus installed, the cue's audio is also loaded while the scene is being prepared and the music starts as the scene is presented.
