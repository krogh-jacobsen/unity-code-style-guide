> How it works: give this URL to your agent, for example "Install the core systems kit in my Unity
> project from this document". The agent audits your project first and recommends what to install
> and where, changes nothing before you confirm the exact list, then copies the kit with its
> metadata, checks that it compiles and that its tests pass, and reports what it verified. Human
> overview: [readme](README.md).

# Set up the core systems kit (agent instructions)

Install the Core Systems kit, a bootstrap scene with a composition root, a main menu, a pause menu, a
settings manager, a save/load system, an audio system, an input gate and tooltips, into an existing
Unity project. This
document is self-contained. **Last verified: December 2026** (Unity 6000.7.0f1 with URP 17.7.0,
Input System 6.7.0 and Test Framework 1.9.0).

Source (replace `main` with a commit SHA for a repeatable run):
`https://raw.githubusercontent.com/krogh-jacobsen/unity-code-style-guide/main/CoreSystems/`
Every path in the file table below is that base plus the path, and each has a `<path>.meta` beside
it (folders too). The `.mixer`, `.unity`, `.prefab` and `.asset` files are Unity YAML; download them
byte for byte. The license is
`https://raw.githubusercontent.com/krogh-jacobsen/unity-code-style-guide/main/LICENSE`.

## Operating rules

- Copy shipped bytes and metadata unchanged. Never author or edit a `.unity`, `.prefab`, `.mixer`,
  `.asset` or `.meta` file, invent GUIDs, or hand-write Unity YAML. The prefab and scenes reference the
  scripts, mixer and UI by GUID, so a changed GUID breaks them silently.
- The kit is one group: its systems reference each other through `CoreServices`. Install all of it or
  none of it, then delete what the user does not want from the copy, through the Editor.
- The kit has no assembly definition. Its scripts compile into the project's predefined assemblies
  (`Assembly-CSharp` and `Assembly-CSharp-Editor`). If the project uses asmdefs everywhere, that is a
  recommendation to raise, not a change to make silently.
- Resolve a missing prerequisite by asking first. Install a package only after the user agrees, through
  the project's Package Manager workflow, and say which version resolved.
- Importing is not proof. Report what you observed separately from what you could not run
  (**Not verified**).

## Review, recommend, confirm

This document always runs in four stages. Nothing is written to the project until stage 4 ends in an
explicit user confirmation.

1. **Audit.** Read the project and report what already matches this document, what differs, and what
   could not be checked. Read-only.
2. **Recommend.** List every difference as a numbered recommendation: ID, finding, proposed change,
   why it matters, risk (low, medium, high), and a default (do or skip). List items that already
   match as "no change needed". Add recommendations of your own from what you found, including ones
   this document does not mention.
3. **Choose.** The user picks any subset of IDs, "all recommended", or none. Carry over only the
   picked items; unpicked items stay proposals in the report.
4. **Confirm.** Present the exact changes for the picked subset (files, settings, values, commands)
   and obtain explicit user authorization before making them, including saving the report. Give
   each change its undo: a commit checkpoint, a backup copy of a settings file, a log of moves, or
   the trash instead of a permanent delete.
   Confirmation need not contain the literal word "yes": after the concrete scope is presented,
   "implement R1 and R3" can both select and confirm those items. Selection alone ("R1 and R3")
   chooses scope without authorizing implementation. Honor existing authorization for unchanged
   scope without asking again; clarify a delayed reply only when its scope is materially ambiguous.
   Resolve IDs against the presented change list rather than guide defaults. If evidence establishes
   that exact scope was previously presented and authorized but its record is now unavailable,
   retrieve that record before execution; recovered unchanged scope needs no repeat confirmation.
   If concrete changes were never presented, an instruction to implement an ID leaves scope
   unconfirmed: first present the exact changes and obtain confirmation before execution.
   Changed scope needs confirmation for the changed items. In a non-interactive session, or when
   authorization is absent, stop after stage 2 and change nothing.

Steps below that apply, install, or build run only after stage 4, and only for confirmed items. Any
change outside the confirmed list, however small or obviously helpful (an extra `.gitkeep`, a
related setting), is a new recommendation: it returns to stage 3 before it is made. Noting it in a
report is not confirmation.

Here, steps 1 and 2 are the audit and the recommendations; steps 3 to 5 run only for confirmed items.

## 1. Preflight

Identify one Unity project (the user's destination or the current workspace, containing `Assets` and
`ProjectSettings/ProjectVersion.txt`). Record:

- **Editor version**, and whether that Editor is open. The kit targets Unity 6.7; it uses
  `PanelRenderer`, which earlier Editors lack.
- **Render pipeline.** URP must be installed: the graphics settings category applies URP asset
  overrides and does not compile without it. Built-in and HDRP projects are out of scope: stop and
  tell the user.
- **Input System package** installed, with *Active Input Handling* set to *Input System Package (New)*
  or *Both*. The menus read Escape through it.
- **Test Framework** installed, only if the user wants the tests run (step 5).
- **Existing resources:** a `UnityStarter.CoreSystems` namespace, any GUID below already in the
  project, an existing bootstrap or `DontDestroyOnLoad` services object, an existing save, settings,
  tooltip or UI-versus-world input system, the current build scene list, and whether **Enter Play Mode Settings** disable domain reload.
- **Name collisions.** Settings are stored in `PlayerPrefs` under `Graphics_`, `Audio_`, `Camera_` and
  `Tooltips_` keys; saves go to `Application.persistentDataPath/Saves`. Report any existing use.
- The source revision you will use; resolve `main` to a commit when you can.

**Done:** the target, Editor, pipeline, Input System state, existing systems and identities, and
revision are known, any missing prerequisite is a question for the user, and the audit (stage 1) was
reported without writing anything.

## 2. Ask and select

Ask in one batch. Each default is the recommendation for that question; it takes effect only after
stage 4, even when the user says "use defaults".

| Question | Default |
|---|---|
| Destination folder | `Assets/{ProjectName}/CoreSystems/`, or the project's established content root |
| Put Bootstrap, MainMenu and Gameplay in the build scene list? | Yes for a new project; no when the project already has a scene list, so the user decides where Bootstrap goes |
| Start Play Mode from Bootstrap in this Editor? | Yes; the menu item **Core Systems > Start Play Mode From Bootstrap** turns it off |
| Run the tests (step 5)? | EditMode suite and the end-to-end smoke test |
| Which existing systems does the kit replace? | None: report overlaps and let the user plan the migration separately |

Turn the answers into numbered recommendations (stage 2): one for the kit, one for the destination
folder, one for the build scene list, one for the Play Mode start scene, one for the verification
level, and one for each missing prerequisite or overlap. Give each its finding from the audit, why it
matters, risk, and a default. The user may pick any subset (stage 3), then confirms the exact list
(stage 4).

| Path | GUID |
|---|---|
| `Audio` | `b11744af0b5ab45f0bc51ac8d90a321c` |
| `Audio/AudioBus.cs` | `2e82ffdcb042a41dcae9b5247569c752` |
| `Audio/AudioEmitter.cs` | `27e2378ed39a74da3b5efeb168c842bc` |
| `Audio/AudioEvents.cs` | `60c76432cd0d3413085c824b4a0c6c80` |
| `Audio/AudioManager.cs` | `f459f4c38d15f450e8c3076fe7997398` |
| `Audio/CoreSystemsMixer.mixer` | `7c7b1a3c78325434694e21db70ac23d6` |
| `Audio/SoundDefinitionDataSO.cs` | `ea3e2d7e4d51940a28a724cd7e40eeb2` |
| `Audio/VoiceStealing.cs` | `245c76fa90b5244baba16e9a3a26538d` |
| `Bootstrap` | `bf40c020075b346fc987804937855d18` |
| `Bootstrap/CoreBootstrapper.cs` | `bf4293d8bdf8447cd9c142e622aa80f5` |
| `Bootstrap/CoreServices.cs` | `b5a497c2dc55b4fd5a2386b37a6a0272` |
| `Bootstrap/CoreServices.prefab` | `0e06e46d9c15b4ed388e181c9681f915` |
| `Bootstrap/GameplayEntryPoint.cs` | `3c32efa27aad44c88bcb4718ab013ff9` |
| `Bootstrap/ISceneEntryPoint.cs` | `36cdf71511493415fb03919c8f06b47d` |
| `Bootstrap/SceneFlow.cs` | `769d1a94c6715481292346e0e2bdba8a` |
| `Editor` | `3b3fa1b82a4c44f2ca6a6dbcf5d6ca58` |
| `Editor/BootstrapPlayModeStart.cs` | `65ce31e00db9a44a3b877b965e438988` |
| `Events` | `fa87b4d311cbe4ebbbf8ecb7ba58cf2c` |
| `Events/CommittedNotification.cs` | `2abba7069e3d14a6ebd94602d1190635` |
| `Foundation` | `fa863b89eef4b43eda84f2d6ce85f457` |
| `Foundation/ToolkitView.cs` | `361a965608eb34d6385dabe79aee9cb5` |
| `Input` | `555d008d73aa94df7baeae4078d83539` |
| `Input/InputGate.cs` | `1d08114141a9a42fd82d592cdea4d767` |
| `Input/WorldPointerQuery.cs` | `3bd40e4c0b27245cd8a5e185dec36a08` |
| `Menus` | `1abfda90f6a0749e49066f5781939721` |
| `Menus/IMainMenuPanel.cs` | `7a98af3606afb425e9df8cacf5b6ea15` |
| `Menus/MainMenuController.cs` | `677c016224bc64175b211181e168ad4d` |
| `Menus/MainMenuView.cs` | `422298081b84446ad897b5478e67f3b5` |
| `Menus/MenuInput.cs` | `9b42cefdb4de347bc8e3dbb5d6216db1` |
| `Menus/MenuTemplates.cs` | `87b33180055ab491395ef7df07a9ee01` |
| `Menus/PauseMenuController.cs` | `ca97877a77f214d27a4cbfe687cd286b` |
| `SaveLoad` | `bf310ee91226e42818212ed52e521c53` |
| `SaveLoad/FileSaveGameCatalog.cs` | `156280d73f7e14028a6fd5b8766ef6d3` |
| `SaveLoad/ISaveGameCatalog.cs` | `1323de40987b441528febb328b1ad382` |
| `SaveLoad/ISaveable.cs` | `ac4038d0f2e6247259c1e2aee5e30ba8` |
| `SaveLoad/InMemorySaveGameCatalog.cs` | `16405aaef5f6a489585826952bd64188` |
| `SaveLoad/LoadGameView.cs` | `e45112f6a0a8f444a9c107fde779425e` |
| `SaveLoad/SampleSavesDataSO.cs` | `ae458399b416944d992b28391f792a66` |
| `SaveLoad/SaveGameView.cs` | `36a1a9738a6f54561976121cd3450905` |
| `SaveLoad/SaveRegistry.cs` | `b94e02be261524f95b468e9ba35f72ed` |
| `SaveLoad/SaveScreens.cs` | `f589b41f6dddd4141be0cafaa1e9f42b` |
| `SaveLoad/SaveSlotSummary.cs` | `02a0d114e218942318dbbaf50c6dc10c` |
| `SaveLoad/SaveSlotText.cs` | `c650d45bd31844a40b9c5ab190820df6` |
| `SaveLoad/SaveableTransform.cs` | `1e8f17ba35e184d1587910251d9cce7c` |
| `Scenes` | `88f76c52509ba4997b725be0a55e4e39` |
| `Scenes/Bootstrap.unity` | `cef054efefc204f308a380cd5d385de8` |
| `Scenes/Gameplay.unity` | `066bf043ac5144680a50bc9a50a0daad` |
| `Scenes/MainMenu.unity` | `920eec18c415b444790d264546079aeb` |
| `Settings` | `d5dbc5cb4fb354374a490f89f7a9299f` |
| `Settings/AudioSettingsController.cs` | `05bd3bf4a23434491981153bdaa1590c` |
| `Settings/CameraSettingsController.cs` | `6c5efd1654dcc481d91056aeea79cca6` |
| `Settings/GraphicsEnums.cs` | `1bcecdff8c0064ece833417cc83af505` |
| `Settings/GraphicsSettingsController.cs` | `cf3fbc853d25e43aeb826a28f1b757d9` |
| `Settings/ICameraProjectionTarget.cs` | `be530318be1de4a68b6d90f207406c13` |
| `Settings/ISettingsStore.cs` | `6e1cd2ba49f0e4d9b80382e4f57b3df6` |
| `Settings/ITooltipPreferences.cs` | `b130fbf3fa0274c4f818757c5c6aafd9` |
| `Settings/MemorySettingsStore.cs` | `deee018e9edc6415696751de3d64788c` |
| `Settings/PlayerPrefsSettingsStore.cs` | `199aeab2a6a7b447f865027c9037e285` |
| `Settings/ResolutionChoice.cs` | `3a95f47b834554bcca5282d6f1701586` |
| `Settings/RuntimeUrpOverride.cs` | `4aea3871ae1cd41abaea7d41dae715af` |
| `Settings/SettingsControllerBase.cs` | `8c3789931b2ea46529e186639a05d979` |
| `Settings/SettingsManager.cs` | `37c962e2eba464919bdb860b88bbdd46` |
| `Settings/SettingsView.cs` | `105c866367d5145f7aa975d326b219ce` |
| `Settings/TooltipSettingsController.cs` | `e33ba2ce308504b8896c6adb61ba8132` |
| `Settings/UnityCameraProjectionTarget.cs` | `cfb1f7d39406049b3b3709324d8a171e` |
| `Tooltips` | `2b601d492166044118283022aa0b05c0` |
| `Tooltips/IWorldTooltipAdapter.cs` | `cdcdae34f98d44befa60b9757cf210ab` |
| `Tooltips/TooltipBinding.cs` | `4ba1d13d59b48437182be11b4d417d32` |
| `Tooltips/TooltipContent.cs` | `7f7e2655c1ea546adaf4a01b206c7c4e` |
| `Tooltips/TooltipController.cs` | `df3ffa46a3bfd4f9eb4dd65380fc9c82` |
| `Tooltips/TooltipLayer.cs` | `b45a09e2856f9419e839b44ded001d91` |
| `Tooltips/TooltipSession.cs` | `cbe21cdd2012b4a6a920f9765e4d86bd` |
| `Tooltips/TooltipView.cs` | `39eea6530b3d149379a7cb22b8228fa5` |
| `Tooltips/WorldTooltipSource.cs` | `53a3376aa2d8a400cbb1bd178564a2d7` |
| `UI` | `5d45e4ac6009c4aed8d3312362732a95` |
| `UI/CoreSystems.uss` | `b32d4898b5d564bf58aaa160c71e3ec1` |
| `UI/CoreSystemsPanelSettings.asset` | `65d21662653d94680909e055cd60f55b` |
| `UI/CoreSystemsTheme.tss` | `cb1d7ce752d0d4c5c97ffcb32699ae8f` |
| `UI/LoadGame.uxml` | `e9f591564006d4e7eadddf0c787e399c` |
| `UI/MainMenu.uxml` | `6fc05c906c3af4032b9b07bddbf97f88` |
| `UI/PauseMenu.uxml` | `c5fe969a9bfbc40b5bd54d6459cf91b5` |
| `UI/SaveGame.uxml` | `fc40ac358891d49409f9121a47c26297` |
| `UI/Settings.uxml` | `dc54563a53f8a4fa6bb07542a2f58e22` |

**Done:** the recommendations were shown, the user picked from them, and the destination, scene list
choice and verification level were confirmed before any file was written.

## 3. Install

Only after stage 4. Stage first, then check, then copy.

1. **Stage.** Download every file in the table plus each `.meta`, and the license, into a temporary
   folder outside the target's `Assets`. Reject HTML or error responses and any half pair.
2. **Verify.** Each `.meta` must contain the `guid:` from the table. Stop on a mismatch.
3. **Preflight destinations.** Reject path traversal, symlinks and case-only collisions, and check each
   GUID against the project's existing assets.

   | Destination state | Action |
   |---|---|
   | Absent and the GUID unused | New: install |
   | Same bytes and GUID at the path | Already installed: leave it |
   | Different content or GUID, a half pair, or the GUID elsewhere | Conflict: report both and resolve before copying. Never overwrite a project's own script or asset |

4. **Copy.** With the target's Editor closed, create only the missing destination folders (Unity
   generates their metadata) and copy the staged files with their `.meta` intact. With the Editor open,
   use an approved route that keeps each file and `.meta` together, or ask the user to close it.
5. **License.** Place the MIT license in the project's existing third-party notices location outside
   `Assets`, or at `ThirdPartyNotices/UnityCodeStyleGuide-LICENSE.txt`. Reuse an identical notice.
6. **Import and read back.** Let Unity import and compile, then confirm each installed file's bytes and
   GUID, and read the console for new errors, warnings, and missing script or reference messages. A
   repeat run must plan no copies.

**Done:** every file is installed or already present, the license is placed, the project compiles with
no new diagnostics, and a repeat run does nothing.

## 4. Wire

Only the confirmed items.

- **Build scene list.** Through `EditorBuildSettings.scenes` (or the project's build profile), make
  `Scenes/Bootstrap.unity` the first enabled scene and add `Scenes/MainMenu.unity` and
  `Scenes/Gameplay.unity`. `SceneFlow` loads scenes by name, so they must be in the list. Keep the
  user's other scenes in their order after Bootstrap.
- **Play Mode start scene.** `BootstrapPlayModeStart` sets `EditorSceneManager.playModeStartScene` to
  the first enabled build scene on load. If the user declined, turn it off through the menu item; the
  choice is stored per user in `EditorPrefs`.

Change no Graphics, Quality, Player or input setting.

**Done:** the scene list and start-scene choice match the confirmed items, or they were not selected.

## 5. Verify

1. **Compile.** The import in step 3 compiled cleanly.
2. **Tests,** at the confirmed level. Copy the `.cs` files from
   `Tools~/Tests/Editor/` (download them like the kit; they have no `.meta`) into
   `Assets/CoreSystemsTests/Editor/` and let Unity import them. With no asmdef they join
   `Assembly-CSharp-Editor`, which references NUnit once Test Framework is installed. Run, with the
   Editor closed:

   ```sh
   unity test /absolute/Project --mode EditMode --filter UnityStarter.CoreSystems.Tests --output /absolute/core-systems.xml
   ```

   Expect 50 passing and 2 ignored. `CoreSystemsSmokeTests` enters Play Mode from Bootstrap, opens
   the main menu, starts a new game, saves, moves a cube, loads, checks the cube is restored, and
   deletes its save. It needs the three scenes in the build list; without step 4's scene list, run
   the suite with `--filter` on the other fixtures and report the smoke tests as **Not verified**.
   `Menus_ReceiveTheirUITrees` and `Gameplay_PauseAndTooltips_BindToTheirPanels` are ignored in batch
   mode, because PanelRenderer builds UI only while rendering runs. When a graphical session is available, run it with the Editor binary and
   `-runTests -testPlatform EditMode -testFilter CoreSystemsSmokeTests` without `-batchmode`;
   otherwise report the menu UI as **Not verified**.
3. **Remove the tests** afterwards unless the user wants to keep them, through the Editor.
4. **Interactive pass,** only if a graphical Editor is available: press Play in any scene, check the
   menu, Settings tabs, Escape for pause, Save, Load and the return to the main menu. Otherwise report
   it as **Not verified**.

**Done:** compile and tests ran at the confirmed level, or the unperformed check is stated.

## 6. Report

| Item | Status | Detail |
|---|---|---|
| Source URL and revision | | |
| Prerequisites | Met / Question raised | Editor, URP, Input System and handling, Test Framework |
| Kit files | Installed / Already installed / Conflict | Destination and GUIDs |
| License | Placed / Already present | Location |
| Repeat run | Nothing to do / Work found | |
| Compile | Verified / Not verified | Console result |
| Build scene list and start scene | Changed / Not selected | Final order |
| Tests | Passed / Failed / Not selected | Counts, report path |
| Overlaps with existing systems | Reported | What the kit duplicates |
| Unpicked recommendations | Proposal | IDs, with the reason each was skipped |

Put conflicts, missing prerequisites, overlaps, unanswered choices and unpicked recommendations in a
"Needs your decision" block at the top. End with the next step for the user: open the
[readme](README.md) section on adapting the kit, and press Play.

## Known limits

Say these when relevant instead of working around them.

- Saves carry no migrations. A save written under another `m_saveFormatVersion` is listed and marked
  older, but does not load. Each `ISaveable` gets its own version number for small changes.
- There is no autosave rotation, cloud save, save encryption or compression.
- The camera setting drives `ICameraProjectionTarget`; the kit ships a plain `Camera` adapter and no
  camera rig.
- The input gate treats a pickable direct child of a registered panel root as blocking. A project
  whose full-screen layout containers are pickable sees all world input blocked until they use
  `picking-mode="Ignore"`. Report this when the project's UXML has such containers.
- Tooltip Escape handling is available through `TooltipSession.HandleKey`, but the pause menu reads
  Escape on its own, so one press both dismisses a visible tooltip and closes the menu.
- No key rebinding, localization, or gamepad navigation pass. UI Toolkit's default focus navigation
  is all there is.
- The UI is neutral and meant to be restyled; the views depend on element names and a few class
  names, listed in the readme.
