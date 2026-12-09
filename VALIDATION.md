# Validation — v0.4.4

## Passed offline

- **29** production search-radius assertions passed with engine stand-ins, covering the 4× default, 160m discovery boundary, an actual distant pooled pickup and virtual resource, native query and holder range paths, nested-call handling, actor/resource isolation, cancellation, exception cleanup and live configuration changes.
- **Eight** additional concrete native search hook signatures and mod settings UI registration passed the compiled audit.

- Release build against supplied generated game/RedLoader references: **0 warnings, 0 errors**.
- Original source-selection/storage checks: **33 passed**.
- Original skull calibration checks: **98 passed**, including all 17 final poses and source provenance.
- Approved paired frame construction checks: **127 passed**, preserving the eighteen extra visible frame pieces and sixteen-item build.
- Approved socket/capacity checks: **1,714 passed**. Includes all 256 uploaded poses, stable IDs/order, one-per-item filling through 256, capacity/availability through 360, every withdrawal boundary, invalid count bounds and copy isolation.
- Kelvin policy checks: **15,201 passed**. Covers separate resource identity, free AI type allocation, command/carry routing, loose versus stored item rules, native/Long Stick command isolation, invalid counts and every requested delivery size from 0–20 at every holder quantity from 0–360. Confirms a final 8-item delivery is clipped to one at 359/360.
- Production actor ownership/task checks: **14 passed**. Covers one authoritative controller per physical Kelvin, forced ownership on a player command, cached actor/inventory routing, stale controller state after switching to Long Sticks, unrelated background refreshes, independent actors, invalid pointers and world reset.
- Production socket/quota setup harness: **21 assertions passed** for native list/index setup, real capacity writes, instance-free clones, count preservation and stable rebind/reload.
- Production baked-layout/visible-pile harness: **5,317 assertions passed**. Executes the actual binding, count helper and visual synchronizer using engine API stand-ins. Checks exactly 256 real content objects, a 360-item quota, loaded-count preservation, all approved positions and every fill/withdraw boundary. Verifies actual object activation/deactivation and synchronized used/available pools rather than assuming native index changes hide a model. Unchanged quantities skip reconciliation.
- Production withdrawal regression harness: **278 assertions passed**. Reproduces already-decremented native indexes with a removed rock still visible; the production count helper detects the actual visual delta and the reconciler hides the rock. Covers overflow withdrawals, 256→255, every lower withdrawal through zero, an empty pile, forced correction at unchanged quantity, native list/manager replacement, scope and preserved frame/transforms/contents.
- Production native readout harness: **2,899 assertions passed**. Executes the actual readout helper against a stale 0/360 label for every fill and withdrawal count from 0 through 360; checks loaded contents, manager fallback, inactive/missing UI, vanilla/skull/foreign-holder scope, no unnecessary text writes and unchanged inventory/visual indexes.
- Production native construction assembly harness: **430 assertions passed**.
- Production notebook harness: **27 assertions passed**. Executes KelvinNotebookOrders against engine API stand-ins: private native-data cloning, preserved vanilla order indexes/controller fields, repeated menu rebuilds, actor isolation, missing-controller rejection and Long Stick runtime-data ownership in either initialization order. The Long Stick cloning pattern is modeled; this does not execute both game mods or their native detours together.
- Production own-source lifecycle harness: **10 assertions passed**. Executes KelvinSmallRockSource with engine/runtime stand-ins for activation, inactive session, local pickup identity, disable/destroy cleanup, pooled reuse, missing pickups and managed exception containment.
- Production existing-pickup discovery harness: **18 assertions passed**. Executes KelvinSmallRockDiscovery with engine API stand-ins for pre-existing pickups whose components are disabled, bounded scan cursors/throttling, correct item/visibility/distance/storage scope, world-saver fallback, real and virtual pickup registries, one normal activation request per pass, rejected activation range restoration, duplicate-activation prevention and proxy identity replacement during refresh. The stand-ins model activation and do not execute the native virtual-pickup implementation.
- **41** integration assertions execute pickup discovery, physical-root resolution, source registration, native-target configuration and retirement together against engine stand-ins. They include a general-pool drop absent from the old registries, an unpooled clone with a sleeping trigger, conflicting serialized and live item IDs, a late spawn after an empty scan, incorrect/stored/carried targets, queue limits, cancellation and per-prefab pool reuse.
- Compiled API/ownership audit passed for all **13 concrete native targets**, including postfixes after native group additions/removals and the existing after-Update readout hook. Confirms exact signatures and postfix ordering, scoped actual visibility reconciliation, native index pools, cached state, no inventory/transform/model creation in the synchronizer, two holder markers, before-load registration, shared book page, native IDs, 360/256 limits and embedded profiles, before-load storage setup and a single typed scene search in active-order discovery.
- The embedded complete 1024×1024 book PNG matches the submitted file byte-for-byte. The page loads that image directly and refreshes the native page material; no source texture streaming, pixel rewriting or additional cost labels.
- Compiled audit of **42 Kelvin hook bindings**, with concrete native targets, exact parameter/result/state types and finalizers. Verifies collision-free native type allocation via the working boxed IList insertion, payload checks, private held/dropped clones, no Long Stick DLL dependency, notebook ownership compatibility, source registration/exclusions, own source lifecycle component, lazy work hooks, native holder scope/fullness, partial batch delivery and session lifecycle. Component registration now contains the two private holders plus the source lifecycle marker.
- Compiled pickup crash guard passed: the Kelvin hook specification contains no SpawnInitialize, OnSpawned, OnDisable or OnDestroy detours and does contain OnEnable/SetItemInstance. The prior **v0.4.0 DLL is rejected** by the same guard because it includes SpawnInitialize. This checks compiled hook configuration; it does not recreate or execute the native access violation.
- New compiled guards confirm bounded/throttled registry discovery is connected to task updates, uses native activation refresh and contains no direct item spawning, SwitchToReal call or inventory transfers. Physical actor ownership is connected to command receipt and live-actor checks. Eight concrete native search targets were added for the radius setting, with active-task/type guards and scoped exception cleanup.

The harnesses use engine API stand-ins to exercise production setup and hook logic. They do not execute the game's C++ implementation, native rendering, player transfers or save serialization.

## Exact embedded resources

- Submitted small-rock socket layout: `0c8c69124a4a1095bdadde7174d9a046a2ddf43afad47ceb235046a5bd770999`.
- Approved small-rock frame: `1779e7552298c84e35771714cf3cb59be192b359c7fc5b1a4c8726ad9222908f`.
- Original skull calibration: `d3cc21bf61a8b9d03b32a3281419ec53c129fc222991e2b510f6712ff6441e6e`.
- Submitted book artwork: `f54b75a28d3dcc7c70af027bce5b87f07070fc1bd693d9255daacc97e0ed5a31`.

## Radius update

Ibrahim confirmed that v0.4.3 successfully filled the holders in game. v0.4.4 changes the book image and adds a default 4× multiplier to pickup and holder searches. The compiled audit verifies the added query/actor/holder hook signatures and mod settings registration. The production harness checks the new radius paths with engine stand-ins, including native default-range sentinels, one-time scaling through nested calls, resource/actor isolation, order cancellation, scope restoration after exceptions and changes during play.

## In-game validation still needed

Check counts 0, 1, 255, 256, 257, 359 and 360. The native pile-count correction reads active content roots as its current visual count and clamps the target to the real stored count or 256, whichever is lower. The synchronizer applies actual activation/deactivation and the matching native pools. Verify native interaction, asynchronous model loading and animation behavior through those boundaries. Reject a further deposit at 360; withdraw across 257→256→255; save/reload with an overflow count; confirm the real count is retained. Check an existing holder, a fresh sixteen-stick blueprint, Skull Storage and the original rock holder.

For this update, start with ten stored rocks, withdraw one and check nine visible rocks remain; empty the holder and check there are none. Repeat after save/reload and after moving out of range and returning. Verify the counter and book page still work. These Unity/native UI/rendering/streaming checks cannot be executed here.

## Kelvin checks still needed in game

- Select Get → Small Rocks → Fill Holders and confirm the order is accepted, actual loose item-476 pickups are collected, small-rock models are carried and the correct holder receives them.
- Confirm the normal Rocks command still fills normal rock holders; with LongStickSpear installed, confirm both added notebook entries appear once and Long Sticks still fills its holders.
- Confirm stored/inventory/carried small rocks are not advertised as loose sources. Check environmental, console-spawned and player-dropped small rocks, including pickups that unload and respawn from pools.
- Test a holder at 359/360, full holders, multiple holders, native navigation limits, cancelling/changing orders and save/reload with an active order/carried small rocks.

The build and tests do not execute native AI navigation, resource claims, Unity model loading, Harmony detours, actual pickup/transfer routines or game saves. The prior v0.3.3 storage/pile behavior was confirmed by the user; the new Kelvin integration requires this live check.

## Reported save-load crash

The supplied ErrorLog reports System.AccessViolationException while Il2CppInterop constructs an object wrapper in the native-to-managed SpawnInitialize trampoline, beneath SaveGameManager.Load. The latest log records successful small-rock AI type registration and storage/book setup before the fatal error. v0.4.0 introduced the pickup SpawnInitialize detour. The corrected build removes it and the neighboring pool/destruction detours entirely; source cleanup/reuse moves to the mod's own component callbacks. No user logs or Steam identifiers are bundled in this package.

The user confirmed v0.4.1 fixed loading. v0.4.2 retains its pickup hook set and crash guard. Actual native loading cannot be validated in this environment.

## Reported idle Kelvin task

In the v0.4.2 session, the order selected an item-476 holder with room and the active task kept reporting zero tracked or carried small rocks. Discovery reported zero eligible visits, including while the environmental pool held 198–262 objects. The log identified a separate ordinary PickUps pool. It did not record which registry contained any individual console spawn.

The v0.4.3 build checks that ordinary pool and, when starved of nearby sources, inspects loaded pickup components independently of registry membership. It tests live identity and physical-root activation separately. The offline harness registers real production target objects through these paths using engine stand-ins. The generated-game API audit and the regression guard against v0.4.0’s load-crash hook passed. Ibrahim subsequently confirmed that v0.4.3 filled the holders successfully. The new v0.4.4 radius behavior remains an in-game check.

Build, test, harness and audit messages are in Validation/.

For the radius update, check both loose rocks and a reachable small-rock holder outside the previous search area, then change the setting to 1× and 4× and reissue the order to start a fresh search. Also switch to normal Rocks, Sticks, Long Sticks and Logs and confirm their normal gathering range. Verify the updated book artwork. These native runtime checks require the game.
