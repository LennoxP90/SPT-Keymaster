# Moving from Keymaster 1.1.x (SPT 4.1) to 2.0.0 (SPT 5.0)

Keymaster 1.1.x is for SPT 4.1 and 2.0.0 is for SPT 5.0. They are separate downloads. If you stay on 4.1, stay on the 1.1.x
listing: the 2.0.0 archive will not load there (the server refuses it by version and the 5.0 client plugin does not load under
the 4.1 BepInEx).

## What carries over

- Your KM Case and KM Vault, if you bring your profile across. They are the same items, one of each per profile.
- Money targets, "Bring on every map" marks and the vault gift record. They live in the mod's `data/state.json` on the server,
  per profile.
- The server settings in `config/config.json` (Therapist price, loyalty level, vault gift).

## What does not carry over

- **The 4.1 `@backport` key tags.** On 4.1 a MapVariants backport map learned under `<map>@backport` (for example
  `factory4_day@backport`). SPT 5.0 has no MapVariants, so those entries are never read. On 5.0 the variant comes from Classic
  Maps: `bigmap@classic`, `factory4_day@halloween`. I did not convert the old tags, because Halloween was never backport and
  the key sets on 5.0 are not verified against 4.1's.
- **Learned keys from 4.1.** The learned list is `data/keys-learned.json` in the server half's folder. A fresh 5.0 install
  starts without one and uses the seed list, which has all 15 maps. If you copy the 4.1 file over, its bare entries
  (`bigmap`, `woods`, ...) are read as they are and replace the seed for those maps until a 5.0 raid learns them again, so I
  suggest you do not copy it. Delete it if you did. Each map relearns on the first raid you play on it.
- Both halves of the mod: use the 2.0.0 archive's server and client folders, not the 1.1.x ones. The item models are rebuilt
  for the 5.0 engine.

## Steps

1. Back up your profile.
2. Extract the 2.0.0 archive into the SPT 5.0 folder and restart the server.
3. Put the KM Case on your PMC. The secure container is the safe place; the access-card move at the map screen needs the
   case in your equipment.

## What to expect on the first raids

- A map with no learned entry uses the seed list. After the first raid the log (with Verbose on) shows
  `learned <map>: N keys`.
- With Classic Maps, the first raid after you pick a variant may log `learn skipped for <map>: choice not decided yet`. The
  next raid learns it.
- Classic Factory and Halloween Factory learn no keys yet and use the base Factory list.
