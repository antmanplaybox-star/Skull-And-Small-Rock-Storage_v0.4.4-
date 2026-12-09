# Build Skull & Small Rock Storage v0.4.4

Requires .NET 6 SDK plus generated game and RedLoader/SDK references. From the extracted package root:

    dotnet build Source/src/SkullStorage.csproj -c Release -p:GameDir="C:\Games\Sons Of The Forest"
    dotnet run --project Source/tests/Tests.csproj -c Release -- "Source/src/Assets/SkullStorageLayout.json" "Source/src/Assets/SmallRockStorageDesign.json"
    dotnet run --project Source/native-harness/NativeHarness.csproj -c Release -- "Source/src/Assets/SmallRockStorageDesign.json"

GameAssembliesDir, LoaderDir and UserLoaderDir may be supplied separately. The native harness uses API stand-ins and does not need the game references.

Audit:

    dotnet run --project Source/audit/Audit.csproj -c Release -p:LoaderDir="C:\Games\Sons Of The Forest\_Redloader\net6" -- "Source/src/bin/Release/net6.0/SkullStorage.dll" "C:\Games\Sons Of The Forest\_Redloader\Game" "Source/src/manifest.json" "C:\Games\Sons Of The Forest\_Redloader\net6\SonsSdk.dll"

SmallRockCapacity defines 360 actual items and 256 visible models. RockSocketRuntime binds the immutable embedded profile before prefab registration. RockSocketBinding clones only its 239 additional real visual sockets. SmallRockStorageHolder caches initialization and restores the native quota. SmallRockPileCounts implements the scoped current/target visual-count correction. The native item manager and structure storage continue to own item contents and save data.

SmallRockCountReadout updates only this holder's active native count label after InWorldLayoutItemGroup.Update. It reads item 476 from the native item manager independently of the visible pile count. The regression harness reproduces the stale 0/360 label and exercises the production helper through all fill/withdrawal counts.

SmallRockPileCounts now measures actual content-root activation instead of native used indexes. SmallRockPileSync is cached per holder and reconciles the 256 content roots and native used/available index lists against min(saved count, 256). Its force refresh runs after concrete InWorldLayoutItemGroup.TryAddItem/TryRemoveItem and the existing native layout refresh; the existing native Update postfix handles changed counts without scanning an unchanged pile. It never transfers items, edits poses or creates more models. The harness executes this production logic for actual fake-engine activation/deactivation, stale-index withdrawals and empty/overflow boundaries.

StorageBookArt loads the complete embedded BookArtwokPage.png and updates the current native page material on book localization/page refresh. The three original calibration JSONs are embedded unchanged. The new supplied BookArtwokPage1.png is stored as Assets/BookArtwokPage.png, embedded byte-for-byte and checksum-verified by the audit. No game or loader binaries may be bundled.

KelvinSmallRocks and KelvinSmallRockHooks adapt the existing working Long Stick command architecture for native small rocks (476), using the native rock controller and a separate AI type/carry model. KelvinNotebookOrders appends the notebook entry while preserving the Long Stick mod's private runtime order-data identity when present. SmallRockKelvinRules supplies pure identity/routing/allocation and partial-deposit policy. Existing native AI holder interfaces receive the small-rock type and actual remaining capacity; the existing deposit guard clips oversized delivery batches before the normal native deposit path.

AI type entries use native IList.Add on the boxed generated TypeInfo wrapper, followed by a native payload verification. Do not replace this with generated generic List<TypeInfo>.Add: this loader can pass the wrong value payload. All patched native targets are concrete; gathering hooks are installed lazily and rolled back if installation fails. PickUp.OnEnable and PickUp.SetItemInstance register loose items. After world readiness, KelvinSmallRockSource is attached to verified loose pickups; its own Unity callbacks remove/re-register pooled entries. Do not reintroduce detours of PickUp.SpawnInitialize, OnSpawned, OnDisable or OnDestroy: the reported v0.4.0 crash occurs in the SpawnInitialize native-to-managed wrapper, before the managed pickup handler. Signature checks alone do not establish a native detour is safe in this loader.

The compiled crash regression guard can check the corrected DLL and reject the previous v0.4.0 DLL:

    dotnet run --project Source/audit/Audit.csproj -c Release -p:LoaderDir="C:\Games\Sons Of The Forest\_Redloader\net6" -- --pickup-crash-regression "Source/src/bin/Release/net6.0/SkullStorage.dll" "path/to/v0.4.0/SkullStorage.dll"

KelvinSmallRockDiscovery rotates through the Greebles pool, the pool named by PickUp.PickupsPoolId, the world-item list and the two virtual-pickup lists during an active task. It can take one unsorted PickUp-only scene snapshot when Kelvin has no nearby registered source. This includes inactive interaction children. A pass processes at most 32 snapshot entries every quarter-second and waits at least 12 seconds after completing the buffer before the next snapshot. KelvinRockPickup resolves native identities and physical roots. KelvinRockSources queues verified items and binds KelvinRockTarget to each distinct physical rock. Native Vail pickup and drop routines drive item transfers. The gameplay code does not grant items from discovery. The lifecycle marker runs on the physical root so normal trigger sleep does not withdraw the target.

KelvinOwnerTasks caches physical actor/inventory ownership. RegisterOwner ignores inactive actor objects, keeps an existing live owner during background refresh, and the actual RunOrder receiver can explicitly replace that owner. Command-state polling reads only selected physical owners. Source registration and gathering hooks remain separate; no new native detours are introduced for registry discovery.

Crash-guard, stand-in lifecycle/discovery and source tests cannot execute native Unity loading/activation, navigation or actual pickup transfers. Verify save loading/reloading and Kelvin gathering in game. LongStickSpear is optional and is not an assembly reference.

Config registers the KelvinSmallRockSearchMultiplier entry in the regular mod settings UI and persists it through RedLoader. SmallRockSearchRules defines its default 4× multiplier, 1×–20× range and 40m discovery baseline. KelvinSmallRockSearch reads the setting on subsequent searches. Concrete query/actor distance hooks and holder registry search hooks use scoped contexts. They expand search radii once through nested native calls, restore the previous context in Harmony finalizers and require the active Small Rocks actor and resource. GetVeryCloseDistance and movement/interaction distances receive no new hooks. The production native harness covers defaults, boundaries, virtual resources, pickup and holder search paths, isolation, cancellation, nested calls, live changes and exception cleanup.
