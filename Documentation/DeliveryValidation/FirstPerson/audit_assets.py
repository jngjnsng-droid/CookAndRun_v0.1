"""Read-only PNG provenance audit. Run from the project root with Python 3."""
from pathlib import Path
import hashlib
import json
import subprocess

root = Path.cwd()
source = Path.home() / "Desktop/쿡앤런/에셋/배달 세부"
manifest = json.loads((source / "asset_manifest.json").read_text(encoding="utf-8"))
index = {}
for path in (root / "Assets").rglob("*.png"):
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    index.setdefault(digest, []).append(path.relative_to(root).as_posix())
audit = []
for item in manifest:
    digest = hashlib.sha256((source / item["path"]).read_bytes()).hexdigest()
    audit.append({"source": item["path"], "sourceMatchesManifest": digest == item["sha256"],
                  "sha256": digest, "projectFiles": index.get(digest, [])})
output = root / "Documentation/DeliveryValidation/FirstPerson/AssetAudit.json"
output.write_text(json.dumps(audit, ensure_ascii=False, indent=2), encoding="utf-8")
print("Source manifest matches:", sum(item["sourceMatchesManifest"] for item in audit), "/", len(audit))
print("New first-person PNGs:", len(list((root / "Assets/Sprites/Tutorial/Delivery/FirstPerson").glob("*.png"))))
changed = subprocess.check_output(["git", "diff", "--name-only", "--", "Assets/Sprites"], text=True).strip()
print("Existing tracked PNG/meta changes:", changed or "none")
