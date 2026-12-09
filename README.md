# Skull & Small Rock Storage v0.4.4

Adds Skull Storage and Small Rock Storage together on one blueprint-book page. The small-rock holder uses Ibrahim's approved frame and stored-rock layout, holds **360 small rocks**, and displays at most **256 rock models**. Single player; RedLoader 0.8.6 or compatible.

v0.4.4 includes the supplied BookArtwokPage1.png as the complete book page and adds a configurable 4× search radius for Kelvin’s Small Rocks order.

In v0.4.3, Kelvin checks the ordinary loose-item pool and can locate loaded small rocks outside the world registries. The game can store a rock’s current item ID on its item instance and keep its player interaction trigger asleep. The mod reads that identity and gives Kelvin a target on the physical rock.

## Install

Close the game and copy the included Mods folder into your Sons of the Forest game folder. Replace Mods/SkullStorage.dll and Mods/SkullStorage/manifest.json. Keep one SkullStorage DLL installed.

Fully restart the game after replacing the DLL. Native hooks installed by an older DLL remain in the running game process until it exits. The new log prefix is **[SkullStorage 0.4.4]**.

This is the regular baked build, replacing the temporary frame/socket editors. Your submitted layouts are included in the DLL; no external layout JSON is required. Older editor JSONs can remain as backups and are not read or overwritten by this build.

## Ask Kelvin to fill Small Rock Storage

1. Build a Small Rock Storage and leave some space in it.
2. Talk to Kelvin using his notebook.
3. Select **Get → Small Rocks → Fill Holders** and give him the order.

Kelvin gathers actual loose small rocks from the ground (item 476), using the native rock gathering/carrying behavior with a separate small-rock identity and model. Native navigation, pickup availability and carrying limits still apply. Place holders where he can reach them and make sure there are loose small rocks nearby.

For a quick test, stand near Kelvin and a holder with space, spawn a few small rocks on level ground, then give him the order. Watch for the ground pickups to disappear as he gathers them and the holder counter to rise when he delivers them. `spawnitem 476` places a small rock in the world.

The command targets Small Rock Storage. The normal Rocks command keeps its original resource and holders. This update adds no skull gathering command. The Long Stick mod is optional; if installed, its Long Sticks command is retained alongside Small Rocks.

Holder fullness uses the real **360-item** quantity, independently of the 256 visible models. A delivery larger than the remaining space is limited to what fits.

## Kelvin search radius setting

Open **Mod Settings → Skull & Small Rock Storage** and adjust **Kelvin small-rock search radius multiplier**. The default is **4×**, with a range of **1×–20×**. The same multiplier applies to loose small-rock discovery, native resource selection and the Small Rock Storage holder search. Changes take effect on subsequent searches during play. Existing chosen targets can finish their current trip.

A value of **1×** restores the earlier search ranges. At the default 4×, the ground-pickup discovery radius grows from 40 metres to 160 metres. Native search distances are multiplied from their original values. The multiplier is scoped to Kelvin’s active **Small Rocks** order. His Sticks, Long Sticks, Rocks, Logs and other orders use their normal search ranges.

The game’s native navigation and loaded-world availability still determine which resources Kelvin can reach.

## Storage and appearance

- Small Rock Storage stores native small rocks (item 476), with an actual inventory capacity of **360**.
- The first 256 stored rocks fill the approved 256 socket positions, one visible rock per stored item.
- Rocks **257–360** increase the saved item count without adding more visual slots or models.
- Taking rocks back from above 256 keeps the visible pile full until the stored count falls below 256. Then the pile shrinks with the remaining count.
- At **256 or fewer**, taking one stored rock removes one visible rock; emptying the holder leaves no visible rocks.
- The counter keeps increasing through **360/360** even after the visible pile is full. It reads saved contents directly, including after loading an existing holder.
- Actual contents use the game's normal structure/item save data. The layout and capacity are installed into the private prefab before structure/save loading.
- The original Skull Storage calibration and native capacity are preserved. The vanilla rock holder is unchanged.

The book page has Skull Storage above Small Rock Storage. The approved small-rock wooden frame costs **16 sticks**: the original seven items plus nine paired steps for its eighteen added visible frame pieces. Construction ghosts and normal per-item construction progress use that frame.

The full uploaded **BookArtwokPage1.png** is embedded unchanged at 1024×1024, including the two holder drawings and printed **7-stick / 16-stick** costs. The page uses the native blueprint slots and captions; it adds no extra material list.

## Performance

This build contains the fixed 256 physical content sockets, with no extra 104 dummy/hidden sockets or additional models for overflow storage. Frame/socket editing panels, numbered previews, frame mesh extraction, GPU readback and editor polling are removed. Native slot configuration is cached after initialization; approved poses are reapplied from a cached list after native content refresh.

The native non-unique visual-count calculation is scoped to this custom holder and maps the real count to `min(stored, 256)`. It measures actual content-root visibility rather than assuming native used indexes still match the models. A cached per-holder synchronizer corrects the 256 content objects and their index pools after transfers/refreshes. The existing native update hook catches quantity changes; unchanged quantities skip the visual scan. The native group/item maximum remains 360. These corrections never change saved item counts or create additional models.

While the order is active, Kelvin checks nearby existing pickups in the environmental and ordinary ground-item pools, saved-world entries and virtual-pickup registries. If he still lacks a loose source within the configured discovery radius, the mod requests an unsorted snapshot of loaded pickup components, including sleeping triggers. It processes up to 32 entries per pass and waits at least 12 seconds after a completed snapshot before requesting another. The engine enumerates that component type up front. Native registration events continue to catch newly activated pickups. Stored items, player equipment, AI-carried items and inactive pool reserves are excluded.

Task ownership is cached by physical actor/inventory. The controller receiving a new command becomes authoritative, so background notebook copies cannot reactivate an old Small Rocks order after switching to Long Sticks or another task.

## Troubleshooting Kelvin

After updating, check for **[SkullStorage 0.4.4]** in the current session’s `Latest.log`. If Kelvin acknowledges the order but stays idle, reissue it beside loose small rocks and a holder with room. `KELVIN SCENE COMPLETE` reports how many item-476 objects were found and how many were loose nearby. `KELVIN TRACK`, `KELVIN VALIDATE`, `KELVIN PICKUP` and `KELVIN DEPOSIT` show how far the task progressed. Share the new log if gathering or delivery stops.

This release was built against the supplied game assemblies. Offline checks cover pickup selection, physical target setup, pooled reuse, the notebook and storage. Live pathfinding, animations and delivery require an in-game test.
