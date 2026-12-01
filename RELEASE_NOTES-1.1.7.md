## Kirisame Med Timing 1.1.7

**Fixes**

- **Auto-cancel actually cancels now.** When a medicine item was re-armed (for example
  when you switch to the next limb), the watcher was torn down *after* the item had
  been stored, so it stored an empty item. The watcher then took itself off on the
  very first tick and the whole treatment ran without auto-cancel — which is why
  "stop when the limb is full" worked only sometimes.
  The item is now stored after the watcher is re-armed, so every treatment keeps it.

- **Surgery animation and treatment time end together.** The game's start delay
  (the moment before the healing animation really begins) was not scaled with the
  animation, so the surgery packet landed a little early or late relative to the
  animation. The start delay is now scaled with the same multiplier, and if you
  change movement (walk / run / stand still) during that phase, the remaining delay
  is re-scaled live so the two stay in sync.

- **No more hiccup when you change movement during treatment.** Putting the weapon
  away also happens when you swap weapons, not only when the treatment ends, and
  the animation speed was being restored to normal at that moment. That produced a
  short stutter (up to ~250 ms) before the correct speed was written back.
  The restore is now limited to the actual local treatment and only when it is
  really over.

- **A failure no longer disables the feature for good.** If the adaptive speed hit
  an error, the "adaptive heal speed" switch in the config file was turned off and
  written to disk — one hiccup was enough to disable it until the next manual
  change. Failures now only affect the current session, the config is left alone,
  and the next medicine tries again.

- **Plugin GUID constant fixed.** The declared GUID did not match the one the
  plugin registers under, so other mods depending on this one could not find it.

- **Duplicate hooks with Make Meds Great Again removed.** With that mod installed
  the healing hooks were installed twice, which doubled some work per limb and
  duplicated log lines.

**Notes**

- No new configuration options — everything above is a fix.
- The BepInEx config file stays `com.kirisame.medtiming.cfg`.
- This source tree is the diagnostic build: it also writes `[KMTTRACE]` lines into
  the BepInEx log. They are harmless, but they make the log bigger.
