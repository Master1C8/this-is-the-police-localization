#!/usr/bin/env python3
"""Export the existing Russian draft as editable assets, not an installable mod."""
import csv
import hashlib
import io
import json
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def digest(data):
    return hashlib.sha256(data).hexdigest()


def encode(value):
    return (json.dumps(value, ensure_ascii=False, indent=2) + "\n").encode()


def main():
    progress = json.loads((ROOT / "localization/ru/progress.json").read_text())
    runtime = json.loads((ROOT / "localization/runtime-locales.json").read_text())["locales"]["ru"]
    source = {}
    for entry in progress["sourceInputs"]:
        data = (ROOT / "localization/assets" / entry["path"]).read_bytes()
        assert digest(data) == entry["sha256"], entry["path"]
        for line in data.decode().splitlines():
            row = json.loads(line)
            assert row["uid"] not in source, row["uid"]
            source[row["uid"]] = row

    data = (ROOT / progress["translatedOnlyFile"]).read_bytes()
    assert digest(data) == progress["translatedOnlySha256"]
    rows = [json.loads(line) for line in data.decode().splitlines()]
    assert len(rows) == progress["authoredOccurrences"]
    assert len({row["uid"] for row in rows}) == len(rows)
    for row in rows:
        assert row["target"] is not None, row["uid"]
        original = source[row["uid"]]
        for key, value in original.items():
            if key == "target":
                continue
            assert row[key] == value, (row["uid"], key)

    glossary = (ROOT / progress["glossaryFile"]).read_bytes()
    assert digest(glossary) == progress["glossarySha256"]
    table = io.StringIO(newline="")
    writer = csv.DictWriter(table, fieldnames=["uid", "id", "source", "target"])
    writer.writeheader()
    writer.writerows({key: row[key] for key in writer.fieldnames} for row in rows)
    files = {
        "text.ru.draft.jsonl": data,
        "text.en-ru.csv": table.getvalue().encode("utf-8-sig"),
        "glossary-ru.json": glossary,
    }
    manifest = {
        "game": "This Is the Police",
        "locale": "ru",
        "status": "editable-authored-draft-not-installable-not-release",
        "canonicalProgress": "localization/ru/progress.json",
        "sourceInputs": progress["sourceInputs"],
        "authoredOccurrences": len(rows),
        "nonemptyAuthoredOccurrences": sum(bool(row["source"]) for row in rows),
        "scope": "Authored text only. Credits and artwork/textures excluded.",
        "sourceIndependence": progress["sourceIndependence"],
        "runtimeSlot": {"name": runtime["runtimeLocale"], "value": runtime["runtimeValue"],
                        "label": runtime["displayName"], "status": "configured-separate-slot; this archive contains editable text only"},
        "pending": ["source audit closure", "dependency-aware correction review" if progress.get("editorialEvidence") else "complete semantic audit",
                    "independent review", "final-text runtime and font verification",
                    "installable package"],
        "files": {name: {"sha256": digest(value), "bytes": len(value)}
                  for name, value in files.items()},
    }
    if progress.get("editorialEvidence"):
        manifest["editorialEvidence"] = progress["editorialEvidence"]
    files["manifest.json"] = encode(manifest)
    buffer = io.BytesIO()
    with zipfile.ZipFile(buffer, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        for name, content in sorted(files.items()):
            info = zipfile.ZipInfo(name, date_time=(2026, 10, 21, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o100644 << 16
            archive.writestr(info, content)
    payload = buffer.getvalue()
    # The manifest can change without translated wording changing. Address the
    # complete archive so new evidence never collides with a prior immutable ZIP.
    destination = ROOT / "dist" / ("ru-text-assets-draft-" + digest(payload)[:12] + ".zip")
    destination.parent.mkdir(exist_ok=True)
    if destination.exists():
        assert destination.read_bytes() == payload, "Existing export differs"
    else:
        with destination.open("xb") as stream:
            stream.write(payload)
    with zipfile.ZipFile(destination) as archive:
        assert archive.testzip() is None
        assert set(archive.namelist()) == set(files)
        for name, content in files.items():
            assert archive.read(name) == content, name
        exported = list(csv.DictReader(io.StringIO(archive.read("text.en-ru.csv").decode("utf-8-sig"))))
        assert len(exported) == len(rows)
        assert all(all(item[key] == row[key] for key in item) for item, row in zip(exported, rows))
    print(json.dumps({"path": str(destination), "sha256": digest(payload),
                      "bytes": len(payload), "rows": len(rows),
                      "nonemptyRows": manifest["nonemptyAuthoredOccurrences"],
                      "archiveReadback": "passed"}, ensure_ascii=False))


if __name__ == "__main__":
    main()
