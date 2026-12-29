## Kirisame Med Timing 1.1.8

**Fixes**

- **Stash / hideout healing works again.** The batch surgery patch used to hook the
  generic `BaseHealthController<T>.TryGetBodyPartToApply` — a method that IL2CPP
  shares between the raid controller and the hideout controller. Hooking it made
  hideout treatments throw `Failed to compare two elements in the array`
  (`MethodAccessException`), so healing from the stash did nothing or crashed.
  Batch surgery is now armed from the in-raid-only
  `MedsInHandsOperation.GoNextBodyPart` prefix instead, and the hideout is left
  untouched.

- **Medkits from every source come with the new max durability.** After raising a
  medical item's HP with the item editor (`hpResource` override), only flea market
  offers showed the new value: trader purchases, bots, raid loot, airdrops and
  rewards never wrote `upd.MedKit.HpResource`, so the client kept showing the old
  durability. All of those paths now fill `HpResource` with the template's current
  `MaxHpResource`. For items you overrode, the randomised durability of bots, flea
  offers and Fence offers is pulled to full as well, and items already in the
  profile are topped up when the server starts.
  New optional `medKitDurability` section in
  `SPT_Runtime/user/mods/KirisameMedTiming/config.json` (all default to `true`):
  `enabled`, `forceFullForOverridden`, `fixExistingProfileItems`.

**Notes**

- No configuration changes are required — the durability sync is on by default.
- The BepInEx config file stays `com.kirisame.medtiming.cfg`.
- This source tree is the diagnostic build: it also writes `[KMTTRACE]` lines into
  the BepInEx log. They are harmless, but they make the log bigger.