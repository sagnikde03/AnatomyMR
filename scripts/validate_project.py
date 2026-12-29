#!/usr/bin/env python3
"""Static integrity validator for the AVMR Human Anatomy Unity project.

Runs without a Unity Editor license to verify meta files, GUID uniqueness,
scene/prefab wiring, narration bindings, skeleton bone names, and file sizes.
"""

from __future__ import annotations

import glob
import os
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
AVMR_DIR = ROOT / "Assets" / "AVMR"
MAIN_SCENE = ROOT / "Assets" / "Scenes" / "AVMRAnatomyViewer.unity"
SKELETON_FBX = AVMR_DIR / "Prefabs" / "sm_human_skeleton.fbx"
BUILD_SETTINGS = ROOT / "ProjectSettings" / "EditorBuildSettings.asset"

EXPECTED_PREFABS = [
    "Skin Layer.prefab",
    "Skeleton Layer.prefab",
    "Muscle Layer.prefab",
    "Anatomy Layer.prefab",
    "Heart Organ.prefab",
]

EXPECTED_NARRATIONS = [
    "skin_layer", "skeleton_layer", "muscle_layer", "anatomy_layer", "heart_organ",
    "bone_cranium", "bone_mandible", "bone_clavicle", "bone_scapula", "bone_rib_cage",
    "bone_spine", "bone_pelvis", "bone_humerus", "bone_radius", "bone_ulna",
    "bone_carpals", "bone_femur", "bone_patella", "bone_tibia", "bone_fibula",
    "bone_tarsals", "bone_metatarsals", "bone_phalanges",
]

MAX_FILE_BYTES = 100 * 1024 * 1024  # GitHub hard limit
WARN_FILE_BYTES = 50 * 1024 * 1024  # GitHub warning threshold
PLACEHOLDER_RE = re.compile(r"\b(TODO|FIXME|HACK|XXX|NotImplementedException)\b")
GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})", re.M)


def check_metas_and_guids(errors: list[str]) -> dict[str, str]:
    guid_to_path: dict[str, str] = {}
    for mf in glob.glob(str(ROOT / "Assets" / "**" / "*.meta"), recursive=True):
        text = Path(mf).read_text(encoding="utf-8", errors="ignore")
        m = GUID_RE.search(text)
        asset_path = mf[:-5]
        if not m:
            errors.append(f"Meta file missing valid GUID: {os.path.relpath(mf, ROOT)}")
            continue
        guid = m.group(1)
        if guid in guid_to_path:
            errors.append(
                f"Duplicate GUID {guid}: {os.path.relpath(guid_to_path[guid], ROOT)} and {os.path.relpath(asset_path, ROOT)}"
            )
        else:
            guid_to_path[guid] = asset_path

    for dirpath, dirnames, filenames in os.walk(AVMR_DIR):
        for name in dirnames + filenames:
            full = os.path.join(dirpath, name)
            if name.endswith(".meta"):
                if not os.path.exists(full[:-5]):
                    errors.append(f"Orphaned .meta file: {os.path.relpath(full, ROOT)}")
            else:
                if not os.path.exists(full + ".meta"):
                    errors.append(f"Missing .meta file for: {os.path.relpath(full, ROOT)}")
    return guid_to_path


def check_file_sizes_and_lfs(errors: list[str], warnings: list[str]) -> None:
    for dirpath, _, filenames in os.walk(ROOT):
        if ".git" in Path(dirpath).parts:
            continue
        for name in filenames:
            full = Path(dirpath) / name
            size = full.stat().st_size
            rel = os.path.relpath(full, ROOT)
            if size > MAX_FILE_BYTES:
                errors.append(f"File exceeds GitHub 100 MB limit ({size / (1024*1024):.1f} MB): {rel}")
            elif size > WARN_FILE_BYTES:
                warnings.append(f"Large file > 50 MB ({size / (1024*1024):.1f} MB): {rel}")
            if full.suffix.lower() in {".fbx", ".png", ".aiff", ".wav"}:
                with full.open("rb") as f:
                    if f.read(32).startswith(b"version https://git-lfs"):
                        errors.append(f"Unresolved Git LFS pointer: {rel}")


def check_assets(guid_to_path: dict[str, str], errors: list[str]) -> None:
    for prefab in EXPECTED_PREFABS:
        p = AVMR_DIR / "Prefabs" / prefab
        if not p.is_file():
            errors.append(f"Missing required prefab: {os.path.relpath(p, ROOT)}")

    for clip in EXPECTED_NARRATIONS:
        p = AVMR_DIR / "Resources" / "Narration" / f"{clip}.aiff"
        if not p.is_file() or p.stat().st_size == 0:
            errors.append(f"Missing or empty narration clip: {os.path.relpath(p, ROOT)}")

    if not BUILD_SETTINGS.is_file():
        errors.append("Missing ProjectSettings/EditorBuildSettings.asset")
    else:
        bs_text = BUILD_SETTINGS.read_text(encoding="utf-8", errors="ignore")
        if "path: Assets/Scenes/AVMRAnatomyViewer.unity" not in bs_text:
            errors.append("Main scene AVMRAnatomyViewer.unity not found in EditorBuildSettings.asset")

    # Verify all AVMR C# files have balanced braces and no TODO/FIXME/NotImplementedException
    for cs in sorted(AVMR_DIR.rglob("*.cs")):
        text = cs.read_text(encoding="utf-8", errors="ignore")
        rel = os.path.relpath(cs, ROOT)
        if text.count("{") != text.count("}"):
            errors.append(f"Unbalanced braces in {rel}: '{{'={text.count('{')} '}}'={text.count('}')}")
        for idx, line in enumerate(text.splitlines(), 1):
            if PLACEHOLDER_RE.search(line):
                errors.append(f"Placeholder/TODO marker in {rel}:{idx}: {line.strip()}")

    # Verify every bone identifier referenced in SkeletonBoneRaySelector exists in sm_human_skeleton.fbx
    selector_cs = AVMR_DIR / "Runtime" / "SkeletonBoneRaySelector.cs"
    if not SKELETON_FBX.is_file():
        errors.append("Missing skeleton FBX asset: Assets/AVMR/Prefabs/sm_human_skeleton.fbx")
    elif selector_cs.is_file():
        fbx_bytes = SKELETON_FBX.read_bytes()
        sel_text = selector_cs.read_text(encoding="utf-8", errors="ignore")
        bone_names = set(re.findall(r'ExactNames = new\[\] \{ ([^}]+) \}', sel_text))
        bone_names |= set(re.findall(r'PrefixNames = new\[\] \{ ([^}]+) \}', sel_text))
        for group in bone_names:
            for token in re.findall(r'"([^"]+)"', group):
                if token.encode("ascii") not in fbx_bytes:
                    errors.append(f"Bone identifier '{token}' not found in sm_human_skeleton.fbx")

    # Verify main scene script references and narration bindings
    if not MAIN_SCENE.is_file():
        errors.append("Missing main scene: Assets/Scenes/AVMRAnatomyViewer.unity")
        return

    scene = MAIN_SCENE.read_text(encoding="utf-8", errors="ignore")
    if re.search(r"m_Script:\s*\{fileID:\s*0\}", scene):
        errors.append("Main scene contains null m_Script references")

    for m in re.finditer(r"AnatomyLayerButton\n(.*?)(?=\n--- !u!|\Z)", scene, re.S):
        block = m.group(1)
        if re.search(r"^\s*experience:\s*\{fileID:\s*0\}", block, re.M):
            errors.append("Main scene has an AnatomyLayerButton with unassigned 'experience' reference")

    panel_match = re.search(r"AnatomyInfoPanelController\n(.*?)(?=\n--- !u!|\Z)", scene, re.S)
    if not panel_match:
        errors.append("Main scene missing AnatomyInfoPanelController component")
    else:
        entries = re.findall(
            r"- title: .*?\n\s+body: .*?\n\s+clip: \{fileID: \d+, guid: ([0-9a-f]{32})",
            panel_match.group(1),
        )
        if len(entries) != len(EXPECTED_NARRATIONS):
            errors.append(
                f"Expected {len(EXPECTED_NARRATIONS)} bound narration entries in main scene, found {len(entries)}"
            )
        for guid in entries:
            if guid not in guid_to_path:
                errors.append(f"Narration clip GUID {guid} in main scene does not resolve to an asset")

    # Check unused external references in heart normal map
    heart_mat = (
        AVMR_DIR
        / "Imported"
        / "Meshy_AI_Anatomical_Heart_0218043313_texture_fbx"
        / "Materials"
        / "Meshy_AI_Anatomical_Heart_0218043313_texture.mat"
    )
    if heart_mat.is_file():
        mat_text = heart_mat.read_text(encoding="utf-8", errors="ignore")
        for g in re.findall(r"m_Texture:\s*\{fileID:\s*[1-9]\d*,\s*guid:\s*([0-9a-f]{32})", mat_text):
            if g not in guid_to_path:
                errors.append(f"Heart material texture GUID {g} does not resolve to an asset")


def main() -> int:
    errors: list[str] = []
    warnings: list[str] = []

    guid_to_path = check_metas_and_guids(errors)
    check_file_sizes_and_lfs(errors, warnings)
    check_assets(guid_to_path, errors)

    for w in warnings:
        print(f"WARNING: {w}")

    if errors:
        print(f"VALIDATION FAILED ({len(errors)} error(s)):")
        for e in errors:
            print(f"  - {e}")
        return 1

    print(
        f"VALIDATION PASSED: {len(guid_to_path)} indexed asset GUIDs, "
        f"{len(EXPECTED_PREFABS)} prefabs, {len(EXPECTED_NARRATIONS)} narration clips, "
        f"0 errors, {len(warnings)} warning(s)."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
