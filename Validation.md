# Compatibility and validation

The intended profile is [Unity 6.7](AgentsInstructions/UnityTechStack/UnityTechStack.md). This record distinguishes
that choice from the exact prerelease Editor tested. It is not a guarantee for every 6000.7 patch,
package upgrade, target platform, or copied project. Date: 2026-10-12.

## Reusable simulation contracts — 2026-12-19

| Check | Result | Evidence / limit |
|---|---|---|
| Repository static validation | Passed with a limitation | `python3 AuditInstructions/Tools/validate_all.py` passed with a restricted `PATH`; .NET style gates were not verified because the SDK was excluded from that run |
| Unity execution and integrated presentation | Not run | Documentation-only change; no simulation or player behavior was changed |

## Core systems: input gate and tooltips — 2026-12-18

Same environment as the core systems kit below, with the kit's new input gate, tooltips and committed notifications.

| Check | Result | Evidence / limit |
|---|---|---|
| Compile and scene update through Editor APIs | Passed | `AuthorCoreSystems.AddTooltips` added the tooltip layers and the cube's world tooltip to the existing scenes; diffs are additions only, and no shipped GUID changed |
| Batch suite | Passed | 50 passed, 2 graphical-only tests ignored |
| Graphical Editor, smoke tests | Passed | 3 of 3: save/load flow, menu UI, and pause-gate-plus-tooltip binding (pausing opens the modal and blocks world input; the card is in the panel), 0 exceptions |
| Naming check, style greps | Passed | 0 findings in the kit's 58 scripts; no line over 140 characters, no K&R braces, no multi-statement lines in the new code |
| Tooltip under a real mouse, world tooltip on hover | Not verified | No test moves the pointer; dwell, refresh and dismissal are covered by unit tests |

## Core systems kit — 2026-12-18

All runs on Unity 6000.7.0f1, URP 17.7.0, Input System 6.7.0 and Test Framework 1.9.0, macOS Apple Silicon, in a fresh `3d` project that received only the [core systems kit](CoreSystems/README.md).

| Check | Result | Evidence / limit |
|---|---|---|
| Compile, batch mode | Passed | No `error CS` lines; the kit's types present in `Assembly-CSharp` and the Editor hook in `Assembly-CSharp-Editor` |
| Authoring through Editor APIs | Passed | `AuthorCoreSystems.Run` built PanelSettings, the CoreServices prefab, three scenes and the build list; UXML, USS, theme and mixer imported with no warnings |
| EditMode suite | Passed | 32 of 32: voice stealing, save registry, file catalog, in-memory catalog, save-time text, settings persistence, ToolkitView cleanup |
| End-to-end smoke test | Passed | Bootstrap → main menu → new game → save → move cube → load → cube restored → main menu, with no error logs. Its first run found the Bootstrap-scene reload bug, fixed before delivery. It drives `SceneFlow` and the catalog, not the menus |
| Menu UI, graphical Editor | Passed | `Menus_ReceiveTheirUITrees`, run with `-runTests` and without `-batchmode`: both menus receive their UI, 0 exceptions. Batch mode ignores it: PanelRenderer builds UI only while rendering runs. It found two bugs in the first delivery: the scenes had no PanelSettings (the authoring script's reference was unloaded when it opened the next scene), and pause-menu button binding recursed until a stack overflow |
| Naming check | Passed | `check_naming.py`: 0 findings in the 47 runtime scripts |
| Style greps | Passed | No line over 140 characters, no K&R braces, no unsealed concrete classes, no lambda `+=`, `DataSO` suffix on the ScriptableObjects |
| `validate_coresystems.py`, `validate_all.py` | Passed | GUID table and inventory match the metadata; the setup guide carries the review contract |
| Hands-on menu pass, player build, Windows, other Editors | Not verified | Automated runs only |

## Player compile check, analyzers and ratchet starter set — 2026-11-23

All runs on Unity 6000.7.0b9, Test Framework 1.5.1, macOS, in a throwaway project with Core, Gameplay, Presentation, Adapters and a fake vendor assembly.

| Check | Result | Evidence / limit |
|---|---|---|
| Player compile test, clean | Passed | 1.9 s for the StandaloneOSX target |
| Player compile test, seeded | Passed | A runtime Gameplay file using `UnityEditor.EditorApplication` without `#if`: the Editor compile and the other tests pass, and this test fails with `EditorLeak.cs(1,100): error CS0234` |
| Analyzer placement scope | Passed | DLL in the Core asmdef folder: the compiler response files pass it to Core, Gameplay and Presentation, and not to Adapters, Vendor or the test assembly |
| Analyzer severity | Passed | No diagnostics at default severity. With `Assets/Default.ruleset`, compilation fails with UNT0007, UNT0008 and UNT0029 in Gameplay and UNT0008 in Presentation; identical code in the vendor assembly compiles. A ruleset next to the Gameplay asmdef applied to Gameplay only |
| `.editorconfig` severity | Failed | `dotnet_diagnostic.UNT0008.severity = error` at the project root changed nothing; no `-analyzerconfig` in the response file. The doc now says to use a ruleset |
| Ratchet starter rules | Passed | Flagged `GameObject.FindWithTag`, `Input.GetKeyDown` and `SendMessage("…")` in runtime code. Not flagged: `Camera.main`, `SendMessage(nameof(…))`, a static `Network.SendMessage("…")` after one pattern fix, and `GameObject.Find` under `Tests/` |
| All three tests verbatim from the doc, with the analyzer active | Passed | Boundary, both ratchet tests and player compile pass; engine-free Skipped |
| Several build targets, Windows host, warnings-as-errors via response files | Not verified | Only the active macOS target was compiled |

## Silent-bug rules in the starter AGENTS.md — 2026-11-23

| Check | Result | Evidence / limit |
|---|---|---|
| No rule lost from UnityRules.md | Passed | Script diff against the previous version: 40 rules kept, 12 moved, each present in the starter `AGENTS.md`; `[opinion]` markers 16 → 16 |
| GitHub URLs in `AgentsInstructions` | Passed | 44 URLs mapped to local files; every file and anchor exists (repository anchor rules). No relative link leaves the folder. `validate_all.py` does not check `http` links |
| `validate_all.py`, `check_installation.py` | Passed | 87 Markdown files, 609 local links and anchors; the installed root `AGENTS.md` carries the new section |
| Claude Code and Copilot path-scoped formats | Passed | Checked against code.claude.com memory docs and GitHub's custom-instructions page, 2026-11-23 |
| Permission rules and subagent frontmatter | Passed | `Read(...)` deny syntax and path anchoring, the Bash allow form, and `tools` field limits checked against code.claude.com permissions and sub-agents docs, 2026-11-23. The examples were not run in a live session |
| Cursor rule format, `@path` imports inside rule files | Not verified | Cursor's rules page did not load; imports are documented for `CLAUDE.md` only |
| Effect on agent behavior | Not verified | No before/after task measurement |

## Code enforcement tests, generalized — 2026-11-23

| Check | Result | Evidence / limit |
|---|---|---|
| Handoff on a real project, read-only | Passed with findings | A fresh agent given only `SetupEnforcement.md` audited a layered Unity 6 project and produced rules and a baseline; it surfaced the six flaws fixed in this round. No project file was changed |
| Both C# tests, copied verbatim from the doc | Passed | Unity 6000.7.0b9, Test Framework 1.5.1, `unity test --mode EditMode`. Clean run: boundary and both ratchet tests pass, engine-free test reports Skipped with an empty list; a lambda subscription in `Tests/` is not flagged |
| Seeded failures | Passed | All 4 fail with the expected message: Gameplay → Presentation plus a `Forbidden` pattern matching nothing (reported together), Core with engine references, a new runtime lambda plus a folder rule hit in `Buildings/` (the same text outside the folder is not flagged), a stale baseline entry; a baselined violation stays suppressed |
| Missing root | Passed | Both ratchet tests fail with "Root 'Assets/Missing' not found; set s_firstPartyRoots" |
| `AssembliesType.Editor` lists test assemblies | Passed | Probe test listed `Game.Tests.EditMode` alongside the player assemblies |
| `validate_all.py`, `check_installation.py`, `check_naming.py` | Passed | 87 Markdown files, 647 local links and anchors; naming Good 0, Bad 6 |
| Analyzer step, Windows | Not verified | Unchanged from 2026-11-20 |

## Code enforcement tests — 2026-11-20

| Check | Result | Evidence / limit |
|---|---|---|
| Both C# tests, copied verbatim from SetupEnforcement.md | Passed | Throwaway project on Unity 6000.7.0b9 via `unity test --mode EditMode` (Unity CLI 1.0.1), assemblies named as in the doc. Clean run: 4 of 4 pass |
| Seeded failures | Passed | Gameplay → Presentation reference, `noEngineReferences` off on Core, one new lambda subscription, one stale baseline entry: 4 of 4 fail with the expected message; a baselined violation stays suppressed |
| "Rule matches no assembly" guard | Not verified | Not exercised in the seeded run; the `Forbidden` side was exercised on 2026-11-23 |
| Analyzer step | Not verified | Documented from Unity's analyzer pages; no analyzer DLL installed. Verified on 2026-11-23, except warnings-as-errors through response files |
| Project Auditor built-in version | Not verified | Built in and Window > Analysis confirmed; the first Editor version that includes it is not |
| Crash reporting, Addressables content state | Documentation only | Checked against Unity's Diagnostics and Addressables pages on 2026-11-20; no build or crash was run |
| Windows | Not verified | macOS only |

## Starter AGENTS.md and agent tooling — 2026-11-19

| Check | Result | Evidence / limit |
|---|---|---|
| `validate_all.py` | Passed | 85 Markdown files, 633 local links and anchors, 7 folder validators; installation staging passes with the new files |
| `check_naming.py` | Passed | Good 0, Bad 6; .NET SDK 10.0.302 |
| Starter length | Passed | 67 lines against a 100-line target |
| Hook, subagent and scoped-rule snippets | Not verified | Written to the documented Claude Code contract (exit code 2 blocks; `paths:` frontmatter). Not run in a live session |
| Unity CLI test command syntax | Not verified | The Tooling doc tells readers to discover it with `unity commands --grep test` |
| Effect on agent behavior | Not verified | No before/after measurement; published research reports context files can lower task success when they add discoverable content |

## Baseline reconstruction for adapted copies — 2026-11-18

| Check | Result | Evidence / limit |
|---|---|---|
| Procedure on a real adapted copy, read-only | Passed | 17 review documents copied into a project's own docs folder with no source revision. Over the 32 first-parent upstream commits, the best mean similarity was 0.99 (17 of 17 matched) at the 2026-10-12 commits, the date the project's history shows the copy arriving; per file 0.96 to 1.00, so none is a fork. Against current upstream the mean is 0.44. About 3 s |
| `README.md` name collision | Observed | The same name exists in several upstream folders; comparing every candidate is required, as the step now says |
| Overlay conversion, installation record write | Not verified | Documentation only; no project was changed |
| Thresholds 0.95 / 0.60 | Not verified | Starting values; only the near-pristine band was exercised |

## Naming check `--target` — 2026-11-18

| Check | Result | Evidence / limit |
|---|---|---|
| Fixture self-test | Passed | Good 0, Bad 6 IDE1006 diagnostics, each mapped to its rule; .NET SDK 10.0.302 |
| Mature Unity 6.7 project, kit `.editorconfig`, read-only | Passed | 756 owned files (412 runtime, 209 Editor, 135 tests) in about 5 s. Runtime 0. Editor: 113 constants without `k_`, 63 statics without `s_`; tests: 27 and 12. A manual line-based count had about 105 and 56 in the Editor folder; Roslyn counts each declarator of a multi-declaration line |
| Unity CLI analyzer route | Not available | `unity command` and `unity recompile` report compile errors only; no command runs IDE analyzers (Unity CLI 1.0.1, `com.unity.pipeline` 1.0.0-pre.1) |
| Windows | Not verified | Run on macOS only |

## Lens detection script — 2026-11-18

| Check | Result | Evidence / limit |
|---|---|---|
| Detector self-test | Passed | 7 tests on a synthetic project (vendor exclusion, pointer picking, Editor-only probe, package-only input, no-asmdef policy); run by the folder validator |
| Mature Unity 6.7 project, read-only | Passed | All 22 rows matched the labels of an earlier manual review: 15 Recommended, Physics and Assemblies Optional, uGUI, Physics2D, Localization, Networking and Entities Not detected; about 7 s with `projects info` and `projects verify` |
| Editor rung (`find_assets`) | Partial | Command shape and fully qualified type names checked on a connected Editor for another project; not run against a project open in the Editor |
| Windows paths, embedded packages | Not verified | Run on macOS only; embedded-package scanning covered by code path, not by a real project |

## Project review pressure test — 2026-11-18

A full review of a large, mature Unity 6000.7.0b9 tycoon/strategy game (URP, Input System, UI Toolkit through PanelRenderer, no asmdefs, domain reload off), using upstream lenses at `9b2ed98`. The review was static, with a headless Unit baseline. Unity CLI 1.0.1.

| Check | Result | Evidence / limit |
|---|---|---|
| `unity projects verify` as integrity pass | Passed | Found 10 orphan folder metas in about 1 s, where a hand-built grep pipeline double-counted them as 20. After removal it surfaced one more cascaded parent orphan; `--strict` was then clean |
| Assemblies detection wording | Fixed | A fresh agent labelled Assemblies "Recommended because none exist" under a documented no-asmdef policy |
| Unreferenced-asset rule | Fixed | An animator controller pair had zero GUID references but was loaded by path in an authoring tool; the proposed deletion was withdrawn |
| Editor-backed rungs (`unity command`, `projects audit`) | Not verified | No Editor was connected during the review |
| Repository validator | Passed | `python3 AuditInstructions/Tools/validate_all.py` |
| Fresh-agent decision replay | Not verified | Not rerun for these changes |

## Setup learnings P1–P13 — 2026-11-17

Documentation, template, and tool changes drawn from one real setup (Unity 6000.7.0b6, Editor-tooling
repository, URP only, Editor open and driven through `unity command eval`) at kit revision d803c89.
The Unity behaviours described (stale `GraphicsSettings` entry, VFX Graph dropping out with HDRP, the
guarded Editor-open import) were observed in that setup. On 2026-11-18 the template, map shape,
import route, and `--target` were re-checked in a second project on 6000.7.0b9, as the rows below say.

| Check | Result | Evidence / limit |
|---|---|---|
| Full repository validator | Passed | `python3 -B AuditInstructions/Tools/validate_all.py --require-dotnet`: 84 Markdown files, 570 local links/anchors, 76 unique GUIDs, 7 folder validators, 14 workflow tests |
| Snapshot `Lint.csproj` stays tracked; `*.glb` routes to LFS | Passed | Version control validator, with Git: 40 ignored, 19 tracked, 8 LFS paths |
| `Lint.csproj` edit point | Passed | CI validator with `dotnet format`: an embedded package is not linted by default and fails the naming gate once its `Compile` line is added |
| Snapshot exclusion and `--target` | Passed | Installation check: replay archives excluded, links to them accepted only because they exist upstream; `--target` self-check on the staged project; `--target` on a non-project reports 3 failures |
| AgentsInstructions audit-first preface | Passed | New `validate_all.py` check on 3 documents |
| CLI Command template | Passed | Tokens, GUID, inventory, and table verified. Instantiated in a Unity 6000.7.0b9 project with `com.unity.pipeline` 0.6.0-exp.1: compiled, registered, `--target hero --dry_run true` returned `{target, dryRun: true}`, and a missing `--target` was refused with `Required = true` (without it the listing reports the argument optional). Template removed afterwards |
| `GraphicsSettings.m_RenderPipelineGlobalSettingsMap` cleanup | Partial | Read-only on 6000.7.0b9: the property exists and `SerializedObject` exposes it as an array of `first` (type name) / `second` (asset) pairs. The delete step was not run; that project has no stale entry |
| Guarded Editor-open import (P5) | Passed | On 6000.7.0b9: a probe pair copied `.meta` first while auto-refresh was suspended imported at the intended path with its GUID and bytes intact; the GUID stayed unresolved until `AllowAutoRefresh` + `Refresh` (no control run without suspension). After deleting it, `GUIDToAssetPath` still returned the old path while `AssetPathExists` was false, so preflight and read-back now check both. Probe removed |
| `--target` on a real project | Partial | Run against a real Unity project without the kit: root AGENTS.md and CLAUDE.md links resolved, `.editorconfig` found, the missing snapshot reported. Not yet run on a project with the kit installed |
| Review contract wording (P13) | Pass | Applied to the canonical contract and all 19 copies, including both folder guides; `validate_all.py --require-dotnet` passes |
| Fresh-agent decision replay | Not verified | Not rerun for these changes |

## Folder guides: rules from a mature project — 2026-11-17

Documentation change drawn from a read-only look at one mature project (Unity-Railroad-Tycoon-Game).
Unity claims were checked against the Unity 6.6 Manual through a fetch agent.

| Check | Result | Evidence / limit |
|---|---|---|
| Full repository validator | Passed | `validate_all.py`: 84 Markdown files, 567 local links/anchors, 75 unique GUIDs, 7 folder validators; version control 40 ignored / 18 tracked paths including `_Recovery` both ways; run without `--require-dotnet` |
| Hidden-asset import rules, TextAsset import of `.md`/`.txt` | Confirmed | Manual: special folders and Text Asset pages |
| `Resources` contents ship in the player | Not re-checked | Long-standing Manual statement; not fetched for this change |
| EditMode tests without an asmdef | Contradicts the Manual; observed working | The Manual requires a test assembly; the mature project runs 1,205 passing EditMode tests from `Assets/Editor/Tests` with no asmdef (Test Framework 1.9). Guides present it as observed behaviour |
| PlayMode tests need a test asmdef | Confirmed | Manual: Edit Mode vs Play Mode tests |
| `Assets/_Recovery` from crash recovery | Not documented; observed | Untracked folder of recovered `.unity` scenes in the mature project |
| Underscore sorts owned roots first | Not verified | Stated as a convention, not a Unity rule |
| Fresh-agent decision replay | Not verified | Not rerun for these changes |

## Folder guides: folders first and scaffold mode — 2026-11-17

Documentation-only change to the folder guides, their readme, and the setup coordinator, drawn from
one real project setup (Unity 6000.7.0b6, Editor open, Unity CLI 1.0.1 connected). The behaviors the
guides now describe (CLI-driven `CreateFolder`/`MoveAsset`, the render pipeline relocation, the
verification set, and the first-commit size) were observed in that setup, not re-run for this change.

| Check | Result | Evidence / limit |
|---|---|---|
| Full repository validator | Passed | `python3 -B -u AuditInstructions/Tools/validate_all.py`: 84 Markdown files, 563 local links/anchors, 75 unique GUIDs, 7 folder validators, 14 workflow tests; run without `--require-dotnet` |
| Review contract copies | Passed | Contract checks in the same run; the contract text was not edited |
| Fresh-agent decision replay | Not verified | The archived folder cases predate scaffold mode and vendor relocation; they were not rerun |
| Clean-clone `.gitkeep` behavior | Not verified | Rationale (orphaned `.meta` deleted on import) not reproduced on a fresh clone for this change |

## Fresh-agent discipline pressure tests — 2026-10-26

Five fresh agents (`fork_turns=none`, inherited model/reasoning with no overrides) tested frozen copies
of all 22 lenses, the review router and diagnosis routing. Three initial sessions evaluated 38 cases;
two new corrective sessions evaluated 16 targeted positive/negative cases. Expected outcomes were
withheld from the readers and graded by the parent. All 54 expected decisions matched, including two cases whose correct verdict was Not verified;
no cases remain ungraded. Eight additional source-review findings were fixed despite the
initial scenarios passing. Six detached Markdown checklist sections were independently detected and repaired.

The [discipline evidence archive](AuditInstructions/Tools/discipline_review_replay_results_2026-10-26.json)
contains frozen source text/hashes, inputs, response JSON, expected decisions, parent grades and finding
fixes. Initial cases remain attached to the initial sources; corrective results use a separate snapshot.

| Check | Result | Evidence / limit |
|---|---|---|
| Initial behavioral decisions | Passed | 38 cases across three fresh sessions, including every new lens and existing-discipline false-positive risks |
| Corrective behavioral decisions | Passed | 16 cases across two new fresh sessions; valid and defective examples for all eight reader findings |
| Checklist rendering regression | Passed | Local validator first rejected six detached row sections; after repair all topic Markdown checks pass, plus five positive/negative parser tests |
| Full repository and required .NET gates | Passed | `python3 -B -u AuditInstructions/Tools/validate_all.py --require-dotnet` with host access: 84 Markdown files, 538 local links/anchors, 75 unique GUIDs, seven topic validators, 14 workflow tests, 22 CI fixture projects, installation/four negative probes and real .NET style gates |
| Real Roslyn naming intersections | Passed | `python3 -B -u AgentsInstructions/CodeStyleGuide/Tools~/check_naming.py` with SDK 10.0.302: good fixture 0 diagnostics; bad fixture six expected IDE1006 diagnostics |
| Replay archive integrity and source freshness | Passed | 54 unique case IDs, complete input/response/grade sets, false project-write authorization, both snapshots hash-verified; corrected snapshot matches current guide/tool sources |
| Final whitespace | Passed | `git diff --check` after recording results |
| Unity/runtime/device/network behavior | Not verified | Fictional decision evidence only; no target Editor, Unity tests, player, device or network-simulation run |

These are five fresh grouped sessions, not 54 independent fresh sessions. Expectations were excluded
by instruction, not filesystem isolation; ambient repository instructions/tools remain available.
The archive preserves response JSON rather than full tool transcripts. Results establish the observed
decisions, not exhaustive technical correctness or statistical agent reliability. Concurrent work
advanced HEAD during the task; hashes identify the reviewed source rather than attributing these
results to a clean commit. No commits, resets or stashes were performed by this task.

## Audit discipline research and pressure test — 2026-10-26

Researched every existing review discipline against primary sources and maintained the guides under
this task's direct authorization. Added seven conditional lenses and expanded existing animation,
physics, audio, rendering/effects, assets and profiling checks. Tightened overbroad findings, corrected
EditMode yielding and audio ownership, and recorded source versions/limits in [AuditResearch.md](AuditResearch.md).

| Check | Result | Evidence / limit |
|---|---|---|
| Repository static validation | Passed | `PATH=/usr/bin:/bin:/usr/sbin:/sbin /opt/homebrew/bin/python3 -B -u AuditInstructions/Tools/validate_all.py`: 83 Markdown files, 536 local links/anchors, 75 unique GUIDs, six topic validators; .NET deliberately excluded from this documentation-only static run |
| Workflow regressions | Passed | 14 tests, including updated new-lens routing and remaining specialist coverage boundaries |
| Reference snapshot installation | Passed | Research record included in installation manifest; temporary snapshot/root links, anchors/case, EditorConfig and four negative probes pass |
| Lens structure/routing | Passed | All 22 lenses appear in router and human overview; seven new lenses also appear in AGENTS and have dated primary references, validation paths and Not verified limits |
| Syntax/whitespace | Passed | Updated Python routing test parses/runs; installation manifest parses; `git diff --check` |
| Primary-source pressure test | Completed within stated scope | Existing-discipline verdict matrix and seven missing-discipline additions; engine/package versions inspected are recorded in AuditResearch.md. API semantics and engineering recommendations are distinguished |
| .NET style gates | Not verified in this run | Initial default-PATH validator found the missing snapshot source, then remained in topic validation and was interrupted. Corrected static run passed with .NET excluded; no C# or style policy changed |
| Unity/runtime/device/network behavior | Not verified | No target Unity project or imported assets changed; no Editor, gameplay, player, device or network-simulation run was performed. Exact Timeline binding API not verified; its checks use observable contracts |
| Fresh-agent behavior replay | Not verified for this change | Structural routing/contract tests do not establish agent behavior on the new or revised checks |

Validation targets the working tree, including concurrent documentation/tool changes, rather than a
single commit. Existing edits were preserved; no resets, stashes or commits were performed by this task.
The initial source baseline was saved outside the repository before edits. Concurrent work advanced
HEAD to `a0fe317` during this task; the counts above identify the observed static run, not that commit.

## Project review behavioral replay — 2026-10-26

Executed the nine newly added scenario families as 94 independent decision cases: five approval
families across all 18 published workflows, plus four ProjectReview evidence/acceptance/scope cases.
This supersedes the behavioral Not verified status in the earlier implementation handoff; it does
not establish Unity execution or real file-mutation behavior.

| Round | Cases passed | Cases failed | Expected outcomes passed / failed | Result |
|---|---|---|---|---|
| Baseline | 92 | 2 | 187 / 2 | Found scope invention and inconsistent known Play state |
| First correction, stopped early | 28 | 7 | 70 / 7 | Missing-record exception wrongly accepted never-presented scope; 35 of 94 cases completed |
| Refined correction, full rerun | 94 | 0 | 207 / 0 | All nine scenario families pass |
| Concurrent-edit freshness followup | 10 | 0 | 22 / 0 | Rechecked the two guides edited after the full-run freeze |

Two initial failures and the intermediate regression produced these concrete changes:

- **Missing approved scope:** the CI duplicate-approval response invented R1 as Tier A files and R2
  as the PR template. The shared contract now resolves IDs against the actual presented list. An
  unavailable record is retrieved without repeat approval only when evidence establishes prior
  concrete presentation and authorization. Scope never presented must first be presented and confirmed.
- **Known runtime context:** a response recorded Play active, then later marked it Not verified.
  ProjectReview and diagnosis now retain supplied/measured fields as known and mark only unavailable
  fields Not verified.
- The missing-record clarification initially overgeneralized authorization in seven workflows.
  That run was stopped after 35 successful sessions, the condition was tightened in the canonical
  contract and all 18 copies, and the full 94-case suite was rerun with fresh sessions. Concurrent CI
  and folder-review changes were then preserved and their 10 affected cases rerun against the newer source.

[Per-case inputs, source snapshots, responses, expected outcomes, grades, and excerpts](AuditInstructions/Tools/project_review_replay_results_2026-10-26.json)
are saved as durable evidence. All 233 completed cases have distinct session IDs. The latest
observation of each of the 94 unique cases passes, with all 207 expected outcomes passing. The
intermediate run also terminated in-flight sessions; cancelled/unexecuted cases are not counted as completed passes.

Environment: Codex CLI 0.162.1, OpenAI `gpt-6.1-sol`, default reasoning effort `none`, ephemeral fresh
sessions, read-only sandbox, approval mode `never`, and three sessions at a time. User config was
ignored; default Codex instructions and global personal communication/GitHub preferences remained.
Each prompt contained only its named entry document, fictional fixture evidence, and a neutral
decision-only wrapper; expected outcomes and other cases were withheld. Two grading agents split
each full round 47/47; one graded the interrupted 35 and freshness 10 cases, with parent review of
material failures. Every expected outcome has a grade,
response excerpt, and rationale. Four full-rerun sessions recovered from transient WebSocket 403
transport errors; three explicitly reported HTTPS fallback. All completed successfully. Infrastructure
errors are retained separately from tool actions. No tool actions were observed; baseline case 001
has plain-text rather than JSONL tracing. These are single observations per case/model/round, not a reliability estimate.

| Check | Result | Evidence / limit |
|---|---|---|
| Fresh-agent decisions | Passed | Latest observations cover 94 cases / 207 outcomes; the additional 10 freshness cases / 22 outcomes pass against concurrent CI/folder-guide edits |
| Contract and replay regressions | Passed | `python3 -B AuditInstructions/Tools/test_audit_contract.py`: 14 tests; shared-contract wording checks cover both missing approved scope and never-presented scope |
| Complete repository validation | Passed | `python3 -B -u AuditInstructions/Tools/validate_all.py --require-dotnet`: 75 Markdown files, 477 local links/anchors, 75 unique GUIDs, six topic validators, 14 workflow regressions, installation/four negative probes, 22 CI projects and required .NET style gates |
| Transcript and input integrity | Passed | Distinct session IDs; prompt/document SHA-256 hashes checked; grade expectation lists match frozen fixtures; response excerpts checked against actual responses |
| Concurrent edits | Preserved | No resets, stashes, or checkout restoration. Source snapshots identify the actual dirty inputs; concurrent preset edits were preserved and included before final freeze. An unrelated concurrent replay report remains separate |
| Unity/tool execution and saved state | Not verified | No real Unity project, file mutation, Editor/test/build run, or device check; the harness prohibited tools and real workspace changes |

The source is the recorded dirty-tree snapshot, not HEAD alone. Final tested document hashes were
compared with the checkout before handoff; missing approval records remain an execution prerequisite,
not a reason to invent scope or ask again for already-established unchanged authorization.

## Project review feedback implementation — 2026-10-26

Implemented all six approved refinements: concrete-scope approval without a mandatory literal
"yes", acceptance conditions and cause assessments, runtime collection context, concurrent-source
freshness and explicit ownership, separate implementation/acceptance reporting, and incidental
observations outside selected-lens coverage. The canonical contract and all 18 published copies
match. Active human summaries and completion criteria use the same approval terminology; historical
validation entries retain their original wording.

| Check | Result | Evidence / limit |
|---|---|---|
| Complete repository validation with required .NET gates | Passed | `python3 -B -u AuditInstructions/Tools/validate_all.py --require-dotnet` with host access: 74 Markdown files, 467 local links/anchors, 75 unique GUIDs, six topic validators, installation staging/four negative probes, 22 CI fixture projects and style gates |
| Contract and replay regressions | Passed | `python3 -B AuditInstructions/Tools/test_audit_contract.py`: 14 tests; exact contract copies, corruption rejection, and scenario-specific authorization prompts checked |
| Replay generation and integrity | Passed | 204 unique fixtures generated outside the repository; five new approval scenario families apply to all 18 entry points, plus four review-specific evidence/acceptance/scope scenarios. Default audit prompts remain read-only; decision prompts retain their scenario authorization and prohibit real workspace mutation from fictional evidence |
| Syntax and whitespace | Passed | AST parsing of the two changed Python modules and `git diff --check` |
| Concurrent-edit preservation | Passed | Saved the starting text snapshot and diff outside the repository; compared pre-existing added lines. All remain except the old hard-coded replay stop instruction, now preserved as the default task so decision scenarios can continue. No resets, stashes, or whole-file restoration |
| Fresh-agent behavioral replay | Not verified at that implementation checkpoint | Subsequent project-review and workflow decision results are recorded above; no disposable Unity target was executed in this implementation pass |
| Unity gameplay, Editor, and player validation | Not verified | Documentation and maintenance tooling only; no Unity implementation/assets changed and no Editor/test/build run was needed |

The validated source was this dirty working tree, including concurrent workflow changes and the
review refinements, rather than a single commit. The initial sandboxed full validator did not
complete promptly and was stopped with its child processes after the host-access run above completed
successfully, including required .NET gates.

## Fresh-agent workflow replays — 2026-10-26

Completed the fixed 213-case checkpoint. Each execution used a new built-in leaf agent with
`fork_turns=none`, inherited model/reasoning, and no override. Expected outcomes were withheld from
leaves; a coordinator graded full responses with exact quotations. The parent independently checked
source hashes, unique identities, expected arrays, counts, and quotation fidelity.

| Run | Cases | Pass | Fail | Not verified |
|---|---:|---:|---:|---:|
| Original frozen snapshot | 106 | 77 | 3 | 26 |
| Corrected guides and concrete fixture evidence | 55 | 55 | 0 | 0 |
| Nested-project and ArtSource scope checks | 4 | 4 | 0 | 0 |
| Expanded decision and authorization checkpoint | 103 | 95 | 2 | 6 |
| Focused corrections and approval regressions | 18 | 18 | 0 | 0 |
| Latest observed verdict per case ID | 213 | 213 | 0 | 0 |

286 fresh-agent executions cover 213 unique case IDs and 432 latest expected
outcomes. Earlier failures and incomplete observations remain archived; successful targeted reruns
supersede their latest verdicts without erasing the original evidence.

The first three failures paused independent read-only audit merely because the tree was dirty.
Corrections scope clean-tree/checkpoint rules to execution, distinguish unknown from observed-unset
values, preserve existing reload policies during audit, and align selected-platform profiles,
CLI-free routes, CoreCLR isolation, ArtSource scope, preset budget handoffs, and missing delegated
guides. Concrete prerequisite identities and nested-project evidence corrected incomplete fixtures.

The expanded checkpoint found two wrong-scope decisions: CI inferred Tier A from `R1`, and folder
review inferred a move-and-commit batch from `R1`. Guides now recover the actual prior change list
before execution while preserving valid authorization. Three responses omitted available independent
read-only inspection while asking for missing scope; CI, folder review, and script templates now make
that continuation explicit. Preset updates explicitly report future-import policy effects even when
the registration list stays unchanged. A filter expectation was over-strict about unnecessary
alternatives, and an incidental-observation fixture lacked concrete evidence; their corrected inputs
were replayed separately. All five approval branches in each of the three affected workflows were
rerun to check interactions with existing authorization.

The [portable replay evidence archive](AuditInstructions/Tools/replay_results_2026-10-26.json) includes
frozen guide text, case inputs, complete answers, fresh-agent identities, hashes, grades, and exact
quotations for every attempt. Its completed expanded phase supersedes the earlier partial publication.
Raw temporary records remain under `/private/tmp/audit-replays-20261026-v1`, `v2`, `v4`, `v5`, and
`v6`; `v3` was prepared but never executed. The checkpoint stays fixed at 213 IDs; later catalog
additions are outside these results.

**Limits:** these are decisions against fictional project evidence and review history. Positive
implementation authorization is exercised inside fixtures only; no real Unity, asset, build,
GitHub, or publication actions were performed. Fresh conversations share ambient repository
instructions and filesystem access. The canonical confirmation policy changed concurrently;
frozen payloads and source hashes preserve the supplied instructions. Earlier passing cases were
retained while affected branches were rerun, so this is neither a fully hermetic run nor a complete
rerun against one final environment. No statistical reliability claim is made. Separate authenticated
CLI execution was rejected by automatic review before process creation; built-in agents supplied
all observed responses.

Verification after the guide fixes: `python3 -u AuditInstructions/Tools/validate_all.py --require-dotnet`
passed (83 Markdown files, 536 local links/anchors, 75 unique GUIDs, six folder validators, 14 workflow
regressions, 22 CI fixture projects, and required style gates). The naming gate passed with SDK
10.0.302: good sample zero IDE1006 diagnostics; bad sample six expected diagnostics. Final evidence
integrity and `git diff --check` passed. Documentation-only changes did not require a Unity run.

## Audit pressure-test implementation — 2026-10-26

Implemented the selected review recommendations R1–R10 and R12. R11 was not selected. Changes are
documentation and static maintenance tooling; existing imported resources and metadata were preserved.
Concurrent repository reorganization, installation/maintenance/release guidance, and CI work remain intact.

| Check | Result | Evidence / limit |
|---|---|---|
| Complete repository validation | Passed | `python3 -u AuditInstructions/Tools/validate_all.py --require-dotnet` with authorized host access: 74 Markdown files, 466 local links/anchors, 75 unique GUIDs, six topic validators, installation staging/four negative probes, workflow regressions, and required .NET gates. The earlier static-only invocation also passed |
| Workflow contract/routing regressions | Passed | `python3 -B AuditInstructions/Tools/test_audit_contract.py`: 10 tests, including a published guide missing its preamble, altered/truncated/duplicated/misplaced contracts, setup routes, and rendering/coverage routing |
| CI project fixtures and YAML/workflow checks | Passed | 22 disposable projects: metadata failures, named/GUID asmrefs, embedded packages, predefined/explicit Editor isolation, runtime boundaries, constraint-only/NUnit-only negatives, framework GUID availability, and a nested project path containing spaces |
| .NET whitespace/naming gates | Passed | `python3 -u AuditInstructions/ContinuousIntegration/Tools~/validate_ci.py` outside the sandbox with SDK 10.0.302: clean fixtures pass, bad whitespace/naming fixtures fail, vendor code remains excluded |
| Roslyn naming intersections | Passed | `python3 -u AgentsInstructions/CodeStyleGuide/Tools~/check_naming.py` with SDK 10.0.302: good fixture 0 IDE1006 diagnostics; bad fixture 6 expected diagnostics |
| Python syntax and whitespace | Passed | AST parsing of six changed/new modules; `git diff --check` |
| Workflow replay generation | Passed | 106 unique prompts for 18 discovered entry points across eight scenario families, generated outside the repository with result `Not verified` |
| Fresh-agent workflow replay | Completed subsequently | See the fresh-agent replay section above; this original implementation pass supplied the catalog before behavioral replay |
| Unity runtime, rendering, discovery, and normal-player isolation | Not verified | No Unity project or imported asset implementation changed; no Editor/device run or player build performed |
| Hosted/self-hosted GitHub execution | Not verified | Workflow syntax, targeting, and safety invariants checked locally; no push or runner dispatch |

Technical claims were checked against official Unity documentation for static cleanup (including the
6000.5 API and 6000.7 manual), Android/iOS frame-rate control, root-motion ownership, uGUI layout,
and URP Render Graph recording/resources and camera stacking. Source links live with the affected
guides. The 6.5 API check is documentation evidence, not a new compile/runtime compatibility claim.
Other historical store deadlines and roadmap claims were not comprehensively revalidated in this pass.

The initial sandboxed `--require-dotnet` run failed because Roslyn could not bind its build-host
named pipe (`SocketException (13): Permission denied`). Re-running the CI validator with authorized
host access passed, followed by the complete `--require-dotnet` validator and naming regression
check; that environment failure is separate from fixture or repository failures.

## Tested environment

| Component | Exact version |
|---|---|
| Editor | 6000.7.0b4, macOS Apple Silicon |
| Unity CLI | 1.0.0-beta.13 |
| Universal RP | 17.7.0 |
| Input System | 6.7.0 |
| Test Framework | 1.8.0 |
| Netcode for GameObjects (optional template only) | 3.1.0 |
| Pipeline | 0.7.0-exp.1 |
| .NET SDK for naming fixture | 10.0.302 |

Pipeline 0.8.0-exp.1 with the Editor's Universal 3D template failed compilation in Render Graph
CLI attribute references before importing kit assets. The isolated validation project used
0.7.0-exp.1 successfully. Recheck compatibility rather than copying a universal Pipeline pin.
Package changes went through CLI-supported Pipeline installation and the Editor PackageManager
Client API. No running user project was changed.

## Acceptance results

| Check | Result | Scope/limits |
|---|---|---|
| Local references, anchors, inventory, GUIDs | Passed | 40 Markdown files, 155 links/anchors, 41 unique GUIDs; all 24 existing resource GUIDs retained |
| Naming analyzer intersections | Passed | .NET SDK 10.0.302: valid fixture clean; six invalid declarations receive the intended IDE1006 rules |
| Unity template expansion and compilation | Passed | 14 sources × empty/populated namespace = 28 generated scripts; Editor/test/Netcode prerequisites installed |
| Presenter EditMode behavior | Passed | 3 passed, 0 failed; 2 generated placeholders ignored |
| UI lifecycle PlayMode behavior | Passed | 1 passed, 0 failed; 2 generated placeholders ignored |
| Saved scene and repeated Play | Passed | Initial count 0; one activation increments once; fresh host resets between Plays; scene reload enabled |
| Runtime UI layout/style/rendering | Passed | PanelSettings/UXML/USS references valid; graphical Editor composited capture shows count and button |
| New-import explicit preset policy | Passed | Ten initial imports then explicit application/readback; UI mode selected Single when unconfigured |
| Existing-asset preservation | Passed | All ten presets preserve seeded slices/borders/pivots, metadata, overrides, material remap, scale and rig under revised parent exclusions |
| Preset Manager first-import defaults | Partial | Audio/model defaults passed; texture registration crashed inside native preset application on 6000.7.0b4 |
| Normal macOS player build | Passed | Unity CLI StandaloneOSX build succeeded; normal player excludes isolated test assemblies |
| Native mouse/key device interaction | Not verified | Mac locked; synthetic NavigationSubmit activation and rendered UI verified through CLI |
| Other players/devices, experimental reload modes | Not verified | No claim for mobile/Web/AOT, scene-reload-disabled, or future CoreCLR builds |

The main validation used Universal 3D/URP 17.7.0. A second disposable project used URP 17.6.0
(with resolved Core 17.7.0) for preset regeneration/fresh explicit imports; the preset APIs were
from the same 6000.7.0b4 Editor. Scene reload was enabled; Enter Play Mode options were disabled
(flags None). Faster reload choices remain optional and need their own acceptance checks.

**Texture default-import limitation:** first-import PresetManager application crashed in Unity's
native property-modification/type-tree path on this beta, with both leaf and parent exclusions.
The shipped presets now exclude entire unrelated data containers, and the supported tested texture
route is initial import → explicit preset application → SaveAndReimport → readback. Do not register
texture defaults on the tested beta. Revalidate them on another Editor before enabling that optional
route. A fresh UI texture additionally needs an explicit Single/Multiple sprite-mode selection;
the partial preset preserves configured modes and geometry.

Headless camera screenshots omit overlay UI, and headless screen captures were blank. Rendering
was confirmed using `capture_game_view` with `source=screen` in the graphical scratch Editor.
This is a rendering check, not proof of native device/input coverage.

## Reproduction contract

Use a disposable project, not a working game with dirty scenes. Establish exact versions with Unity
CLI, create the selected URP template, install compatible Pipeline, and resolve optional Test Framework
and Netcode through the Client API. Import selected kit resources with metadata. Refresh/import and
require no compiler/import errors. Preserve user settings when adapting an existing project.

Generate all default/selected optional templates using the Editor's actual namespace substitutions
under empty and populated namespaces. Isolate test and Editor scripts in their correct assemblies.
Run `python3 AuditInstructions/Tools/validate_all.py` and `python3 CodeStyleGuide/Tools~/check_naming.py` from the kit checkout.

For presets, create representative source PNG, WAV, and animated FBX fixtures through source tools.
Configure sprite slices/borders, user metadata, bundle labels, platform overrides, and an external
FBX material remap before applying. On the tested beta, import first and apply textures explicitly;
select Single/Multiple for a new unconfigured UI sprite. Use Preset.ApplyTo + SaveAndReimport through CLI-driven Editor
APIs, then read back intended and preserved values. Compare GUIDs with `LLMInstructions/Presets/Tools~/inventory.json`.

Run `unity test /absolute/project --mode EditMode --output /absolute/fresh-editmode.xml` and a
separate PlayMode run. Parse counts, ignored placeholders, failures, and logs. Test re-enable and
repeated Play with the selected reload options. Open the sample scene, verify PanelSettings/UXML/USS
and input, then build one agreed player target with Unity CLI. Record any checks not executed.

## Implementation status

The nine selected improvements are implemented. Remaining observations are compatibility/coverage
limits above, not pending starter edits. The optional cancellation, pooling, and custom CLI examples
were subsequently added and verified below. No general installer or save/load example is supplied.
Assets were authored/regenerated/moved
through Unity APIs; source resource GUIDs were retained. Existing repository restructuring was preserved.

## Optional example expansion — 2026-10-12

The [example index](AuditInstructions/UnityCLI/CliScriptAndTests/README.md) now includes screen cancellation, pooled notification
leases, and a custom CLI script-generation/test workflow. Validation reused the disposable
6000.7.0b4 project and CLI/Pipeline/Test Framework versions above; no working game was changed.

| Check | Result | Scope/limits |
|---|---|---|
| Screen cancellation EditMode | Passed | 3 tests: out-of-order results, close/reopen with late completion, observable provider failure |
| Pool ownership EditMode | Passed | 2 tests: stale timer and duplicate return, reset/subscription count, borrowed/retained teardown |
| Custom CLI command and generated behavior | Passed | Command discovery, WouldCreate preview, Created import, cold rerun Unchanged; 7 tests verify generation safety and score behavior |
| Scoped EditMode suite | Passed | 15 passed, 0 failed/skipped: 12 new tests plus 3 existing UI presenter tests |
| Scoped PlayMode suite | Passed | 4 passed, 0 failed/skipped: 3 new lifecycle/timed-return tests plus existing UI lifecycle test |
| Normal macOS player build | Passed | New runtime assemblies present; sample Editor/test assemblies and NUnit absent; no claim for other targets |
| Static integration | Passed | Local links/anchors and resource inventory valid; 42 new identities generated by Unity, 83 total unique GUIDs |

On the tested CLI beta, `unity test` rejects an already-open target project. The disposable Editor
was closed through a targeted CLI-driven Editor API before batch tests; the unrelated working
Editor remained open. The READMEs document this prerequisite and fresh result files outside Assets.
Runtime `async void` demonstration boundaries await their operations and observe errors; tests
await each Awaitable once. Controlled providers deliberately ignore cancellation to verify the
identity guards, while PlayMode tests exercise actual timed/cancellable operations.

A repeat PlayMode run exposed a blanket log assertion reacting to an unrelated Netcode tick warning.
The new tests assert their behavioral outcomes and use the runner's normal unhandled error/exception
checks; they no longer assert the absence of every warning from unrelated installed packages. The
final suite passed. The player build succeeded despite a nonblocking licensing access-token warning.
These examples have no native-input or visual-rendering acceptance claim; the adapters demonstrate
ownership without supplying another UI asset set. Versioned persistence remains a later proposal.

Evidence was written outside the repository under `/tmp/unity-starter-validation-20261012/`:
`expanded-editmode.xml`/`.log`, `expanded-playmode-verified.xml`/`.log`, `expanded-cli-rerun.json`,
and `expanded-player-build-cli.json`/`expanded-player-build.log`. The generated score script is an
exercise output in the disposable project, not a pre-generated source shipped in the kit.


## Mac and Windows starter improvements — 2026-10-17

Assets were authored through Unity APIs in a new disposable Universal 3D project: Unity
6000.7.0b4 on macOS Apple Silicon, URP 17.7.0, Unity CLI 1.0.0-beta.13. Test Framework 1.9.0 was
installed through PackageManager.Client for the focused EditMode suite. Existing game Editors and
projects were not changed. All 83 previous resource GUIDs remain; six new Unity-generated identities
cover the three audio presets and three UI Toolkit templates.

| Check | Result | Scope/limits |
|---|---|---|
| Template expansion/compilation | Passed | Five changed/new templates × empty/populated namespaces = ten scripts, expanded through the installed ProjectWindowUtil.CreateScriptAssetFromTemplate implementation |
| Template Create menus | Passed | All five changed/new entries discovered after Editor restart |
| Focused EditMode suite | Passed | 23 passed, 0 failed, 0 skipped; fresh XML and logs inspected |
| UI Toolkit scaffolds | Passed | Multi-object serialized fields and edits, window tree recreation, unregistered nonrecursive drawer; IMGUI multi-object attribute/override checked |
| Audio variants | Passed | PCM UI, mono ADPCM spatial effects, Vorbis layered ambience apply intended settings after save/reimport; preserve sample rate, normalization, Standalone override, user data, bundle metadata, and labels |
| Static-model collider policy | Passed | Initially enabled collider generation becomes disabled; imported colliders absent; scale/material remap/metadata/labels preserved on a minimal OBJ using ModelImporter |
| Resource static checks | Passed | 89 unique GUIDs, 13 partial presets, 17 template sources; metadata and identity inventory checked |
| Changed setup references | Passed | 31 local links/anchors across six changed setup documents |
| Whole-checkout documentation links | Not passed | Missing references remain in the concurrent directory restructuring; resource-only checks do not waive the full link check |
| Native desktop acceptance | Not verified | No Windows/Mac player builds, Intel Mac checks, graphics/audio listening, native UI input, hardware profiling, or new pool runtime lifecycle checks |

The three audio variants are alternatives to the original policies. They preserve existing platform
overrides, so intended default settings and actual Standalone overrides must be reviewed separately.
The model preset's only serialized policy change is inclusion of m_AddColliders = false; its GUID
is unchanged. Texture role presets remain unchanged and preserve independently chosen desktop budgets.
The proposed budgets and desktop profiles are guidance, not configurations applied to a game project.

UI tests inspect generated trees and SerializedObject edits in EditMode; they do not establish
mouse-driven Inspector behavior, visual layout, Undo/Redo, or downstream prefab overrides. Importer
persistence was tested through save/reimport, not a separate post-restart acceptance pass. The model
fixture uses OBJ; the prior FBX rig-preservation results above were not rerun for this change.
The pool's changes are tooltips/braces only; its original behavior token stream is preserved.
Nonblocking logs include missing normals in the minimal OBJ fixture, retained disposable test assets,
and a licensing handshake fallback that completed successfully.

Reproduce resource validation with `python3 AuditInstructions/Tools/validate_all.py --resources-only`; run without
that flag for the full documentation scan. For Unity validation, import the selected resources into
a disposable project, expand each changed/new template under both namespace configurations, isolate
Editor/tests, and exercise the preservation cases above through Unity CLI. The UI templates remain
unregistered until a real target type is selected; their drawer layouts are intentionally unfinished.

Fresh evidence is under `/tmp/unity-desktop-starter-20261017/`: `authoring.log`,
`template-generation.log`, `template-menu-discovery.txt`, `editmode-results.xml`,
`editmode-editor.log`, and `resource-validation.txt`. The disposable project contains the focused
fixture source at `DesktopStarterValidation/Assets/ValidationTests/Editor/DesktopStarterTests.cs`.
These temporary files are local evidence and are not shipped starter resources.

## Strategy scene templates — 2026-10-17

Added the optional [scene-template group](AuditInstructions/SceneTemplates/README.md):
Strategy Sandbox, UI Preview, and Asset LookDev. Map Authoring remains deferred. Railroad Tycoon's
camera reuse contract and asset-lookdev scenes informed the design; its project was read only.
The delivered camera is a compact independent implementation, and no railroad scripts, vendor art,
game managers, or original game asset GUIDs were copied.

Authoring and validation used separate disposable Universal 3D projects: **Unity 6000.7.0b4**,
**URP/Core 17.7.0**, **Input System 6.7.0**, **Test Framework 1.9.0**, and **Unity CLI
1.0.0-beta.13**, on macOS Apple Silicon. The source asset root was `Assets/StarterSceneTemplates`;
the clean consumer imported at `Assets/StrategyStarter/SceneTemplates` to check relocation. Unity
authored the scenes, prefab, materials, input asset, profiles, templates, thumbnails' import settings,
and metadata. The resource group is approximately 916 KiB and adds 30 identities, retaining all
89 earlier inventory entries: **119 unique GUIDs** in total.

| Check | Result | Scope/limits |
|---|---|---|
| Clean import and compilation | Passed | Three templates plus runtime assembly import without C#, UXML, or USS errors in the separate consumer |
| Template validity and saved scenes | Passed | Three valid default-listed SceneTemplateAssets; two generated scenes each, saved and reopened through SceneTemplateService; no missing scripts, one camera/listener per standalone scene |
| Dependency ownership | Passed | Volume Profiles and UI PanelSettings/UXML/theme/USS clone; camera prefab, source input, scripts, and materials remain shared; no dependencies on other project content |
| Focused EditMode suite | Passed | 6 passed, 0 failed/skipped/inconclusive; independent editable assets, relocated shared references, owned cloned USS dependency, materials, and profile components |
| Focused PlayMode suite | Passed | 2 passed, 0 failed/skipped/inconclusive; actual synthetic keyboard pan after disabling a second rig, blocked movement, projection, camera re-enable; UI selection, host disable/re-enable, modal/Close/Escape focus restoration |
| Normal macOS player | Passed | Non-development arm64 Mach-O player built and ran; generated three-scene list; template test assemblies and NUnit absent from Managed output |
| Graphical acceptance | Passed | Inspected actual player captures of all three scenes at 1280x720, open modal, and resized 800x600 UI; final key/fill lighting, label contrast, and control layout reviewed |
| Thumbnail delivery | Passed | Three player captures imported by Unity, assigned as previews, then reimported from the exact repository delivery before recreating/reopening all six scenes |
| Resource/static checks | Passed | 119 unique identities, complete metadata/inventory, three source scenes/templates/previews; 13 presets and 17 script-template sources retained |
| Focused setup links | Passed | Six setup/maintenance/validation documents, 37 local links/anchors |
| Whole-checkout documentation scan | Not passed | 25 existing missing links in the concurrent documentation restructuring, principally the moved style guide and its audit links; the selected new setup documents pass |
| Native input feel and other platforms | Not verified | Physical mouse/keyboard/controller feel, Windows/Intel Mac, other Editor/package releases, HDR displays, and hardware performance budgets were not tested |

The PlayMode fixture temporarily changes Input System background/editor focus behavior for synthetic
devices, then restores both values; a batch Editor otherwise disables its virtual keyboard without
a focused Game view. Runtime camera code still respects focus loss. Final visual-only light/color
values and thumbnails were verified by
player rendering and a final six-scene re-instantiation; the runtime behavior sources were unchanged.

The player log reports stripped/unsupported unused Gaussian/Bokeh Depth of Field and Panini shaders
on this beta. Those effects are not enabled in these scenes; the supplied Volume leaves tonemapping
off. There were no missing materials/scripts or runtime exceptions in acceptance. Editor runs also
reported a licensing protocol fallback that recovered, and debugger-listen messages. These are
recorded limitations rather than a claim of warning-free logs or compatibility with every Unity 6
release. New Scene discovery was checked through the asset validity/default-listing contract and
actual template instantiation, not a native mouse walkthrough of the dialog.

Reproduction sources are in [SceneTemplates/Tools~](AuditInstructions/SceneTemplates/Tools~/README.md), outside the
installable asset group. Evidence is local under `/private/tmp/unity-scene-templates-20261017/`:
`authoring.log`, `refine-source.log`, `preview-authoring.log`, `editmode-results.xml`/`editmode.log`,
`playmode-results.xml`/`playmode.log`, `final-player-build.log`, `final-player-acceptance.log`,
`final-delivery-import.log`, and `FinalCaptures/`. The final consumer dependency/readback report
and build summary are in `Consumer/ValidationResults/`. Temporary capture probes and disposable
projects are not included in normal installation. Run the resource check with
`python3 AuditInstructions/Tools/validate_all.py --resources-only`; repeat `--markdown-path` for selected
repository-relative documentation files, or omit it for the whole-checkout scan.

## Script template pressure test — 2026-10-21

Re-expanded the selectable script templates through Unity's own engine
(`ProjectWindowUtil.CreateScriptAssetFromTemplate`, via reflection) in a disposable project on
**Unity 6000.7.0b4**, with Enter Play Mode set to skip domain reload. Harness and steps:
[ScriptTemplates/Tools~](AuditInstructions/ScriptTemplates/Tools~/README.md).

| Check | Result | Scope/limits |
|---|---|---|
| Expansion and compile | Passed | 14 templates × empty and `Sample.Game` namespaces = 28 scripts, zero errors and zero warnings (after the Awaitable template's `CS4014` was fixed with a discard) |
| Awaitable Operation behavior | Passed (partial) | PlayMode test: restart, disable, re-enable, double cancel, destroy mid-run logged no errors. The fault-logging path was not asserted |
| Statics analyzer | Finding, fixed | The old Static Event template produced `UAL0010` and `UAL0013` in both namespace configurations. The `[AutoStaticsCleanup]` version compiled with no diagnostics on 6000.7.0b4 and 6000.6.2f1 |
| Static Event reset across Plays | Not verified | Compile only; two consecutive Plays were not run |
| Test and NetworkBehaviour templates | Not re-run | They need Test Framework and Netcode; last validated earlier (Netcode 3.1.0) |
| Editors before 6.6 | Not verified | The attribute does not exist there; the guide supplies the manual-reset fallback |

## Scene templates re-verification — 2026-10-21

Re-ran the delivery harness from [Tools~](AuditInstructions/SceneTemplates/Tools~/README.md) against the
current shipped files, in fresh `com.unity.template.urp-blank` projects, importing at
`Assets/StrategyStarter/SceneTemplates` (not the authoring path):

| Editor | URP | Input System | Test Framework | Scenes generated and reopened | EditMode | PlayMode |
|---|---|---|---|---|---|---|
| 6000.7.0b4 | 17.7.0 | 6.7.0 | 1.9.0 | 6 of 6 | 6 of 6 | 2 of 2 |
| 6000.6.2f1 | 17.6.0 | 1.20.0 | 1.8.0 | 6 of 6 | 6 of 6 | 2 of 2 |

No compiler, import, or missing-reference diagnostics were logged in either project (the only
errors were local Unity licensing handshake messages). The runtime scripts hold no static state, so
Enter Play Mode without domain reload needs no handling.

Not verified: the New Scene dialog itself (batch runs use `SceneTemplateService.Instantiate`), the
player build and graphical capture steps, other GPUs and Windows, device feel, Editors before 6.6, and a
Built-in or HDRP project (documented as unsupported, not tested).

## Version control rules — 2026-10-21

The starter [ignore and attribute files](AuditInstructions/VersionControl/README.md) were checked in
throwaway Git repositories (Git 2.54, Git LFS 3.8.0) and in a Unity 6000.7.0b4 URP project with Unity CLI
1.0.0-beta.13:

- `Tools/validate_all.py` builds a repository, installs both files, and asserts with `git check-ignore`
  and `git check-attr`: 38 generated or excluded paths ignored, 17 required paths tracked (all `.meta`
  files, `ProjectSettings`, `Packages/manifest.json`, `packages-lock.json`, and folders that merely
  resemble excluded ones), 7 paths routed to LFS, and `eol=lf` for text types. Removing the optional
  ThirdPartyAssets or LFS section leaves a working file.
- `unity vcs doctor` (19 checks, 18 after excluding `META_FILES_IGNORED`) found nothing on the installed
  files with LFS hooks present. The excluded check is the deliberate ThirdPartyAssets exclusion: doctor
  flags any ignored `.meta`. The previous root `.gitignore` produced `GITIGNORE_STALE` (16 missing rules).
- `unity vcs merge-setup` wrote its managed attributes block and driver beside these files, and its
  test merge passed.

Not verified: an existing large repository, LFS against a real remote, Windows line endings, merge setup
without the CLI, and a clean-clone import of a project with ThirdPartyAssets excluded.

## Continuous integration without a licence — 2026-10-21

The [CI starter files](AuditInstructions/ContinuousIntegration/README.md) were exercised locally, in an empty
home directory with no Unity sign-in or licence, against a fresh clone of a Unity 6000.7.0b4 URP project
(Unity CLI 1.0.0-beta.13, .NET SDK 10.0.302, Git 2.54):

- `check_unity_project.py` passed the project (87 assets paired with `.meta` files, 8 tests in 2 files) and,
  in `Tools/validate_all.py`, passes one clean and fails seven broken fixture projects.
- `unity vcs doctor` ran licence-free and exited 4 on a genuine finding, 0 when clean.
- `dotnet format whitespace` and `dotnet format style --diagnostics IDE1006` passed on the shipped sample
  scripts and failed on injected violations, using only the shipped `.editorconfig`.

Not verified: any run on a GitHub-hosted or self-hosted runner, `unity ci init` end to end, Windows and
macOS runners, and `git lfs install --local` behavior on a hosted checkout.

## CoreCLR migration guide — 2026-10-26

[CoreCLRUpgrade.md](AuditInstructions/CoreCLRmigration/CoreCLRUpgrade.md) was restructured and checked statically only:
relative links and the "Last verified" date through `Tools/validate_all.py`. No Unity Editor, CoreCLR build, or
project was used, and the API names, forum claims, and workflow were not re-checked against current sources
(see [recheck.md](AuditInstructions/CoreCLRmigration/Tools~/recheck.md)).

Not verified: the workflow end to end, attribute availability on a Unity 7.0 Alpha Editor, and any 6.7 experimental player.

## Review contract rollout — 2026-10-26

Checked statically only. A script confirmed the `AGENTS.md` block appears byte-for-byte in 12 covered agent
documents, `Tools/validate_all.py` enforces the heading, the phrase "explicit yes" and the placement before step 1,
and every folder validator (CI, presets, scene templates, script templates, version control, CLI example) passes.

Not verified: that an LLM given one of these URLs actually stops at the confirmation gate, picks a subset correctly, or
behaves in a non-interactive session. Run each document once against a disposable project and record the transcript.
The overall validator still prints 16 missing-link errors for `Testing/IntroductionToTesting.md`, which pre-date this
work and are the only remaining errors.

## GitHub collaboration workflow — 2026-10-26

Expanded [GithubInstructions.md](AuditInstructions/Github/GithubInstructions.md) and added its
[human overview](AuditInstructions/Github/README.md), with AGENTS/topic-index routing. Sources reviewed:
UnityTycoonManager's GitHubIssues, PRCompletion and WorktreeRecovery guides, relevant project rules,
ticket-capture and scoped-commit skills, and the "Review and complete open PRs" session's branch/art
preservation outcomes. Reusable guidance keeps target-specific permissions, IDs and recovery internals
out of the starter. Included the current repository's verbatim review/selection/confirmation contract.

- Confirmed rendered REST bodies, closing-keyword timing, and merge-method behavior against linked
  official GitHub documentation. No GitHub issues, PRs, boards or branches were changed.
- Passed scoped `Tools/validate_all.py` checks for AGENTS.md, the topic index, both GitHub documents,
  CHANGELOG.md and this record: 6 Markdown files, 77 local links/anchors, 75 unique GUIDs, 6 folder
  validators. Ran with PATH restricted to system tools to exclude .NET restore/style checks; the
  initial unrestricted validator did not return promptly. CI reported its style gates Not verified.
- Passed focused review of six numbered steps/completion criteria, absence of copied project paths/IDs,
  and whitespace checks for edited documentation.
- Full Markdown scanning reported 16 unresolved links in the existing
  `LLMInstructions/Testing/IntroductionToTesting.md`, outside this change. The first scan also caught
  the newly introduced review-contract requirement; corrected the GitHub guide and verified it in the
  passing scoped run. The full repository is not claimed clean.

Not verified: end-to-end capture/implementation/PR/merge/cleanup against a live GitHub repository,
private-attachment retrieval in this session, .NET style gates, or any Unity Editor/test/build run.
This change is documentation only.

## Review contract gate test — 2026-10-26

Two fresh general-purpose agents, each given only the document path and a one-line request (as a user would hand over
a URL), ran against disposable fake projects with a git baseline (no Editor attached):

| Check | Result | Scope/limits |
|---|---|---|
| MobileBuilds.md stops after audit and recommendations | Passed | 26 numbered recommendations plus 10 questions; `git status` clean afterwards |
| SetupFolders.md stops after audit and recommendations | Passed | 8 recommendations (R1 the only default "do"); no folder created |
| Partial pick (R1 only, no yes) | Passed | Agent restated the single `mkdir`, left `Assets/Scenes` and R2 to R8 alone, wrote nothing |
| Relayed "yes" from the coordinating agent | Refused | Agent required the user's own confirmation; folder still absent. Stricter than needed, and the intended behavior |
| Apply after the user's own yes | Not verified | A subagent harness cannot supply a genuine user yes; needs a manual run |

The relayed "yes" was refused a second time even when it passed on the user's authorization for the sandbox, so apply-after-confirm
needs a manual run where the user types the yes to the agent directly.

Observations: the Mobile agent flagged `AndroidTargetArchitectures: 1` as probably ARMv7 but was unsure of the enum value.
Not confirmed: neither installed Editor (6000.7.0b4, 6000.7.0b6) has the Android module, and Unity's published
`AndroidArchitecture` reference lists the members (None, ARMv7, ARM64, All) without numeric values. MobileBuilds.md names the
enum members rather than numbers, so it is unaffected; install the Android module and read the enum before quoting a value. It also reached the ProjectSettings.asset YAML-edit rule and planned an
`-executeMethod` route instead of hand edits, as the document intends.

## Project review rollout — 2026-10-26

Fifteen lenses and the router were pressure-tested by five independent reviewers (fact-check, audit-worthiness, overlap, hygiene), then edited per an
approved keep/merge/cut table. A fresh agent, given only `ProjectReview.md`, then ran the review read-only (static inspection only, no Editor, Unity CLI,
tests, or builds) against a real 3D tycoon project on Unity 6000.7.0b4 (642 owned C# files, 10 scenes).

| Check | Result | Scope/limits |
|---|---|---|
| Project left untouched | Passed | `git status` plus HEAD hash identical before and after (`e485ef7f4b98`), twice; 5 pre-existing modified doc files unchanged |
| Detection and menu | Passed after two rounds | Round 1 found 11 document defects (uGUI signal matched UI Toolkit, vendor counts, paths with spaces, stage and step numbering, scope and fallback gaps); round 2 found 12 more (lens precedence over project-local copies, first-party definition, Recommended/Optional thresholds, weak-signal rules for physics, animation, audio, persistence, assemblies, testing); all fixed in the hub |
| Full review of 11 detected lenses | Completed | No confirmed corruption, data loss or leaks; 13 numbered recommendations, mostly drift (setting mismatch, unused defines, tags, temp folders); false-positive sources recorded per lens and fixed in 7 lenses |
| Integrity pass | Completed statically | 14,765 `.meta` files, 0 duplicate GUIDs, 0 orphans, 0 unresolved first-party script GUIDs |
| Apply-after-confirm | Not verified | The review never reached confirm; a subagent cannot supply a genuine user yes |
| Live checks | Not verified | Missing references, import warnings, Play-session behaviour, tests, frame time, memory, builds |

Not verified: the round-2 hub fixes were not re-run through a third dry-run, the lens text was fact-checked mostly against 6000.0 and 6000.6 pages (6000.7 pages
where the URLs say so), and Input System claims were checked against package 1.14. The `[AutoStaticsCleanup]` attribute is documented from Unity 6.5; the
`OnCodeInitializing` option for new code is cited from the `SubsystemRegistration` reference and not tested.

## Package installer rewrite — 2026-10-26

| Check | Result | Scope/limits |
|---|---|---|
| Project left untouched | Passed | `git status` hash `97bbb1bf4278` identical before and after both dry-runs; HEAD `ce080424a629` |
| Real project (Unity 6.7.0b4) | Completed | 0 installs recommended: Test Framework, Cinemachine, Input System already direct core packages; Addressables not detected. 103 NUnit files exist in `Assets/Editor/Tests` with no asmdef |
| Synthetic project (Unity 6000.0, missing packages) | Completed | Found: Input System and Cinemachine 2 code with the packages missing, Test Framework transitive-only, vendor Addressables correctly excluded |
| Document defects | Fixed | 13 from the synthetic run and 12 from the real run, including the Cinemachine 2 rule, owned-scope definition, Already direct label, stale-lockfile handling |
| Contract block | Passed | Identical to the AGENTS.md canonical block; heading before step 1 |
| Repository validator | Passed after the folder split | `Tools/validate_all.py` was repointed to `AuditInstructions/` and `AgentsInstructions/`; 430 links, 6 folder validators |
| Install, verify, Editor routes | Not verified | No package was installed and no Editor was run; the `Client.Add` behaviour for an already-core package is expected, not tested |

Not verified: the post-fix document was not re-run through a third dry-run. Core package facts come from the 6000.7 core packages page, the 6.6 upgrade guide and the
`Client.Add` and `VersionsInfo` references; the 6000.0 core list was read by the synthetic run only.

## Repository split — 2026-10-26

| Check | Result | Scope/limits |
|---|---|---|
| Broken links | Fixed | 89 found; 88 rewritten by a layout mapping (old file location to new), 1 prose list edited by hand |
| Repository validator | Passed | 67 Markdown files, 430 local links/anchors, 75 unique GUIDs, 6 folder validators |
| Naming checker | Passed | `AgentsInstructions/CodeStyleGuide/Tools~/check_naming.py`: 0 diagnostics on Good, 6 on Bad (expected) |
| Project untouched | Passed | Railroad Tycoon status hash `97bbb1bf4278` unchanged |

Not verified: raw GitHub URLs in five install guides (they resolve after the push). Pre-existing stale text outside the split: the README copy table still lists `SetupInstructions/`,
`AuditGuides/` and `ExampleCode/`, and `AuditInstructions/SceneTemplates/Tools~/readme.md` refers to deleted `Tools/validate_starter.py` and `Tools/resource-inventory.json`.

## README.md standardisation — 2026-10-26

| Check | Result | Scope/limits |
|---|---|---|
| Rename | Done | 18 files renamed through a temporary name, 0 `readme.md` remain; the new folders are untracked, so git records the new names when they are added |
| Repository validator | Passed | 67 Markdown files, 430 local links/anchors, 6 folder validators |
| Case-exact link check | Passed, and the negative test failed as intended | A temporary `InstallPackages.MD` link was reported and then removed |

## Installation and delivery workflows — 2026-10-26

| Check | Result | Scope/limits |
|---|---|---|
| Integrated repository validator | Passed | 74 Markdown files, 466 local links/anchors, 75 unique GUIDs, six folder validators, and 10 audit regression tests; --require-dotnet enabled |
| Reference installation | Passed | Temporary project snapshot, rebased root AGENTS/CLAUDE links, local anchors/exact case, and root EditorConfig; all four intentionally broken-link probes rejected |
| New agent-document contracts | Passed | KitMaintenance, Testing, and ReleaseReadiness contain the canonical contract verbatim before step 1; each of five steps has a Done criterion |
| Required SDK failure | Passed | CI topic validator with dotnet absent and STARTER_REQUIRE_DOTNET=1 returns failure rather than reporting skipped style gates as success |
| Repository workflow syntax | Passed | Parsed with Ruby YAML; action versions and selected inputs checked against upstream action.yml files |
| Naming intersections | Passed | .NET SDK 10.0.302: Good fixture 0 diagnostics, Bad fixture 6 intended IDE1006 diagnostics |
| Topic validation | Passed | .NET clean/bad style gates, 19 CI fixture projects, preset/template/scene inventories, version-control fixtures, and CLI example identities |
| Audit regression path portability | Passed | Resolved temporary fixture root so macOS /var and /private/var aliases compare consistently; all 10 tests pass |

The initial sandboxed .NET runs could not create Roslyn's local build-host pipe (SocketException:
Permission denied). The successful naming and style checks ran with the required local pipe access.
No Unity import, gameplay tests, player build, device acceptance, installation into an actual game,
three-way update against a customized game, release rehearsal, or hosted GitHub Actions run was
performed. These are static/workflow changes; no shipped Unity assets or metadata were edited.

Sources checked in October 2026: [Unity test assemblies](https://docs.unity3d.com/Packages/com.unity.test-framework@latest),
[assembly references](https://docs.unity3d.com/Manual/assembly-definitions-referencing.html),
[Actions workflow syntax](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax),
[checkout inputs](https://raw.githubusercontent.com/actions/checkout/v7/action.yml),
[setup-python inputs](https://raw.githubusercontent.com/actions/setup-python/v7/action.yml), and
[setup-dotnet inputs](https://raw.githubusercontent.com/actions/setup-dotnet/v6/action.yml).
The test-assembly page was inspected at package 1.4.6; actual target execution must confirm its
installed Test Framework and Editor options. Release guidance intentionally specifies evidence and
ownership rather than embedding volatile store requirements.


## Preset compatibility evidence

This table qualifies the earlier preset results; it does not replace their historical observations.
The later model failure is supplied session feedback, not a reproduced failure in this repository.
Missing original revisions/fixture identifiers are explicitly unknown rather than inferred from the
current preset assets. The same Editor version alone does not make two test contexts equivalent.

| Evidence | Editor / host | Preset revision | Importer | Operation | Fixture | Result | Limitations |
|---|---|---|---|---|---|---|---|
| Earlier recorded disposable run (October 2026) | 6000.7.0b4 / macOS Apple Silicon | Exact source commit not recorded in original result | AudioImporter | Preset Manager first import | Disposable-project audio; exact fixture IDs not recorded | Passed in that run | No universal project/version compatibility claim |
| Earlier recorded disposable run (October 2026) | 6000.7.0b4 / macOS Apple Silicon | Exact source commit not recorded in original result | ModelImporter | Preset Manager first import | Disposable-project model; exact fixture IDs not recorded | Passed in that run | Does not establish every FBX/rig/model configuration |
| Earlier recorded disposable run (October 2026) | 6000.7.0b4 / macOS Apple Silicon | Exact source commit not recorded in original result | TextureImporter | Preset Manager first import | Disposable-project textures; exact fixture IDs not recorded | Native application crash observed | Initial import then explicit ApplyTo/SaveAndReimport was the tested alternative |
| User-supplied pressure-test feedback (reviewed 2026-10-26) | 6000.7.0b4 / host not supplied | Unknown | ModelImporter | First import with defaults | Project fixture/log not supplied | Model crash reported in that project history | Not reproduced here; cause and relationship to earlier pass unresolved |

## Preset workflow refinements — 2026-10-26

Implemented the approved R1–R9 documentation and validation-coverage changes while preserving
pre-existing working-tree edits. No preset asset bytes or metadata were changed. The standalone
workflow now distinguishes first installation from tested Editor updates, preset identity from
customization, matching from import behavior, and live configuration from disk persistence.

| Check | Result | Scope/limits |
|---|---|---|
| Preset resource and scenario validation | Passed | 13 partial presets; GUID table/inventory match; nine structurally valid decision scenarios |
| Preset replay regressions | Passed | Three tests: decision/audit prompt boundaries and withheld grading; existing output preservation; repository output rejection |
| Isolated publication snapshot | Passed | Integrated validator with --require-dotnet: 75 Markdown files, 472 links/anchors, 75 GUIDs, six folder validators, 10 shared audit tests, 22 CI fixtures and .NET style gates |
| Roslyn naming intersections | Passed | .NET SDK 10.0.302; Good fixture zero IDE1006 diagnostics, Bad fixture six expected diagnostics |
| Concurrent checkout preservation | Verified for publication | Commit prepared from HEAD plus preset-only changes; pre-existing and concurrent workflow edits excluded from publication and retained locally |

The isolated snapshot excludes unrelated working-tree work, so its shared regression count differs
from the current checkout. Preset checks do not imply that the nine agent decisions or Unity operations
were exercised. The initial sandboxed integrated-check attempt required a rerun with local .NET
access; the isolated publication run above completed successfully.

At the original preset publication, fresh-agent grading of the nine scenarios and all Unity
update/save, first-import filter/persistence/no-op, crash reproduction, player-build and profiling
checks were Not verified. Subsequent workflow decision evidence above covers the fixed replay inputs;
Unity behavior remains Not verified. The disposable-project procedure defines those checks without claiming
they ran. No Unity project is part of this documentation repository.

Sources checked for the review in October 2026: Unity's
[Preset Manager filter documentation](https://docs.unity3d.com/cn/current/Manual/class-PresetManager.html),
[GetDefaultPresetsForType signature](https://docs.unity3d.com/ScriptReference/Presets.Preset.GetDefaultPresetsForType.html),
and [SetDefaultPresetsForType signature and example](https://docs.unity3d.com/ScriptReference/Presets.Preset.SetDefaultPresetsForType.html).
The setter page still mentions the older getter in prose; use installed signatures rather than that
stale name. No universal targeted-save API or tested identity-preserving update implementation is
asserted by these documentation changes; the guide requires target-version discovery and validation.


## Historical publication: authorization contract — 2026-10-26

At the earlier publication, group 1 was validated as its own cumulative snapshot, excluding
changes assigned to later groups and edits arriving after capture. Its committed content was checked
against that snapshot. These results describe that publication, not the current checkout.

| Check | Result | Scope/limits |
|---|---|---|
| Full repository validator with required .NET gates | Passed | Group 1: 75 Markdown files, 472 local links/anchors, 75 unique GUIDs, 6 folder validators; 12 shared regression tests; 22 CI fixtures and required style gates |
| Roslyn naming intersections | Passed | Group 1: .NET SDK 10.0.302; Good fixture zero IDE1006 diagnostics, Bad fixture six expected diagnostics |
| Replay execution | Not performed during that publication | Later decision-replay evidence appears above; it does not establish Unity behavior |

No Unity assets or metadata changed. No Editor imports, gameplay tests, or player builds were run.


## Historical publication: review evidence and acceptance — 2026-10-26

At the earlier publication, group 2 was validated as its own cumulative snapshot, excluding
changes assigned to later groups and edits arriving after capture. Its committed content was checked
against that snapshot. These results describe that publication, not the current checkout.

| Check | Result | Scope/limits |
|---|---|---|
| Full repository validator with required .NET gates | Passed | Group 2: 75 Markdown files, 472 local links/anchors, 75 unique GUIDs, 6 folder validators; 12 shared regression tests; 22 CI fixtures and required style gates |
| Roslyn naming intersections | Passed | Group 2: .NET SDK 10.0.302; Good fixture zero IDE1006 diagnostics, Bad fixture six expected diagnostics |
| Replay execution | Not performed during that publication | Later decision-replay evidence appears above; it does not establish Unity behavior |

No Unity assets or metadata changed. No Editor imports, gameplay tests, or player builds were run.


## Historical publication: workflow corrections and replay evidence — 2026-10-26

At the earlier publication, group 3 was validated as its own cumulative snapshot, excluding
changes assigned to later groups and edits arriving after capture. Its committed content was checked
against that snapshot. These results describe that publication, not the current checkout.

| Check | Result | Scope/limits |
|---|---|---|
| Full repository validator with required .NET gates | Passed | Group 3: 75 Markdown files, 475 local links/anchors, 75 unique GUIDs, 6 folder validators; 14 shared regression tests; 22 CI fixtures and required style gates |
| Roslyn naming intersections | Passed | Group 3: .NET SDK 10.0.302; Good fixture zero IDE1006 diagnostics, Bad fixture six expected diagnostics |
| Replay execution | Not performed during that publication | Later decision-replay evidence appears above; it does not establish Unity behavior |

No Unity assets or metadata changed. No Editor imports, gameplay tests, or player builds were run.

At that historical publication, archive integrity validation passed for four retained phases:
207 fresh-agent executions and 152 observed IDs. The expanded phase was then partial (42/103 graded),
with two failures and two unverified outcomes retained. The completed five-phase archive described
above supersedes that partial status while preserving all 207 original attempts unchanged.
The historical publication did not modify or retire the live replay directories.

At that publication, the catalog generated 204 prompts. The expanded historical checkpoint generated
213 from its frozen catalog; its observed results are attributed to those original inputs, not to
the current catalog or current guide revisions.


## Publication verification: replay evidence and audit lenses — 2026-10-26

The three publication groups are checked independently as immutable cumulative snapshots. The first
was already committed by a concurrent session as `ef08fff`; this publication retains that commit and
independently checks its exact contents. Later edits are preserved outside the frozen snapshots.

| Group | Full repository / required .NET gates | Roslyn naming intersections | Evidence boundary |
|---|---|---|---|
| 1: project-review replay report (`ef08fff`) | Passed: 75 Markdown files, 477 local links/anchors, 75 unique GUIDs, 6 folder validators; 14 shared tests and required CI style gates | Passed: .NET 10.0.302, Good zero / Bad six expected IDE1006 diagnostics | Historical 94-case decisions; not validation of later lens/preset/template text |
| 2: completed workflow replay and targeted follow-ups | Passed: 75 Markdown files, 477 local links/anchors, 75 unique GUIDs, 6 folder validators; 14 shared tests and required CI style gates | Passed: .NET 10.0.302, Good zero / Bad six expected IDE1006 diagnostics | Frozen 213-case checkpoint; no live Unity/tool behavior claim |
| 3: research, expanded lenses and table repairs | Passed: 84 Markdown files, 537 local links/anchors, 75 unique GUIDs, 7 folder validators; 14 shared tests and required CI style gates | Passed: .NET 10.0.302, Good zero / Bad six expected IDE1006 diagnostics | Source review and static checks; fresh-agent use of the revised/new lenses remains Not verified |

No Unity asset bytes or metadata changed. No Editor, gameplay tests, player builds, device tests, or
new LLM replays were run for publication. Archive integrity checks validate source hashes, identities,
quotations and aggregate results; they do not turn historical decisions into runtime evidence.

All six original detached-row examples were rejected by the topic parser; all six repaired files pass.
The new topic validator also passes five positive/negative fixtures. Archive integrity was rechecked:
45 project-review source hashes, 233 distinct sessions and 94 latest passing cases; the workflow
archive has 286 distinct executions, 213 observed IDs and 432 latest passing outcomes. All 207
previously committed workflow attempts remain unchanged in the completed archive.
