## Kirisame Med Timing 1.1.6

**Fixes**

- **SkillsExtended compatibility.** SkillsExtended (First Aid) shortens the actual
  treatment time and only speeds up its own animation layer. Our animation sync
  overwrote that, so surgery time and the animation drifted apart again — most
  noticeable once First Aid had a few levels.
  Now we detect SkillsExtended, read its `FirstAidItemSpeedBuff`, and compensate
  the animation by `1 / (1 - buff)` so both finish together.
  (Verified in game: buff 0.30 → animation ×1.429 → surgery packet and animation
  end at the same moment.)

- **No behaviour change without SkillsExtended.** If the mod is not installed the
  compat layer caches `0` on the first treatment and is otherwise inert — no
  per-frame cost, one reflection read per treatment at most.

**Notes**

- Nothing to configure: the compatibility layer activates automatically.
- If you use SkillsExtended, keep `按手术技能自动补偿 (Skill-Aware Sync)` enabled.
