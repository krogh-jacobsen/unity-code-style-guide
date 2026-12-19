> How it works: give the URL of [SetupCoreSystems.md](SetupCoreSystems.md) to your agent and it will
> audit your project, recommend where the kit goes and what it overlaps, and, once you confirm, copy it
> into your project, check it compiles and its tests pass, and report what it verified.

# Core systems

The boilerplate most games rewrite at the start: a **bootstrap scene**, a **main menu** and **pause
menu**, a **settings manager**, a **save/load system** and an **audio system**, wired together and
working from the first Play. It is a starting point you copy and own, not a package you update.

| I want to… | Give your agent |
|---|---|
| Install the kit | [SetupCoreSystems.md](SetupCoreSystems.md) |

Example prompts:

- *"Install the core systems kit in my Unity project from this document."*
- *"Install the core systems kit but leave my build scene list alone."*
- *"Audit my project against the core systems kit and tell me what it would replace."* Stops after
  the recommendations.

## What is included

| System | You get | Main types |
|---|---|---|
| **Bootstrap** | A Bootstrap scene with one `DontDestroyOnLoad` CoreServices object that starts audio, then settings, then the save catalog, and hands them to each scene. Play from any scene: an Editor hook starts in Bootstrap and then reopens the scene you were editing | `CoreBootstrapper`, `CoreServices`, `ISceneEntryPoint`, `SceneFlow` |
| **Menus** | Main menu with Continue, New game, Load, Settings and Quit, a loading screen, and an Escape pause menu with Save, Load, Settings and Main menu | `MainMenuController`, `PauseMenuController`, `MenuInput` |
| **Settings** | Four tabs, each optional: graphics (window mode, resolution, quality, URP overrides), audio (five buses, mute, mute when unfocused), camera projection and tooltips. Values persist through a swappable store | `SettingsManager`, `SettingsControllerBase`, `ISettingsStore`, `SettingsView` |
| **Save/load** | A file catalog with atomic writes, rename, duplicate and delete, damaged and older-format detection, and load and save screens with search, sort and snapshots. Game state is gathered from components that implement one interface | `FileSaveGameCatalog`, `ISaveable`, `SaveRegistry`, `LoadGameView`, `SaveGameView` |
| **Audio** | A mixer with Master, Music, SFX, Ambience and Voice buses, a pooled one-shot player with priority-based voice stealing, sound definitions, and an emitter component | `AudioManager`, `SoundDefinitionDataSO`, `AudioEmitter`, `AudioEvents` |

Three sample scenes connect them: **Bootstrap**, **MainMenu**, and **Gameplay** (a cube whose
position is saved, a pause menu and a camera). UI is UI Toolkit with one neutral stylesheet.

## Requirements

- **Unity 6.7.** Authored and tested on 6000.7.0f1. The menus use `PanelRenderer`, new in 6.7.
- **URP** installed. The graphics settings apply URP asset overrides.
- **Input System package**, with *Active Input Handling* set to *Input System Package (New)* or
  *Both*.
- **Test Framework**, only to run the tests.

There is no assembly definition: the scripts compile into `Assembly-CSharp`, and the Editor hook into
`Assembly-CSharp-Editor`. Add your own asmdef if your project uses them; the runtime code references
only Unity modules, URP and the Input System.

## How it fits together

```text
Bootstrap scene (build index 0)
└─ CoreServices object, kept across scenes
   ├─ AudioManager ─────────┐
   ├─ SettingsManager ──────┤   built in this order by CoreBootstrapper,
   ├─ FileSaveGameCatalog ──┤   then handed to every scene as CoreServices
   └─ SceneFlow ────────────┘
        │ loads scenes by name and carries a save payload to the next scene
        ▼
MainMenu / Gameplay scenes
└─ root components implementing ISceneEntryPoint receive Initialize(CoreServices)
```

- **Services are pushed, never looked up.** When a scene loads, `CoreBootstrapper` calls
  `Initialize(services)` on every root component that implements `ISceneEntryPoint`. There is no
  singleton accessor or service locator, so a scene states its dependencies in one method and tests
  can pass fakes.
- **`SceneFlow` owns every scene change.** Menus call `StartNewGame`, `LoadSavedGame` or
  `ReturnToMainMenu`; the loading screen listens to its progress events.
- **Gameplay scenes own their saveable state.** `GameplayEntryPoint` registers every `ISaveable` in
  its scene with a `SaveRegistry`, and restores a pending save before the first frame.

## Adapting it

**Save something new.** Implement `ISaveable` on a component in a gameplay scene:

```csharp
public sealed class Wallet : MonoBehaviour, ISaveable
{
    [SerializeField] private int m_gold;

    public string SaveKey => "wallet";
    public int SaveVersion => 1;

    public string CaptureState() => m_gold.ToString(CultureInfo.InvariantCulture);

    public void RestoreState(string state, int version)
    {
        m_gold = int.Parse(state, CultureInfo.InvariantCulture);
    }
}
```

The key must be unique and must not change between versions. A save without your section leaves
your component as it was, and a section nobody claims is skipped; both are reported in
`GameplayEntryPoint.LastRestore`. For state that is not a component, register an object with
`CoreServices.ActiveSaveRegistry` yourself. `SaveableTransform` is a ready-made example.

**Add a settings category.** Derive from `SettingsControllerBase`, give it a `Category` (the key
prefix), and implement `LoadSettings` and `ResetToDefaults` with the protected `GetFloat`/`SetFloat`
helpers. Add a field and tab for it in `SettingsManager` and `SettingsView`. Tests can call
`UseStore(new MemorySettingsStore())` instead of touching `PlayerPrefs`.

**Rename the scenes.** Change the names on `SceneFlow` in the CoreServices prefab, and keep Bootstrap
first in the build list.

**Restyle the UI.** Edit `UI/CoreSystems.uss`; the colour tokens are at the top. The views find
elements by name, so keep the `name` attributes when you rewrite UXML. A missing button throws on
open, naming the element, rather than leaving a dead control. Optional elements (Continue, the
background slides, the save error band) can be deleted.

## What is deliberately left out

- **Save migrations.** A save from another format version is listed as older and does not load. Bump
  an `ISaveable`'s `SaveVersion` and branch in `RestoreState` for small changes instead.
- **Autosave, cloud saves, encryption.** The catalog is local files only.
- **A camera rig and a tooltip system.** The camera and tooltip settings drive two small interfaces;
  bring your own implementation or use the included `UnityCameraProjectionTarget`.
- **Key rebinding, localization, gamepad navigation polish.**

## Pressure-tested, December 2026

A fresh URP project on Unity 6000.7.0f1 (URP 17.7.0, Input System 6.7.0, Test Framework 1.9.0)
received only these files. Unity compiled them with no errors, the authoring script built the prefab
and scenes, and **all 34 tests passed**:

- **32 EditMode tests:** voice stealing, the save registry, the file catalog (overwrite, rename,
  duplicate, delete, damaged and older-format saves, a failed write keeping the previous save), the
  in-memory catalog, save-time text, settings persistence and ToolkitView cleanup.
- **An end-to-end smoke test** from Bootstrap through the main menu, a new game, save, load and the
  return to the menu. It drives `SceneFlow` and the save catalog, so it runs in batch mode.
- **A menu UI test** that checks the main and pause menus receive their UI. PanelRenderer builds UI
  only while rendering runs, so this test is ignored in batch mode and passes in a graphical Editor.

The tests found three bugs, all fixed:

- Pressing Play in the Bootstrap scene itself reloaded Bootstrap instead of opening the menu.
- The sample scenes were saved without their PanelSettings, so no menu appeared. The authoring
  script lost the reference when it opened the next scene.
- Binding the pause menu's buttons recursed until the stack overflowed.

The runtime scripts have 0 naming-rule findings under the kit's `.editorconfig`.

Not tested: a hands-on pass through the menus, a player build, Windows, and Editors other than
6000.7.0f1.

For maintainers, [Tools~/README.md](Tools~/README.md) explains how to rebuild and retest the kit.
