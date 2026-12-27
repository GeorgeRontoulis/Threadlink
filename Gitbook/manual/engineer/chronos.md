# Chronos: Time

Chronos manages game time in the core package (`com.threadforge.threadlink`). It provides a shared simulation clock, pause claims, time scale and playtime.

## Simulation time

Read `Chronos.Simulation` once during initialization. Pass this `ISimulationClock` to the systems that need the same time. Its `Tick` counts positive steps. Its `Elapsed` is the accumulated simulation time in seconds, independent of restored playtime. Each `SimulationStep` includes the new tick, total elapsed time, delta in seconds and whether the step came from an external source.

```csharp
public sealed class Tide : ThreadlinkSubsystem<Tide>
{
    public double Elapsed { get; private set; }

    protected override void OnSubsystemInit() =>
        Retain(Chronos.Simulation.Subscribe(Advance));

    private void Advance(SimulationStep step) => Elapsed += step.DeltaTime;
}
```

The clock samples once per Iris Update. Local simulation follows the scaled frame delta and stops while paused. The first step after subscribing contains only that step's delta. Callbacks run in subscription order on the main thread. A listener can dispose its token during delivery. New listeners join on the next step. A failing listener is logged and the rest still run. Session shutdown disconnects listeners and the external source.

### External time

Implement `ISimulationTimeSource.TryGetTime(out double seconds)` to read an absolute timestamp from a replay or shared simulation. Connect with `var connection = Chronos.UseSimulationTime(source)`. Dispose the connection when leaving that simulation. Only one connection is allowed. A stale connection cannot release a replacement.

The first finite, nonnegative timestamp establishes the baseline. Repeated, backward or invalid readings produce no step. Returning false withholds a reading. The next valid step includes the gap, so adjust the source's offset when a gap should be frozen. Consumers that cannot simulate large jumps should bound their own catch-up work. Switching sources keeps `Elapsed` continuous.

An external source decides its own pause and rate. A local pause still affects Unity and playtime. UI, input and rendering continue to receive their normal Iris callbacks. Use [external Iris frames](iris.md) only if another loop should take over the entire frame pipeline.

The Runtime monitor shows the active source, simulation seconds, steps and listener count. Read `ISimulationClock.ListenerCount` to check subscription lifetimes in tests.

## Pausing

Pausing is a claim. The game is paused while any claim is held, so a pause menu, a disconnected gamepad and a cutscene each pause and resume without undoing each other:

```csharp
private IDisposable pause;

private void OnDeviceLost(DeviceLost lost) => pause ??= Chronos.Pause();

private void OnDeviceRegained(DeviceRegained regained)
{
    pause?.Dispose();
    pause = null;
}
```

| API | Behavior |
| --- | --- |
| `Chronos.Pause()` | Pauses until the returned claim is disposed. Disposing a claim twice releases it once. |
| `Chronos.IsPaused`, `PauseClaims` | Whether any claim is held, and how many. |
| `Chronos.TimeScale` | The game's time scale while it is not paused, such as 0.5 for slow motion. Set the time scale here, not on `Time.timeScale`. |

While paused, `Time.timeScale` is 0; otherwise it is `Chronos.TimeScale`. Unscaled time keeps running, so UI, Aura fades and screen transitions work in a pause menu. `PauseChanged` is announced on Iris when the first claim is taken and when the last is released. When the session ends, the time scale returns to what it was before the session.

To pause whenever a screen blocks gameplay, such as a pause menu, turn on **Pause While Blocked** in **Project Settings ▸ Threadlink ▸ Dextra** ([Dextra](dextra.md#screens)).

## Playtime

`Chronos.Playtime` is the real time played while the game is not paused. Store it in your save and restore it with `Chronos.SetPlaytime` when the save loads. Restoring preserves the exact tick count. Accumulation stops at `TimeSpan.MaxValue`. Set `Chronos.CountsPlaytime` to false where time should not count, such as the title screen.

```csharp
save.Playtime = Chronos.Playtime.TotalSeconds;                      // when saving
Chronos.SetPlaytime(TimeSpan.FromSeconds(loaded.Playtime));          // when loading
```

The [Runtime monitor](editor-tooling.md#runtime-monitor) shows the pause claims, time scale and playtime.
