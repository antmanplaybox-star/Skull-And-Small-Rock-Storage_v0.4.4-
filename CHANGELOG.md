# v0.4.4

- Updated the complete book page to Ibrahim’s supplied BookArtwokPage1.png.
- Added the mod setting Kelvin small-rock search radius multiplier, default 4× and adjustable from 1× to 20× during play.
- Applied the multiplier to small-rock discovery, native pickup searches and Small Rock Storage holder selection during the Small Rocks order.
- Scoped native range changes by Kelvin’s active task, actor and resource query, with nested-call and exception cleanup. Other resource orders retain their normal search ranges.

# v0.4.3

- Kelvin checks the general ground-item pool for loose small rocks and can find spawned or pre-existing pickups that fall outside the game registries.
- Recognition uses the live item instance and available native identity data. The active physical rock can serve as a gathering target while its interaction trigger sleeps.
- Targets follow individual world objects through command changes and pool reuse. Added diagnostics distinguish a missed pickup from a pickup Kelvin discovers but declines to collect.

# v0.4.2

- Added bounded discovery of existing small-rock pickups in environmental pools, saved-world entries and the native virtual-pickup registries, covering sources missed by activation events.
- Added nearby stock virtual-pickup activation through the game's normal state machine, with native activation limits, distance checks, one request per pass and safe handling of pooled proxy reuse.
- Fixed task ownership so the actual Kelvin actor/inventory follows the controller receiving the command. Stale controller copies cannot keep the Small Rocks order active after switching commands.
- Added discovery counters and regression tests for existing/disabled pickups, budgets, source exclusions, virtual activation and controller aliases.
- Kept the save-load crash fix, existing pickup hook set, Long Stick compatibility, storage layouts, artwork and capacities.

# v0.4.1

- Removed the **PickUp.SpawnInitialize** detour implicated in the reported fatal error while loading a save.
- Removed the other native pickup pool/destruction detours. Loose-source discovery now uses **OnEnable** and **SetItemInstance**, matching the working Long Stick integration.
- Added a private source component during deferred gameplay preparation to handle pooled pickup cleanup and reuse through its own Unity callbacks.
- Cleared pending source identities when a queued pickup has expired, moved into storage/inventory or cannot be prepared, allowing later reactivation to be tracked again.
- Added a compiled crash regression guard that rejects v0.4.0's hook configuration and checks the corrected build, plus production source-lifecycle tests with engine API stand-ins.
- Kept the Small Rocks / Fill Holders command, native inventory saving, capacities, approved layouts, artwork and existing storage/pile fixes.

# v0.4.0

- Added **Kelvin → Get → Small Rocks → Fill Holders**.
- Added loose small-rock discovery, a separate AI item identity, native rock gathering/carrying behavior and small-rock held/dropped models.
- Connected the command to Small Rock Storage with real 360-item fullness checks and partial deliveries that fit the remaining space.
- Preserved normal Rocks and Long Stick commands. Notebook registration keeps existing order indexes and avoids duplicating entries when the Long Stick mod owns Kelvin's runtime notebook.
- Added event-based pickup tracking, bounded preparation, lazy gathering hooks, pooled-source removal and world-exit cleanup.
- Preserved the approved frame/socket layouts, 256-model pile, withdrawal/count fixes, supplied artwork, native saving and build costs.

# v0.3.3

- Fixed small rocks staying visible after they were taken from storage.
- Synchronized the actual rock objects and native slot indexes with the saved quantity after deposits, withdrawals and layout refreshes.
- Changed the current visual-count check to measure visible rock objects rather than potentially stale native used indexes.
- At 256 or fewer stored rocks, each withdrawal removes one visible rock. Above 256, the pile stays full until the count falls below that limit; an empty holder shows no rocks.
- Cached the synchronization state so unchanged quantities skip the visual scan.
- Preserved the 360-item capacity, approved frame/socket layout, book artwork, live counter, 16-stick construction and native saving.

# v0.3.2

- Replaced the placeholder book page with Ibrahim's uploaded artwork, unchanged: Skull Storage above Small Rock Storage, with the printed 7-stick and 16-stick costs.
- Fixed the small-rock counter staying at **0/360** while the pile filled. Its native interaction label now reads the real saved small-rock count after the game's UI update.
- The readout continues counting above the 256-model visible limit and updates for deposits, withdrawals and loaded contents.
- Preserved all approved frame/socket poses, 360-item capacity, 256-model limit, normal construction and native saving.
- Removed the old source-texture streaming/copy process; the full page is loaded directly from the embedded PNG.

# v0.3.1

- Baked the submitted small-rock placement file with all **256 visible sockets**, preserving their exact source references, positions, rotations and scale.
- Increased actual small-rock capacity to **360**, while the visible pile stops at 256.
- Added a scoped native visual-count correction so overflow storage stays invisible and the pile remains full when withdrawing rocks above 256.
- Kept native inventory saving and stable structure IDs, with the expanded quota/layout installed before save loading.
- Removed temporary frame/socket editor panels, previews, GPU mesh extraction and editor polling from the regular build.
- Cached small-rock setup and restored poses after native content refresh.
- Preserved the approved custom frame, paired **16-stick** construction, calibrated Skull Storage and shared book page.

This earlier build still used placeholder book artwork; v0.3.2 replaces it.
