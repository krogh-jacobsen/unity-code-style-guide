"""Static checks for the Core Systems kit; reads only this folder. Run from anywhere.

Skips this Tools~ folder: Unity ignores it, and it legitimately uses Editor and test APIs.
"""
import json
import re
import sys
from pathlib import Path

FOLDER = Path(__file__).resolve().parents[1]
REPO = FOLDER.parent
errors = []


def require(condition, message):
    if not condition:
        errors.append(message)


def meta_guids(asset):
    meta = asset.parent / (asset.name + ".meta")
    return re.findall(r"^guid: ([0-9a-f]{32})$", meta.read_text(), re.M) if meta.exists() else []


shipped = sorted(p for p in FOLDER.rglob("*") if "Tools~" not in p.parts and p.suffix not in (".meta", ".md"))
scripts = [p for p in shipped if p.suffix == ".cs"]

for name in ("Bootstrap", "MainMenu", "Gameplay"):
    require((FOLDER / "Scenes" / (name + ".unity")).exists(), f"Sample scene missing: Scenes/{name}.unity")
for name in ("MainMenu", "PauseMenu", "Settings", "LoadGame", "SaveGame"):
    require((FOLDER / "UI" / (name + ".uxml")).exists(), f"UXML missing: UI/{name}.uxml")

# The owner chose no assembly definitions: the kit compiles into the project's predefined assemblies.
require(not any(p.suffix == ".asmdef" for p in shipped), "The kit ships without assembly definitions")

for path in shipped:
    require(bool(meta_guids(path)), f"Core Systems metadata missing: {path.relative_to(FOLDER)}")
for path in scripts:
    text = path.read_text()
    relative = path.relative_to(FOLDER)
    require("namespace UnityStarter.CoreSystems" in text, f"Script outside the kit namespace: {relative}")
    require(not re.search(r"RailroadTycoon|StrategyCore|NUnit", text), f"Unexpected game or test dependency: {relative}")
    if "UnityEditor" in text and "Editor" not in relative.parts:
        require("#if UNITY_EDITOR" in text, f"Runtime script uses UnityEditor without #if UNITY_EDITOR: {relative}")

# SetupCoreSystems.md carries a GUID table so a URL-only agent can verify downloads; it must match the metadata.
guide = (FOLDER / "SetupCoreSystems.md").read_text()
documented = dict(re.findall(r"^\| `([^`]+)` \| `([0-9a-f]{32})` \|$", guide, re.M))
paths = {p.relative_to(FOLDER).as_posix() for p in shipped}
require(set(documented) == paths, f"GUID table paths differ from shipped files: {sorted(set(documented) ^ paths)}")
for relative, guid in documented.items():
    if (FOLDER / relative).exists():
        require(guid in meta_guids(FOLDER / relative), f"SetupCoreSystems.md GUID differs from metadata: {relative}")

# The setup guide is an agent entry point; it carries the repository's audit contract verbatim.
sys.path.insert(0, str(REPO / "AuditInstructions" / "Tools"))
from audit_contract import canonical_contract, contract_errors  # noqa: E402

for error in contract_errors(guide, canonical_contract((REPO / "AGENTS.md").read_text())):
    require(False, f"SetupCoreSystems.md: {error}")

for relative, expected in json.loads((Path(__file__).parent / "inventory.json").read_text()).items():
    path = FOLDER if relative == "." else FOLDER / relative
    require(path.exists(), f"Inventory resource missing: {relative}")
    require(expected in meta_guids(path), f"Resource GUID drift: {relative}")

if errors:
    print("\n".join(errors), file=sys.stderr)
    raise SystemExit(1)
print(f"PASS core systems: {len(shipped)} files, {len(scripts)} scripts, metadata and GUIDs verified")
