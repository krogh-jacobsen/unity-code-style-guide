# Core systems maintenance tools

These sources run in **disposable Unity projects**. This folder ends in `~`, so Unity ignores it even
when the parent folder is copied into `Assets`. The [setup guide](../SetupCoreSystems.md) owns user
installation.

| File | Purpose |
|---|---|
| `AuthorCoreSystems.cs` | One-time recipe that creates the PanelSettings, the CoreServices prefab, the three sample scenes and the build scene list through Editor APIs; also `AddTooltips` and `RepairPanelSettings`, which change existing scenes in place |
| `Tests/Editor/*.cs` | The EditMode suite and the end-to-end smoke test |
| `inventory.json` | Path → GUID for every shipped file and folder |
| `validate_coresystems.py` | Static checks: metadata, GUID table and inventory, namespace, no asmdef, guarded `UnityEditor` use, the review contract in the setup guide |

## Retest a delivery

1. Create a fresh project: `unity projects create <path> --editor-version 6000.7.0f1 --template 3d`.
   Add `"com.unity.test-framework": "1.9.0"` to its manifest through Package Manager.
2. Copy this kit with its metadata to `Assets/CoreSystems` (a different path also checks
   relocation), and the `.cs` files from `Tests/Editor` to `Assets/CoreSystemsTests/Editor`.
3. Put `Scenes/Bootstrap.unity`, `Scenes/MainMenu.unity` and `Scenes/Gameplay.unity` first in the
   build scene list through `EditorBuildSettings.scenes`.
4. Run, with the Editor closed:

   ```sh
   unity test /absolute/Consumer --mode EditMode --output /absolute/core-systems.xml
   ```

   Inspect the XML, including the smoke test's output: 50 pass and the two UI tests are ignored.
5. Run the smoke tests again in a graphical Editor, where PanelRenderer builds UI:

   ```sh
   /path/to/Unity.app/Contents/MacOS/Unity -projectPath /absolute/Consumer -runTests -testPlatform EditMode -testFilter CoreSystemsSmokeTests -testResults /absolute/ui.xml
   ```

   All three tests pass. This opens an Editor window and closes it when the run ends.

## Edit or re-author

For changes to shipped assets, copy them with metadata into a disposable project, edit through Unity
APIs, and copy back only intended changes with the same GUIDs.

`AuthorCoreSystems.Run` is a recipe for a fresh group, not an updater. Seed `Assets/CoreSystems` with
the scripts, `UI/*.uxml`, `UI/*.uss`, `UI/*.tss` and `Audio/CoreSystemsMixer.mixer` with their
metadata, leave the prefab, PanelSettings and scenes absent, copy the script into any `Editor`
folder, and run:

```sh
unity run /absolute/Authoring -- -executeMethod UnityStarter.CoreSystems.Authoring.AuthorCoreSystems.Run
```

A regenerated prefab or scene has new GUIDs: do not replace an existing delivery wholesale.
`AuthorCoreSystems.RepairPanelSettings` fixes scenes authored before the PanelSettings fix in place.

After copying back, regenerate `inventory.json` and the setup guide's GUID table for any new file,
keep existing entries, and run from the repository root:

```sh
python3 CoreSystems/Tools~/validate_coresystems.py
python3 AuditInstructions/Tools/validate_all.py
python3 AgentsInstructions/CodeStyleGuide/Tools~/check_naming.py --target /absolute/Consumer
```

Record checks and limits in [Validation.md](../../Validation.md). No tool here edits Unity YAML or
authors metadata.
