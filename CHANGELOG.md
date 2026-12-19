# Change log

## 2026-12-19 — Reusable simulation contracts

- The Unity project rules describe clock, units, lifecycle and presentation contracts for reusable simulations, and distinguish simulation tests from integrated presentation checks.

## 2026-12-18 — Core systems: input gate and tooltips

- `InputGate`, in `CoreServices.Input`, answers whether input belongs to the UI or the world: UI under the mouse, pointer capture, text focus, an open modal or a camera gesture. Panels and modals register as elements, so several panels can be gated at once. The pause menu registers its overlay as a modal.
- Tooltips for UI and world objects: `TooltipLayer` runs a session on a panel, UI help comes from the UXML `tooltip` attribute or a `TooltipBinding`, and world help comes from `WorldTooltipSource` or a custom `IWorldTooltipAdapter`. The dwell delay and on/off switch come from the existing tooltip settings. The sample menus have button tooltips, and the cube has a world tooltip.
- `CommittedNotification` raises settings-changed and scene-load events, so a failing listener is logged without skipping the others.
- 18 new tests, including a graphical-only test that pausing blocks world input and the tooltip card is live.

## 2026-12-18 — Core systems kit

- New top-level [`CoreSystems/`](CoreSystems/README.md) folder: a drop-in source kit with a bootstrap scene and composition root, main and pause menus, a settings manager (graphics, audio, camera, tooltips), a save/load system and an audio system, plus three sample scenes and a neutral UI Toolkit theme.
- Saves are gathered from components that implement `ISaveable` and are restored through a `SaveRegistry`, which reports unknown and missing sections. Files are written atomically, and damaged or older-format saves are listed but not loaded.
- Services reach scenes through `ISceneEntryPoint.Initialize(CoreServices)`, with no singleton accessor. An Editor hook starts Play Mode in Bootstrap and then reopens the scene being edited.
- No assembly definition, by the owner's decision: the scripts compile into the predefined assemblies.
- `SetupCoreSystems.md` is the agent install guide, with the review contract and a GUID table for all 69 files and folders. `Tools~` holds the authoring recipe, 33 tests and `validate_coresystems.py`. `installation.json` snapshots the new folder.

## 2026-11-23 — Player compile check, Unity analyzers, and a ratchet starter set

- SetupEnforcement.md has a new step 5: a copyable EditMode test that compiles the player scripts for the active build target with `PlayerBuildInterface.CompilePlayerScripts` and fails with the file and line of each error. It catches runtime code that uses `UnityEditor` and compiles only in the Editor, in about 2 seconds.
- The analyzer step, now step 6, is rewritten from a run in Unity:
  - Get the DLL from the NuGet package.
  - Put it in the Core assembly's folder, so it covers Core and every assembly that references it while vendor code stays out.
  - Mark it through the Plugin Inspector and the `RoslynAnalyzer` label.
  - Raise UNT0007, UNT0008 and UNT0029 (`??`, `?.` and `is null` on Unity objects) to errors in `Assets/Default.ruleset`. They default below warning, so nothing shows without a ruleset.
  - `.editorconfig` severity had no effect, because Unity did not pass the file to the compiler. The previous text recommended it.
- The banned-API ratchet gains three runtime-only starter rules: `gameobject-find`, `legacy-input`, and `string-message` (string-based `SendMessage`, skipping static calls on a type name). `Camera.main` is deliberately excluded, because Unity has cached it since 2020.2.
- The Tooling doc's "Keep it honest" list adds a lightweight check on new rules: record the prompt that failed, re-run it once after the change, and reword, enforce or delete rules that do not help.
- The starter `AGENTS.md` "Player compile check" row names the new test, and a short "How to work with me" section gives example communication preferences to adapt or delete. UnityRules.md links the null-check and Editor-only rules to their checks.

## 2026-11-23 — Silent-bug rules in both AGENTS.md files, review and context tooling

- Both `AGENTS.md` files gain the same section. The root file's section replaces its general cleanup and async bullet, and its On-demand table now routes C# authoring to UnityRules.md as well as the style policy. It also says not to search generated folders.
- The starter `AGENTS.md` gains "Unity bugs the compiler won't catch": destroyed-object null checks, subscription cleanup, static resets, ScriptableObject runtime state, Editor-only code, development code out of players, async lifetime, and asset handle release. These compile, often pass in the Editor, and fail later, so they are always loaded rather than one link away. It also gains four feedback rows in "This project decides" (compile check, player compile check, console, visual check), a rule to wait for compilation before testing, and a rule to skip `Library/`, `Temp/`, `Logs/`, `obj/` and `UserSettings/`. It is now 93 lines.
- UnityRules.md has one owner per rule: the 12 rules now in the starter `AGENTS.md` are replaced by an index of their detail links. Ten general clean-code rules move to a closing "If your model needs it" section, kept as a learning reference. All 16 `[opinion]` markers stay. The opening describes the kit's stance rather than "my" philosophy.
- Every `AgentsInstructions` document works when only that folder is copied. In UnityRules.md, links to the root `AGENTS.md` point at the starter. All 44 links that left the folder (UnityRules.md, the style guide, the tech stack, the EditorConfig and folder readmes) are now GitHub URLs, matching how the `AuditInstructions` documents are handed to an agent.
- The Tooling doc gains three copy-paste examples:
  - A path-scoped rule that points the agent at UnityRules.md whenever it reads or edits C#, for Claude Code and GitHub Copilot.
  - A review subagent that applies the rules after a change and groups findings as silent bugs, design rules, then labelled preferences.
  - `Read` deny rules that keep `Library/`, `Temp/`, `Logs/`, `obj/` and `UserSettings/` out of file tools, with their documented limits.

## 2026-11-23 — Code enforcement tests that work on any project

A read-only run of `SetupEnforcement.md` against a real layered project showed the copyable tests assumed the example's names. Fixes:

- The ratchet resolves `s_firstPartyRoots` from the project root and fails with "set s_firstPartyRoots" when a root does not exist, instead of throwing. Baseline paths stay project-relative.
- Each ratchet rule has an `AppliesTo` path filter. Runtime-only rules (the lambda subscription example) skip `Tests/` and `Editor/` code, and a folder filter enforces a rule inside one assembly, such as "Buildings never references Npcs".
- The boundary test also fails when a `Forbidden` pattern matches no assembly, and reports all rule problems together. The engine-free list starts empty and the test reports Ignored until one is declared, because many real Core assemblies hold engine infrastructure.
- The audit looks for vendor code beyond folder names (no asmdef, so it lands in `Assembly-CSharp`; misspelled folders; vendor tools with their own asmdefs) and lists build scenes that use development code, with a migration note before gating it. Project-stated rules take precedence over the examples. The doc names `AssembliesType.Editor` for Editor-assembly rules, and "Last verified" names the Unity and Test Framework versions.

## 2026-11-20 — Code enforcement, assembly layering, and release corrections from real projects

- New `AuditInstructions/CodeEnforcement/`: `SetupEnforcement.md` (audit-first) declares assembly layers (engine-free core, contracts, features, presentation, composition, plus adapters for vendor code and a development-only assembly) and adds two copyable EditMode tests. The assembly boundary test reads Unity's compiled assembly graph against declared rules and fails when a rule matches no assembly. The banned-API ratchet keeps a baseline of today's violations: new ones fail, and so do entries whose violation is fixed, so the baseline only shrinks. An optional step adds Roslyn analyzers through the `RoslynAnalyzer` label with per-assembly severity. Routed from the root AGENTS.md, the topic index and the root README.
- UnityRules.md: the Bootstrap Scene rule now accepts a service locator inside the composition root when registrations are scene-scoped and reset; Kill Singletons accepts a static event bus that resets; Assembly Definitions adds engine-free core and vendor-via-adapter; new unmarked rules Development Code Stays Out of Players and Logging; Zero Warnings links to analyzer severity.
- Audits rank architecture findings by harm: the scenes and design-patterns lenses recommend a bootstrap scene when a project has no composition root, and keep a working locator, static bus or single-scene loading while checking its safety. The assembly lens gains Development-only code and Vendor reach rows and a `noEngineReferences` note.
- Release readiness gains Crash reporting (Unity 6.2+ built-in Diagnostics), Addressables content state, and Development-only code absent rows. Project Auditor guidance now says it is built in to current Unity 6 Editors; project settings gain a stack-trace logging option.
- Basis: patterns found in the author's Unity projects (standards and boundary tests, layered assemblies, colocated test asmrefs; lab code and direct vendor references as anti-patterns) and official Unity pages checked on 2026-11-20.

## 2026-11-19 — Starter AGENTS.md, agent tooling, and rules from real projects

- `AgentsInstructions/AGENTS.md` was an empty file. It is now a 67-line standalone starter: a "This project decides" table (version, pipeline, input, UI, async, domain reload, protected folders, test command), Unity safety, verification, working rules, a routing table and a precedence order. It links only inside `AgentsInstructions/`, so it works without the audit kit; the root `AGENTS.md` stays the full-kit version. The folder README now lists what is in the folder and how to adopt the starter, including a `CLAUDE.md` that imports it.
- UnityRules.md gains four one-line rules, each linking to detail: Reload-Safe Static State, Vendor and Protected Code, Fix at the Owning Source, Verification Honesty. They are unmarked because they prevent known bugs rather than express taste.
- UnityTechStack.md says the baseline column is a starting point and the project's recorded choice overrides generic UI Toolkit, Awaitable and reload examples. The reload row is an explicit per-project choice.
- New `AgentsInstructions/Tooling/README.md`: a `PreToolUse` hook that blocks hand edits to Unity YAML and `.meta` files, a test-runner subagent with an authorization table and a literal `Deferred:` reply, and nested or path-scoped instructions. All are copy-paste examples; nothing is installed.
- Two `AGENTS.md` files, on purpose. The root file is retitled "this repository and the full kit" and opens with a note saying it is the full-kit version (instructions for this repo, and the file the install workflow merges), that a project uses one of the two, and that the note and the maintenance section are left out when merging. The root README gains a "Which AGENTS.md to use" comparison, a new install row and a new "Where to start" row; the AgentsInstructions README explains the same split. The root file's rules are unchanged: the validators, installer and five docs depend on its anchors and contract section.
- Basis: 2026 guidance from Anthropic, agents.md, Codex, Copilot and Cursor (short files, no discoverable content, hooks for rules without exceptions, progressive disclosure) and a read of the instruction files across the author's own Unity projects.

## 2026-11-18 — Updating an adapted copy with no installation record

- UpdateKit.md has a new read-only step 2 for kit material copied without a recorded source revision: match files by name across upstream history, bound the search by the date the copy arrived, score each upstream commit by line similarity, and take the best as a reconstructed baseline. Each file is classified near-pristine, adapted, or local fork (thresholds 0.95 and 0.60, reported with the scores).
- Forks get proposals only. The workflow recommends an overlay (a pinned unmodified snapshot plus a short local overrides file referenced from `AGENTS.md`) and writing `UnityStarterKit-installation.json` with `baseline_method` and `local_forks`. The apply table has a matching overlay row; later steps are renumbered.
- The KitMaintenance README explains why a copy can look rewritten against today's upstream while being an old untouched snapshot.

## 2026-11-18 — Naming check for a real project

- `check_naming.py --target <project> [--editorconfig <file>]` counts IDE1006 naming violations in a Unity project's owned C# per rule, split into runtime, Editor, and test code, with the folders where most of them are. It reads the project only: the Unity CLI exposes compile errors but not IDE analyzers, so the script copies the owned files under the chosen `.editorconfig` into a temporary SDK project and runs `dotnet format style --verify-no-changes`. Vendor folders are excluded by a configurable list.
- Without arguments the script still runs its fixture self-test, now also checking that each diagnostic maps to the right rule. The style guide, CodeStyleGuide README, and EditorConfig README describe the new mode.

## 2026-11-18 — Style guide usable as a review check

- UnityStyleGuide.md opens with a Checkable rules table: 34 rows (14 naming, 6 formatting, 14 class organization), each restating an existing rule with a grep, candidate-grep, or read check and a scope note. A tested PCRE pattern block sits under the table. The table says the project's own standard sets severity, that a kit-only rule is a conflict rather than drift, and that runtime and Editor/tooling code are counted separately.
- The `Camera.main` rule in Update() is now measured guidance: Unity serves it from an internal cache at about `GetComponent` cost, so caching it is optional. `GetComponent` and `Find*` stay forbidden per frame.
- The style guide and CodeStyleGuide README state that `check_naming.py` validates the kit's own rules against its fixtures and does not yet scan a target project; a `--target` mode is a planned follow-up.

## 2026-11-18 — World and tooling lens wording from a real project

- Terrain: new Authored-asset isolation row (runtime edits on a private `TerrainData` copy, restore rebinds renderer and collider and destroys the copy); tile and stream rows are marked Not applicable for single-terrain scenes.
- Navigation: new Custom graph search row (failure result handled, bounded cost, invalidation on graph edits); Route lifetime now covers a runtime bake source (terrain, colliders) changing without a surface rebuild.
- Testing: new Test inclusion without asmdefs row (Editor-folder placement, no NUnit in runtime code, probes guarded by a define absent from Release variants); policy-excluded categories are recorded as "Not run (policy)"; a bounded settle followed by a state assertion is valid; `[Explicit]` probes with throwing helpers are not assertion-free; `InternalsVisibleTo("Assembly-CSharp-Editor")` noted as the alternative to heavy private reflection.
- Assemblies: the test-inclusion row covers asmdef projects and points no-asmdef projects to Testing; the define caveat adds `UNITY_INCLUDE_INSTRUMENTATION` for probe code.
- Editor tooling (Tool authoring): a tool that refuses dirty scenes and Play Mode and saves before returning may rely on version control instead of Undo.
- Assets and memory: new Unused content row requiring both a GUID search and a path-string search before calling an asset unreferenced.

## 2026-11-18 — Deterministic lens detection

- New `AuditInstructions/ProjectAuditGuides/Tools~/detect_lenses.py` drafts the project-review lens menu read-only: raw and first-party counts, a Recommended/Optional/Not detected label with its reason, evidence per signal, and representative paths, as Markdown and JSON. Evidence comes from the Unity CLI first (`unity projects info`, `unity projects verify`, and `unity command find_assets` when the project's Editor is connected), then file listing, YAML class IDs, and C# text search for the signals no command exposes.
- Vendor, sample, and generated folders are excluded by a configurable list. A missing asmdef is never a signal; a documented predefined-assemblies policy makes Assemblies Optional, and `--optional LENS=REASON` records other documented decisions. Physics treats pointer-picking raycasts and undriven bodies as weak.
- `ProjectReview.md` step 1 says to run the script when it is available. The folder validator runs its self-test on a synthetic project.

## 2026-11-18 — UI, input, audio and camera lens wording from a real project

- UI Toolkit: a PanelRenderer reload row (callback registered and unregistered with its owner, cached elements and views rebuilt when the reload version or root changes); the controller/`ClickEvent` case now applies only where controller or keyboard navigation is a supported input.
- Input System: a pick-based arbitration row (`ScreenToPanel` conversion, pointer capture, text-field focus, hidden elements not pickable) and a declared-but-unused actions/maps row; rebinding rows open with "Where rebinding is a feature"; mixed asset and code-built bindings are a proposal.
- Audio: the pause/completion row covers `isPlaying`-based idle/completion checks under `AudioListener.pause`, to verify on the installed Editor.
- Cameras: an inert `CinemachineBrain` with no Cinemachine cameras beside a custom rig is an incidental unused component, not a camera-selection finding; the stale Cinemachine 3.1.7 reference now points at the installed package (6.7.0 on Unity 6.7).

## 2026-11-18 — Runtime lens wording from a real project

- Performance: rows separate the static trigger a code-only run can judge from the measured one; measured rows without a documented budget follow the evidence standard. New rows for per-entity callbacks at scale and time-sliced loops; rendering is Not applicable when visual work is out of scope; `[Conditional]` call sites drop argument evaluation.
- Scenes and lifecycle: enable lifetime pairs each subscription with the owner's teardown path (cleanup lists included); session reset gains a static comparison against the reset body. New rows for re-registration load order, scene handoff tickets, and `Task.Run` workers. Destroyed-object findings need engine-side access through the detached reference.
- Design: dependency direction reads namespaces, then serialized GUIDs, then asmdefs; README links are not dependencies. Valid state defers to a binding encapsulation rule; useful abstractions adds the minimum-consumer converse; command checks exercise rollback.
- Persistence: refuse-other-versions policies check equality, an intact file, and accurate newer/older labels. `File.Replace` and header-last commits count as safe writes; loud asset-name keys are proposals. New row for saves shared across branches, worktrees, and builds.

## 2026-11-18 — Project review: Unity CLI first, and real-project adoption

- ProjectReview.md has a new **Evidence sources: Unity CLI first** ladder. It runs discovery (`unity commands`, `unity command`), then offline checks (`unity projects verify/info/size`, `unity docs`), then Editor-backed checks (`unity command`, `unity projects audit`), then tests and builds, with greps last. A Not verified result names the missing rung. The integrity pass now uses `unity projects verify --check …`, with the greps kept as the fallback.
- The router now reads the project's existing review or decision log, so findings it already tracks are labelled Already tracked and options the owner rejected are not proposed again. It also reports drift in vendored lens copies, and reads a target revision with `git show`/`git grep <rev>` when parallel sessions hold uncommitted edits.
- Base checks: the project's own standard sets severity, and a kit-only rule counts as a conflict, not drift. Naming counts are reported separately for runtime and tooling code.
- Assemblies detection: having no asmdefs is not a signal; under a no-asmdef policy the test-inclusion row runs in Testing.
- Outside coverage gains a **Simulation and tick-based gameplay** row.
- Evidence standard: with no documented budget, measured rows are reported Not verified (no budget). An "unreferenced" claim needs both a GUID search and a path-string search.
- Integrity pass: a tracked folder `.meta` for an empty folder is an orphan in every clone; rerun verify after removing orphans, because a parent folder's `.meta` can become orphaned next.

## 2026-11-18 — Repository hygiene

- Removed the committed .NET build output under `AuditInstructions/ContinuousIntegration/Scripts/obj/` and ignored `bin/` and `obj/`, so local lint builds no longer show as modified files.
- README: fixed typos and an unclosed link in the introduction.

## 2026-11-17 — Learnings from a real Editor-tooling setup (P1–P13)

- Non-destructive by default: AGENTS.md now says any change outside the confirmed list, however small, returns to the user before it is made, and that every confirmed item states its undo. The style guide, stack profile, and project rules open with an audit-first preface for existing projects. The canonical review contract and all 19 copies now say the same: stage 4 gives each change its undo, and noting an unconfirmed change in a report is not confirmation.
- Setup workflow: an up-front project profile (game, Editor tooling or package repository, other) skips presets, scene templates, build guides, and runtime templates by default for tooling repositories. Recommendations are grouped in four dependency-ordered tiers with optional commit checkpoints, and a pre-first-commit check flags files over GitHub's 100 MB limit and vendor content that must not be redistributed.
- Silent failures fixed: `Unity.gitignore` keeps `Lint.csproj` in the kit snapshot tracked; package removal keeps dependencies that only the removed package pulled in when any project content (vendor assets included) uses them; removing a render pipeline now includes cleaning its stale `GraphicsSettings` entry; `Lint.csproj` has documented edit points for owned code outside `Assets`.
- Resource installation gained a guarded Editor-open route (auto-refresh suspended, `.meta` copied first, GUIDs read back with `AssetPathExists`, because a running Editor still maps a deleted asset's GUID to its old path). UpdateKit.md shows a complete example installation record.
- AGENTS.md has a "This project" placeholder section; install rules say which links not to rebase. `check_installation.py --target <project>` checks a real installation read-only.
- Smaller: `*.glb` routes to LFS; the replay evidence archives (about 5 MB) are excluded from the reference snapshot (7.2 → 1.9 MB) and stay upstream; new optional CLI Command script template (needs `com.unity.pipeline`; typed arguments, explicit `Required`, a `dry_run` flag, and a structured result, compiled and called in a Unity 6000.7.0b9 project).

## 2026-11-17 — Folder rules from a mature project

- SetupFolders.md: optional layered roots (a core root beside the game root, one-way dependency, core stays in `Assets` until a second project needs it), underscore-prefixed owned roots, a tests-placement decision (per feature with test asmdefs, or a central `Editor/Tests` without them; scaffold creates no test folders by default), three `Settings` levels, game-wide content folders, docs outside `Assets` with a per-folder README exception, tool-owned and generated folders, digit-leading names, either Preset location, and a one-message fast path for empty projects.
- ReviewFolders.md: layering check (core-root references to game-root content, duplicate feature names), docs in `Assets`, generated and tool folders, loose template assets, `Settings` levels, oversized `Scripts` folders, and matching report rows.
- `Unity.gitignore` now ignores `Assets/_Recovery/`; the version control validator checks it both ways.

## 2026-11-17 — Folders first, scaffold mode, and vendor relocation

- Folder setup is now the first step of project setup. The setup coordinator applies the folder layout, including vendor relocation into `Assets/ThirdPartyAssets/`, before copying resources into `Assets`, version control, and packages, so the ThirdPartyAssets ignore section covers vendor content in one rule.
- Added an explicit scaffold mode to SetupFolders.md beside the minimal default: the full `{ProjectName}` tree with a `FeatureExample` feature and `.gitkeep` markers in empty leaf folders, with the reason they are needed. The example feature is renamed from `Inventory` to `FeatureExample`.
- ReviewFolders.md gained vendor-relocation checks (owned dependencies such as an active render pipeline asset inside a vendor folder, hard-coded vendor paths, `Resources`), the never-committed rollback rule, an Editor-open CLI route example, and the verification set used in a real Unity 6000.7 setup.

## 2026-10-26 — Fresh-agent discipline pressure tests

- Ran five fresh sessions with withheld expected outcomes: 38 initial cases plus 16 corrective cases, all 54 matching independently reviewed decisions. Archived frozen sources, fixture inputs, response JSON and grades separately from Unity execution evidence.
- Fixed eight reader-identified instruction defects in audio, 3D physics, lifecycle, uGUI and asset integrity: valid configurations no longer fail unit/range, finite-buffer, readiness, placement or cost checks without the relevant broken contract.
- Rejoined six detached checklist sections. Added the topic-local table validator and five parser regressions; repository discovery runs it automatically.
- Full repository and real Roslyn naming verification are recorded in Validation.md; no Unity target or imported assets were changed.

## 2026-10-26 — Discipline research and best-practice pressure test

- Added a source-linked research record covering every existing audit discipline, explicit keep/revise/add verdicts, inspected source versions and specialist limits.
- Added conditional Navigation, Physics2D, Localization/accessibility, Networking, Entities, Terrain and Cameras/cinematics lenses; updated review/detection, diagnosis, human and AGENTS routing. DOTS Physics, prediction/ghost workflows and other specialist boundaries remain explicit.
- Expanded animation, 3D physics, audio, rendering/effects, asset readiness and profiling checks. Added managed-reference and serialization callback safety. Corrected EditMode yielding guidance, contradictory audio ownership and overly broad pattern-based findings across design, persistence, input, UI and lifecycle.
- Included the research record in reference snapshots so its links survive installation. Validation evidence and runtime/source limitations are recorded in Validation.md.
- Repaired six detached checklist-table boundaries and added the topic-local table validator with five parser fixtures. Historical replay/publication status is labeled explicitly, with exact independent commit checks recorded in Validation.md.

## 2026-10-26 — Fresh-agent project review decision replay

- Executed all 94 new decision cases with fresh agents. Baseline found two failures; an initial correction exposed seven approval regressions before being stopped. After refinement, the full rerun passed 94 cases and all 207 expected outcomes; another 10 cases / 22 outcomes passed after concurrent CI/folder-guide edits.
- Clarified the shared contract and all 18 copies: recover a missing approved change list only when concrete scope was previously presented and authorized; scope never presented must first be presented and confirmed. Guide defaults cannot reconstruct the approved scope.
- Preserved known runtime evidence fields in project review and diagnosis, strengthened duplicate-approval replay expectations and contract regressions, and saved source snapshots, responses, grading evidence, environment, and limitations in the replay report linked from Validation.md.

## 2026-10-26 — Fresh-agent workflow replay fixes

- Executed the original 106 decision-replay cases in separate fresh agents with expected outcomes withheld. The baseline exposed dirty-tree rules that paused independent read-only audit, plus incomplete fixture evidence and several contradictions agents worked around. Final rerun counts and evidence are recorded in `Validation.md`.
- Scoped clean-tree/checkpoint requirements to confirmed execution, clarified CoreCLR checkout isolation and existing-baseline inspection, and made unavailable values/report statuses explicitly Not verified. Existing and older projects retain the observed reload policy during audit; settings reference links now follow unversioned official routes.
- Made desktop/mobile profile creation follow selected platforms, documented CLI-free execution routes, aligned the optional project-root ArtSource completion criterion, and made preset budget tuning a separate handoff. The setup coordinator now reports unavailable delegated topics without claiming a complete cross-topic audit; AGENTS documents both coordinator exceptions.
- Added concrete prerequisite evidence per workflow, explicit CLI-free tool availability and single-platform selection, and three focused fixtures for ArtSource, budget handoff, and unknown settings. The fixed replay checkpoint covers 213 case IDs across the global and topic-owned catalogs; tests check that no published workflow falls back to an unnamed missing-prerequisite case.
- Completed the 103 added cases and 18 focused corrective reruns. Latest results pass all 213 case IDs and 432 expected outcomes across 286 distinct fresh-agent executions; the archive retains all earlier failures and incomplete results. Fixed prior-scope recovery in CI/folder review, continued independent preflight in script templates, future-import reporting for preset updates, and two ambiguous fixture expectations. No live Unity or remote operations are inferred from decision results.

- Labeled earlier publication counts and partial replay status as historical, retaining their original evidence and distinguishing completed decision results from unverified Unity behavior.

## 2026-10-26 — Strengthen review evidence and acceptance

- Added runtime activity/source context, diagnostic cause assessments, checkable acceptance conditions, source freshness and concurrent ownership, and separate implementation/acceptance outcomes to project review and diagnosis guidance.
- Material observations outside selected lenses remain visible without claiming those lenses reviewed. Added four review-specific decision scenarios and routing coverage. Independent publication validation is recorded in Validation.md.

## 2026-10-26 — Clarify authorization across audit workflows

- Updated the canonical review contract and all 18 published copies: explicit implementation instructions authorize already-presented concrete changes, selection alone does not, and unchanged authorization survives duplicate replies. Recover missing previously approved scope; confirm changes that were never concretely presented.
- Aligned human summaries/completion wording and CI recommendation-ID handling. Added five approval scenario families, decision-prompt support, and contract/authorization regressions. Independent publication validation is recorded in Validation.md.


## 2026-10-26 — Preset installation and registration pressure-test refinements

- Expanded preset discovery to active installations, package/reference copies, registrations, and helpers; existing paths are reused. Added baseline/local/upstream update comparison, explicit unknown-baseline handling, effective-policy review, recovery, and tested Editor updates preserving GUIDs and metadata.
- Added version-checked registration APIs, concrete single/alternative glob examples, positive/negative/overlap checks, separate live and saved-file readback, targeted saves, genuine new imports, and no-op reruns. Timestamp changes alone do not establish a configuration write.
- Clarified mixed-folder audio selection, future-import effects of updating registered presets, and corrections within approved scope. Qualified beta compatibility claims with historical and reported conflicting evidence rather than a universal model pass.
- Added nine topic-owned decision scenarios, a topic-local replay generator, regressions for approval boundaries and safe output generation, and a disposable-project validation procedure. Static checks and runtime/replay limitations are recorded in Validation.md; preset assets and metadata are unchanged.

## 2026-10-26 — Audit pressure-test corrections and coverage (R1–R10, R12)

- Corrected static cleanup semantics (`NoAutoStaticsCleanup` preserves state, generated cleanup needs a `partial` type, mutable `static readonly` contents need inspection), reconciled the Static Event template's documented 6.5 minimum with its 6.6/6.7 compile-tested versions, and made older-Editor adaptations separate custom resources.
- Corrected Android/iOS frame-rate guidance and made thermal advice measurement-based. Desktop/mobile completion now follows the selected platforms. Animation, uGUI layout/hiding, and input-timing checks require a broken behavior contract rather than flagging valid configurations.
- Reworked CI assembly classification to resolve named/GUID asmrefs and embedded-package definitions, distinguish predefined Editor assemblies, and reject constraint-only/NUnit-only assumptions. Unavailable registry/git package identities are explicitly Not verified; ignored tests are reported as skipped rather than passed. Added valid and broken regression fixtures, including framework GUIDs and a Unity project nested in a repository path with spaces.
- Made local and self-hosted CI target the same explicit Unity project while keeping workflow/script paths relative to the repository root. Added mobile and package-audit routes to end-to-end setup.
- Rebuilt test setup as a standalone audit/recommend/select/confirm/apply/verify workflow with a human README. Published entry points are discovered independently of their preamble and checked against the complete canonical review contract. Added contract-corruption/routing regressions and a reusable replay-fixture catalog for older Editors, dirty workspaces, missing tools/prerequisites, partial installs, repeat runs, and single-platform scope.
- Added a conditional rendering-correctness lens for renderer/pass wiring, Render Graph resources, camera stacks, and shader compatibility; connected the router, overview, diagnosis route, and AGENTS index. Reviews now identify navigation, networking, Physics2D, DOTS, and other detected systems outside lens coverage. R11 (a localization/accessibility lens) remains unselected.
- Verification and remaining limits are recorded in `Validation.md`; replay prompts are not represented as observed agent behavior.

## 2026-10-26 — Installation, updates, testing, releases, and repository CI

- Replaced stale installation destinations with a reference snapshot outside Assets, a machine-readable snapshot manifest, and explicit root-instruction/EditorConfig merge rules. Selected Unity resources remain separate imports. Added a temporary-destination checker for link closure, anchors, exact case, root routing, and EditorConfig, with four deliberate broken-link probes.
- Added KitMaintenance instructions for three-way updates, unknown-baseline handling, local adaptations, per-group source revisions, identity-preserving resource updates, and target validation.
- Completed Testing with its human README, standard review contract, assembly-boundary choices, fresh test evidence, and ordinary-player isolation checks; removed the stale UI example reference.
- Added ReleaseReadiness instructions and human guidance tying acceptance, save compatibility, diagnostics, notices, and recovery to a specific candidate artifact. Publishing remains a separately authorized action.
- Added this repository's GitHub Actions workflow for pull requests, main pushes, and manual runs. It runs repository/topic/installation checks plus the real naming fixture, without Unity. Required .NET checks now fail when unavailable; style failures include command diagnostics and have a bounded command timeout.
- Updated routing and corrected obsolete scene-template maintenance commands. See Validation.md for observed checks and remaining limits.

## 2026-10-26 — Validator moved into AuditInstructions

- Moved `Tools/validate_all.py` to `AuditInstructions/Tools/validate_all.py` and removed the root `Tools/` folder. Run `python3 AuditInstructions/Tools/validate_all.py`. It still checks the whole repository, and the live instructions that mention it were updated. Older entries keep the old path as history.

## 2026-10-26 — README.md everywhere

- Renamed the 18 lowercase `readme.md` files to `README.md`, so every folder uses one spelling, and updated the links and the contributor rule in `AGENTS.md`. Older entries keep the old spelling as history.
- `Tools/validate_all.py` now fails a link whose letter case differs from the file on disk. macOS and Windows hide that mismatch, and Linux (including CI) breaks on it.

## 2026-10-26 — Repository split: AgentsInstructions and AuditInstructions

- The repository is now two folders. `AgentsInstructions/` is the copy-and-paste starter for new projects (AGENTS.md, the code style guide and EditorConfig, UnityTechStack, UnityProjectRules). `AuditInstructions/` (formerly `LLMInstructions/`) holds the audits: each topic has a human `readme.md` plus an agent document you hand to your agent by URL. Entries below keep the old `LLMInstructions/` paths as history.
- Repointed 88 relative links and every plain-text path, the five raw GitHub source URLs in the install guides, `Tools/validate_all.py`, and two folder scripts that read `.editorconfig` (`validate_ci.py`, `check_naming.py`). `python3 Tools/validate_all.py` passes again (430 links, 6 folder validators).
- The raw GitHub URLs in the install guides resolve only after the new folder names are pushed.

## 2026-10-26 — Package installer rewritten

- Rewrote `PackageInstaller/InstallPackages.md` from a two-line stub into an agent document in the standard flow with the review contract: a read-only preflight of the manifest, lockfile and owned code, a core-or-registry check per package, evidence-based recommendations (Test Framework, Cinemachine, Input System, Addressables, or a package the user names), the user's picks, and an Editor-API install with lockfile verification. Added the folder `readme.md` and an index row.
- Unity 6.6 and later ship Cinemachine, Test Framework, Input System and more as core packages whose version is fixed to the Editor. The guide checks the lockfile `source` first and never pins or looks up registry versions for them; registry packages use `versions.recommended`, else `latestCompatible`. `Client.Add` with a bare id installs the latest compatible released version, not Unity's recommended one.
- It never removes or downgrades a package, and edits `manifest.json` only on an explicit user request. A Cinemachine 2 project is reported, not upgraded.
- Two read-only dry-runs (a real project and a synthetic one with missing packages, an older Editor, Cinemachine 2 code and a transitive-only dependency) found 25 document defects (vocabulary, undefined owned scope, Cinemachine 2 rule, transitive handling, URL placeholder, empty-result output); all were fixed.

## 2026-10-26 — Project review: pick-your-own reviews

- Rebuilt `LLMInstructions/ProjectAuditGuides/ProjectReview.md` as an agent-document router: hand-off blockquote, operating rules, the review contract, preflight with detection, a menu of lenses with a detection signal each (Recommended, Optional, or Not detected), shortcuts (Quick health check, Full review, Custom), the selected reviews, live-evidence gaps, a report with numbered recommendations, and apply-after-confirm. Reviews are read-only; the contract gates every fix. Added the folder `readme.md`, an AGENTS.md row and exception for the router pattern, and an index row.
- Pressure-tested all 15 lenses with five independent reviewers (fact-check, audit-worthiness, overlap, hygiene), then applied the approved triage: every vague `Finding when` is now a checkable trigger, duplicated checks point to one owner (Scenes: async and destroyed objects; Input: UI/world arbitration; Physics: query completeness; Performance: all cost; Assets: stripping and `.material`; Assemblies: test inclusion; Persistence: settings save), pinned doc links are unversioned, and nonexistent skills (`tdd`, `codebase-design`, `diagnosing-bugs`, `prepare-unity-3d-asset`) are gone.
- Converted the Debugging file into a defect-diagnosis mode (symptom in, owning lens out) instead of an audit lens; split Editor tooling into an always-on Integrity pass and a conditional Tool authoring part; made uGUI, Physics, Animation, and Audio conditional on detection. Audio stays its own lens.
- Corrected the `[AutoStaticsCleanup]` version: documented from Unity 6.5, not 6.6 (ProjectSettings guide and readme, ScriptTemplates guide and readme). Removed the "6.6+ analyzer" wording.
- Fixed 16 links in `Testing/IntroductionToTesting.md` that pointed at another project's files; the repository validator now ends in PASS.
- A read-only dry-run against a real project found 11 defects in the first hub draft (a uGUI signal that matched UI Toolkit, vendor counts, paths with spaces, overlapping stage and step numbering, no scope home, no CLI-forbidden fallback) and 7 lens gaps; all were fixed.

## 2026-10-26 — Audit-first, confirm-before-change contract

- Every agent document that changes a project now runs the same four stages: audit (read-only), numbered recommendations (finding, why, risk, default), the user picks any subset or none, and the exact change list needs an explicit yes before anything is written. Unpicked items stay proposals in the report; a non-interactive session stops after the recommendations.
- The canonical block lives in `AGENTS.md` ("Maintaining this repository") and is inlined verbatim into 13 documents: GithubInstructions, DesktopBuilds, MobileBuilds, ProjectSettings, SetupFolders, ReviewFolders, SetupVersionControl, SetupPresets, SetupScriptTemplates, SetupSceneTemplates, SetupCI, CoreCLRUpgrade, and the SetupInstructions README. Their ask steps now gather inputs, "use defaults" produces recommended answers that still need confirmation, and apply steps run only for confirmed items.
- `SetupInstructions/README.md` merges the delegated workflows' recommendations into one list, so the user picks and confirms once across topics.
- `Tools/validate_all.py` fails a document that opens with `> How it works:` (readmes excluded) or sits in its extra list but lacks the section, or places it after step 1. Folder readmes and the topic index gained a "What happens when you hand it over" section.
- `Github/GithubInstructions.md` carries the contract too (13 documents in all). Its gate covers every repository change and outward GitHub action (comment, push, PR, merge, close, board move); read-only retrieval and capture-only drafts stay frictionless.
- Not covered: the read-only `ProjectAuditGuides` and unfinished drafts.

## 2026-10-26 — GitHub collaboration workflow

- Expanded the GitHub draft into a self-contained capture, interview, implementation, PR review/publication, merge and cleanup workflow based on UnityTycoonManager sessions, project workflows and ticket/commit skills. Kept target-specific permissions, board IDs and test policies discoverable rather than hard-coded.
- Added the human GitHub readme and routing in AGENTS.md and the topic index. Distinguished issue closure, merge and follow-up QA; required current-revision validation and verified preservation/cleanup.
- Checked GitHub rendered-body, issue-linking and merge-method claims against official documentation; static validation and limits are recorded in Validation.md.

## 2026-10-26 — CoreCLR migration guide

- Restructured `LLMInstructions/CoreCLRmigration/CoreCLRUpgrade.md` into the standard agent-document flow: hand-off blockquote, operating rules, preflight with a baseline, an ask batch with defaults, an inventory-and-apply table (statics, retained assembly references, source-asset writes, threads and native resources, dependency targets, persisted data, lifecycle attributes), verification, a report template, rollback, and a "Needs your decision" block. Every existing claim is kept; the "Last verified: October 2026" line now feeds the staleness warning.
- Expanded the folder's `readme.md` (human overview, situation table, what to know first, what the agent asks) and added `Tools~/recheck.md` listing the weakest claims. Added the row to the `AGENTS.md` on-demand table and pointed the topic index at the readme.
- Not yet validated: the workflow has not been run against a real project or a CoreCLR Editor.

## 2026-10-21 — Agent-ready build settings

- Added `LLMInstructions/BuildSettings/` with agent documents for desktop (Windows/macOS) and mobile (Android/iOS) setup, plus a human `readme.md` covering the key decisions and VR, Web, and console carry-over.
- Rewrote the desktop guide as an executable flow: preflight, support-contract questions, settings table with Editor API names, build profiles and CLI, verification, and a required report. Added Intel Mac deprecation, Windows Arm64 limits, D3D12 fallback, PSO warm-up, and Windows toolchain guidance.
- Added a top-level `LLMInstructions/readme.md` topic index and a "Maintaining this repository" section in `AGENTS.md` defining the agent-document plus readme convention; repaired seven stale links in `AGENTS.md`.
- Restructured `LLMInstructions/FolderStructure/` into a self-contained agent document (`SetupFolders.md`) and a human `readme.md`; the former `FolderStructure.md` policy now lives in those two files. Repointed the root README and setup index to the new paths.
- Added `LLMInstructions/FolderStructure/ReviewFolders.md`: a read-only review of an existing project's folders against the layout, with optional move batches rated by risk, checkpointed, and verified (GUIDs, compile, assembly membership, references, path-dependent loads). Not yet run against a real project.
- Rewrote `LLMInstructions/Presets/` as a self-contained agent document (`SetupPresets.md`: inventory with GUIDs, staged install, optional apply, optional Preset Manager registration, platform budgets by pointer) and a human `readme.md`. Desktop texture budgets now live only in the build guides.
- Made each folder self-encapsulated for tooling: validators, GUID inventories, and maintenance tools now live in `<folder>/Tools~/` (Presets, ScriptTemplates, SceneTemplates, CliScriptAndTests; `check_naming.py` under CodeStyleGuide). `Tools/validate_all.py` keeps only repo-wide checks and runs every folder validator. The inventory dropped 45 entries for the removed `ExampleCode` samples, and the presets validator checks that the `SetupPresets.md` GUID table matches each preset's metadata. Restored the `CliScriptAndTests` and `SceneTemplates` folder `.meta` files (original GUIDs) beside their folders.
- Rewrote `LLMInstructions/ProjectSettings/` as a review-first agent document and a human `readme.md`, pressure-tested against the Unity 6.7 beta manual and the 6.6 release notes. Domain reload is now off by default for new projects, so the guide replaces "disable domain reload" with a static-state reset policy (`[AutoStaticsCleanup]`, analyzer, `SubsystemRegistration` fallback). Also noted Burst built-in, dynamic batching obsolete, `UNITY_64`/`DEVELOPMENT_BUILD` deprecated, and the Android ES 3.1 and adaptive-icon changes in the mobile guide.
- Linked the static-state audit to the Scenes and lifecycle lens (both ways), added `ProjectSettings/Tools~/recheck.md` for the thinly sourced 6.6/6.7 claims, and made `Tools/validate_all.py` warn when a "Last verified" date is older than six months.
- Rewrote `LLMInstructions/ScriptTemplates/` as a self-contained agent document (`SetupScriptTemplates.md`: inventory with GUIDs, staged install, menu readiness, optional generation check) and a human `readme.md`; the former `ScriptTemplates.md` policy is folded into them. Pressure-tested all non-package templates on Unity 6000.7.0b4 (26 generated scripts, zero errors) and fixed the Static Event template, which triggered `UAL0010`/`UAL0013`; it now uses `[AutoStaticsCleanup]` (Unity 6.6+). Added an Awaitable Operation template (priority 18; cancellable, owner-observed, Unity-generated metadata) after a compile check caught a `CS4014` warning, switched the IMGUI Custom Editor to `DrawDefaultInspector()`, documented `sealed` and static events with `[AutoStaticsCleanup]` in the style guide, and fixed the style guide's stale audit links. The validator now checks the GUID table and that static state carries a lifecycle attribute; the generation harness lives in `ScriptTemplates/Tools~`.
- Added `LLMInstructions/ContinuousIntegration/`, designed for users without a paid Unity licence (the Unity CLI's generated workflow documents that `unity license activate --personal` cannot run in CI). `SetupCI.md` (agent) and `readme.md` (human) describe four tiers: licence-free GitHub checks, a local test gate with a pull request template, an optional self-hosted test workflow, and a pointer to `unity ci init` for licensed projects. Shipped: `Workflows/unity-checks.yml`, `Workflows/unity-tests-self-hosted.yml`, `Workflows/pull_request_template.md`, `Scripts/check_unity_project.py` (meta pairing, GUID uniqueness, test isolation, `[Ignore]` count), and `Scripts/Lint.csproj` (lets `dotnet format` check whitespace and naming without the Editor). The validator runs the script against 8 fixture projects and the style gates against clean and bad code. Corrected the version-control guide: `unity vcs doctor`'s `META_FILES_IGNORED` finding appears only while the ignored `.meta` exists locally, so CI does not hit it. Linked the Testing guides to the CI guide.
- Added `LLMInstructions/VersionControl/`: a self-contained agent document (`SetupVersionControl.md`: preflight, ask, managed-block install, tracked-but-excluded report, verification, report) and a human `readme.md`, with the ignore and attribute starters moved in (`Unity.gitignore`, and `Unity.gitattributes` from `EditorConfig/`). The ignore block now carries GitHub's current Unity template, build-side Burst and IL2CPP folders, profiling and diagnostic captures (`ProfilerCaptures/`, `*.pdata`, `*.snap`, `*.rdc`, `*.diagsession`, `*.etl`), and an optional `Assets/ThirdPartyAssets/` exclusion matching the folder guide. The attributes file adds line-ending policy and an optional LFS section; merge drivers are left to `unity vcs merge-setup`. The repository's own root `.gitignore` is now a minimal repo-specific file. The validator checks real Git behavior in a throwaway repository; `unity vcs doctor` on Unity 6000.7.0b4 reports only the expected ThirdPartyAssets meta finding.
- Rewrote `LLMInstructions/SceneTemplates/` as a self-contained agent document (`SetupSceneTemplates.md`: preflight for URP and Input System handling, group dependencies, GUID table for all 29 files and folders, staged install, scene-generation and dependency-ownership checks, report) and a human `readme.md` (what is included, requirements, camera contract, clone-versus-reference). The former `SceneTemplates.md` is split between them and no longer mentions the private source project. Re-ran the delivery harness on a fresh URP project at a relocated path on Unity 6000.7.0b4 and 6000.6.2f1: six scenes generated and reopened, 8 of 8 tests passing, no diagnostics. The validator now checks that the GUID table matches the metadata.
- Extended the folder guide, checked against Unity docs: template leftovers (`Assets/Settings`, samples), naming and path-length rules, source art in `ArtSource` and `~`/dot hidden folders, local packages, Android plugin folders, namespaces versus folders.
- Not yet validated in a Unity project: API names, mobile defaults, and the agent workflow end to end.

## 2026-10-17 — Strategy scene templates

- Added optional Strategy Sandbox, UI Preview, and Asset LookDev scenes/templates, authored through Unity in disposable projects.
- Added a standalone strategy camera/input prefab, neutral URP materials and scene-specific volumes, and an interactive UI Toolkit preview.
- Defined cloning for editable UI/volume assets and shared references for camera/input/material resources; kept Map Authoring deferred.
- Added installation guidance, reproducible maintenance/validation tools, and focused scene/input/UI checks. See the dated validation record for verified results and limits.

## 2026-10-17 — Mac and Windows starter improvements

- Added optional UI Toolkit Inspector, EditorWindow, and PropertyDrawer templates alongside the IMGUI choices; enabled multi-object editing in the Inspector scaffolds.
- Added pool Inspector tooltips and expanded its guard clauses to match the brace convention.
- Added PCM UI clicks, mono ADPCM spatial SFX, and compressed-in-memory layered ambience presets, authored through Unity with new metadata.
- Made the static-model preset disable generated colliders as documented, preserving its GUID and unrelated importer settings.
- Added Mac/Windows architecture, texture/audio budget, frame-pacing, quality-tier, and development/release guidance with explicit device acceptance.
- Updated resource identities and static inventory checks; see the dated validation record for fresh checks and remaining limits.

## 2026-10-12 — Optional ownership and CLI examples

- Added screen cancellation with request identity guards, an enabled-screen adapter, and controlled/PlayMode tests.
- Added pooled notification leases with state reset, subscription/timer cleanup, safe reuse, and owner teardown tests.
- Added a custom Pipeline CLI command that previews/generates a C# script, preserves existing files/GUIDs, and demonstrates focused behavioral test execution.
- Kept examples optional, recorded 15 EditMode and 4 PlayMode passes and a normal player build, and inventoried Unity-generated resource identities.
- Repaired four setup/preset links after documentation restoration; preserved the restored style guide and READMEs.

## 2026-10-12 — Starter kit restructuring

- Reduced AGENTS.md to conventions, asset safety, CLI execution, and on-demand routing; added CLAUDE pointer.
- Made Unity 6.7 the intended profile with exact compatibility tracked separately; removed migration forecasts from normal setup.
- Replaced setup assumptions with an ordered CLI-first contract and manual fallback; filled test setup.
- Reduced style policy and corrected Roslyn rule specificity, formatter exclusions, and enforcement claims.
- Kept five minimal default script templates; separated eight optional templates and retired the undefined state sketch.
- Regenerated ten partial presets through Unity while preserving GUIDs; unified their inventory/application procedure and documented the tested-beta texture-default limitation.
- Repaired UI counter model/presenter/view ownership, stylesheet attachment, runnable scene/PanelSettings, and isolated tests.
- Added copy destinations, optional Git attributes, local-reference/resource checks, and a real naming analyzer fixture.

See [validation evidence](Validation.md) for exact versions and acceptance results. Installation remains
selective; merge configuration and preserve metadata when updating a copied project.
