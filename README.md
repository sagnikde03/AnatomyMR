# AnatomyMR

An interactive Mixed Reality (MR) human anatomy viewer by **Sagnik De**, built with **Unity 6 (`6000.3.5f2`)**, **URP**, **AR Foundation**, **OpenXR**, and the **XR Interaction Toolkit (XRI)**. The application detects physical horizontal table surfaces, anchors a multi-layer anatomical specimen with a billboarded spatial info panel and narration audio, and supports ray-based inspection of individual skeleton bones.

---

## Features

- **Five navigable anatomical layers** (`GO INSIDE` / `GO OUTSIDE`):
  1. **Skin Layer** (`1.5 m`) — protective outer body covering
  2. **Skeleton Layer** (`1.5 m`) — articulated bone hierarchy (`sm_human_skeleton.fbx`) with 18 ray-selectable bone groups
  3. **Muscle Layer** (`1.5 m`) — muscular system model
  4. **Anatomy Layer** (`1.5 m`) — integrated full-body internal systems view
  5. **Heart Organ** (`0.8 m`) — detailed anatomical heart with normal-mapped PBR material
- **Interactive bone inspection (Skeleton Layer):** Hovering or selecting any of the 18 bone groups highlights its renderers, displays its description on the info panel, and plays the matching narration clip. Re-selecting the active bone toggles selection off and returns to the overview panel.
- **Table-anchored MR placement:** Discovers horizontal surfaces classified as `Table` via AR Foundation `ARBoundingBoxManager` and `ARPlaneManager`, binding the specimen and panel relative to the detected tabletop.
- **Table-only surface visualization:** Filters plane and bounding-box visuals to table surfaces only, reusing component buffers to avoid per-frame managed allocations.
- **Direct manipulation:** Supports grabbing, two-handed scaling (`0.75×` to `1.5×`), surface-height clamping while grabbed, smooth return-to-anchor on release, and incremental `±20°` rotation buttons.
- **Stable three-point lighting rig:** World-space spotlight offsets frame the active specimen without spinning or zooming with model rotation/scale, and automatically adjust look height to the specimen's renderer bounds.
- **Spatial audio narration:** 23 bundled `.aiff` narration clips (5 layers + 18 bones) triggered by `AnatomyInfoPanelController` with safe stop/fallback behavior.
- **Reproducible editor tooling:** One-click scene/prefab builder (`Tools > AVMR > Build Anatomy Viewer Scene`) and project validator (`Tools > AVMR > Validate Project` / batchmode CLI), plus a Unity-free Python integrity check (`scripts/validate_project.py`).

---

## Software Requirements

| Component | Version |
| --- | --- |
| Unity Editor | `6000.3.5f2` (revision `3fa8bc678cb0`) |
| Universal Render Pipeline (`com.unity.render-pipelines.universal`) | `17.3.0` |
| AR Foundation (`com.unity.xr.arfoundation`) | `6.3.2` |
| OpenXR Plugin (`com.unity.xr.openxr`) | `1.16.1` |
| Meta OpenXR (`com.unity.xr.meta-openxr`) | `2.3.0` |
| Android XR OpenXR (`com.unity.xr.androidxr-openxr`) | `1.1.0` |
| XR Interaction Toolkit (`com.unity.xr.interaction.toolkit`) | `3.3.1` |
| XR Hands (`com.unity.xr.hands`) | `1.7.2` |
| Input System (`com.unity.inputsystem`) | `1.17.0` |
| Android Min SDK | `32` (`AndroidTargetSdkVersion: 0` / automatic highest) |
| Git | Required to resolve `com.coplaydev.coplay` package on first import |

> **Target hardware:** Built for OpenXR-compatible MR headsets (e.g., Meta Quest 3 / 3S, Android XR devices) with passthrough and scene/plane understanding. In-editor testing works via AR Foundation XR Simulation.

---

## Project Structure

```text
.
├── .github/workflows/repo-integrity.yml   # Unity-free CI integrity checks
├── Assets/
│   ├── AVMR/
│   │   ├── Editor/
│   │   │   ├── AVMRProjectValidator.cs    # Menu & batchmode project validator
│   │   │   ├── AVMRSampleProjectBuilder.cs# Rebuilds prefabs & main scene
│   │   │   ├── InspectRaySetup.cs         # Debug helper for XRI ray/mask setup
│   │   │   ├── InspectSceneObjects.cs     # Debug helper for scene hierarchy dump
│   │   │   └── InspectSkeletonAsset.cs    # Debug helper for skeleton FBX nodes
│   │   ├── Imported/                      # Meshy AI FBX models, textures, URP materials
│   │   ├── Materials/                     # Shared UI/panel materials
│   │   ├── Prefabs/                       # 5 layer prefabs + sm_human_skeleton.fbx
│   │   ├── Resources/Narration/           # 23 AIFF narration audio clips
│   │   └── Runtime/                       # Core AVMR.AnatomyViewer scripts (13)
│   ├── MRTemplateAssets/                  # Unity MR template scripts/prefabs/assets
│   ├── Samples/                           # XRI 3.3.0 & XR Hands 1.7.1 sample assets
│   ├── Scenes/
│   │   ├── AVMRAnatomyViewer.unity        # Main scene (Build Settings index 0)
│   │   └── SampleScene.unity              # Base template source scene
│   └── TextMesh Pro/                      # TMP settings, shaders, default font
├── Packages/
│   ├── manifest.json
│   └── packages-lock.json
├── ProjectSettings/
├── scripts/
│   └── validate_project.py                # Static repo/YAML/meta/asset validator
├── CITATION.cff
├── CONTRIBUTING.md
└── LICENSE
```

---

## Architecture Overview

```mermaid
flowchart LR
    MR["MRFeatureBootstrap"] --> AR["ARFeatureController (MR Template)"]
    TSB["TableSurfaceBinder"] --> DAR["DeskAnchorRig"]
    TOSV["TableOnlySurfaceVisualizer"] --> AR
    DAR --> AVE["AnatomyViewerExperience"]
    AVE --> Layer["Active Layer Prefab"]
    AVE --> Panel["AnatomyInfoPanelController"]
    AVE --> Light["AnatomyLightingRig"]
    Layer --> SCM["SurfaceConstrainedModel (Non-Skeleton)"]
    Layer --> SBRS["SkeletonBoneRaySelector (Skeleton)"]
    SBRS --> SBS["SkeletonBoneSelectable (x18 bone groups)"]
    SBRS --> Panel
    Btn["AnatomyLayerButton (x4)"] --> AVE
    SCM --> TSB
```

---

## Getting Started

1. **Clone the repository:**
   ```bash
   git clone https://github.com/<your-username>/AnatomyMR.git
   cd AnatomyMR
   ```
   *(Ensure `git` is installed so Unity Package Manager can fetch `com.coplaydev.coplay` from `Packages/manifest.json`.)*
2. **Open in Unity Hub:** Add this folder and open it with **Unity `6000.3.5f2`**.
3. **Open the main scene:** `Assets/Scenes/AVMRAnatomyViewer.unity` (already set as scene `0` in **File → Build Profiles / Build Settings**).
4. **Validate the project:** Run **Tools → AVMR → Validate Project** and verify the console prints `AVMR Project Validation PASSED`.
5. **Optional — rebuild from source assets:** Run **Tools → AVMR → Build Anatomy Viewer Scene** to regenerate the 5 prefabs and `AVMRAnatomyViewer.unity` from `SampleScene.unity`.
6. **Build for headset:**
   - Switch platform to **Android** (or your target OpenXR platform).
   - Update **Project Settings → Player → Company Name / Package Name** if distributing under your own identifier (default: `com.sagnikde.anatomymr`).
   - Confirm your target OpenXR feature group is enabled under **Project Settings → XR Plug-in Management → OpenXR**.
   - Build and deploy to your MR headset.

---

## Controls & Interaction

| Interaction | Action |
| --- | --- |
| **GO INSIDE** button | Advance to the next inner anatomy layer |
| **GO OUTSIDE** button | Return to the previous outer anatomy layer |
| **↺ / ↻** buttons | Rotate the active model `-20°` / `+20°` around the vertical axis while keeping its base planted |
| **Grab (1 hand)** | Move/inspect non-skeleton specimens clamped to table height; smoothly returns to anchor on release |
| **Grab (2 hands)** | Scale non-skeleton specimens between `0.75×` and `1.5×` |
| **Ray hover (Skeleton)** | Highlights bone group and updates the info panel & narration |
| **Ray select (Skeleton)** | Locks highlight on the bone group; selecting the same bone again clears selection |

---

## Anatomical Layers & Ray-Selectable Bones

### Layers

| Order | Layer | Target Height | Description |
| --- | --- | --- | --- |
| 0 | Skin Layer | `1.5 m` | Protective outer body covering. |
| 1 | Skeleton Layer | `1.5 m` | Rigid framework supporting the body. |
| 2 | Muscle Layer | `1.5 m` | Muscles powering movement and posture. |
| 3 | Anatomy Layer | `1.5 m` | Integrated view of major internal systems. |
| 4 | Heart Organ | `0.8 m` | Pumps blood through the body. |

### Skeleton Bone Groups (18)

`Cranium`, `Mandible`, `Clavicle`, `Scapula`, `Rib Cage`, `Spine`, `Pelvis`, `Humerus`, `Radius`, `Ulna`, `Carpals`, `Femur`, `Patella`, `Tibia`, `Fibula`, `Tarsals`, `Metatarsals`, `Phalanges`.

---

## Automated Validation

### Unity-Free Static Integrity Check (runs in GitHub Actions)

```bash
python3 scripts/validate_project.py
```

Verifies:
- Every file/folder under `Assets/AVMR/` has a matching `.meta` file (no missing or orphaned metas)
- No duplicate `.meta` GUIDs across `Assets/`
- Zero unresolved Git LFS pointer files
- Zero files exceeding GitHub's 100 MB limit (warns above 50 MB)
- All 5 layer prefabs and all 23 narration `.aiff` clips exist
- Main scene has zero null `m_Script` references, zero unassigned button `experience` fields, and all 23 narration bindings resolved
- `SkeletonBoneRaySelector` bone identifiers exist in `sm_human_skeleton.fbx`
- No `TODO`/`FIXME`/`HACK`/`NotImplementedException` placeholders in `Assets/AVMR/` C# scripts

### Unity Batchmode Validation

On a machine or CI runner with Unity `6000.3.5f2` installed:

```bash
Unity -batchmode -quit -nographics -projectPath . -executeMethod AVMRProjectValidator.ValidateFromCLI -logFile validate.log
```

---

## Asset Provenance & Third-Party Notices

- **Anatomical models:**
  - `Skin Layer`, `Muscle Layer`, `Anatomy Layer`, and `Heart Organ` imported from Meshy AI exports under `Assets/AVMR/Imported/`.
  - `Skeleton Layer` uses `Assets/AVMR/Prefabs/sm_human_skeleton.fbx` for multi-bone hierarchy selection.
- **Narration audio:** Pre-generated `.aiff` clips under `Assets/AVMR/Resources/Narration/` (23 clips matching layer and bone labels).
- **Templates & samples:** Built on Unity's Mixed Reality Template (`Assets/MRTemplateAssets/`), XR Interaction Toolkit `3.3.0` samples, XR Hands `1.7.1` samples, and TextMesh Pro default resources.

*Verify upstream license terms for third-party 3D assets and Unity template packages before commercial redistribution.*

---

## Known Limitations & Future Work

- **Unity version lock:** Requires Unity `6000.3.5f2` for exact serialization and URP/XRI package compatibility.
- **Normal/PBR maps on full-body Meshy models:** `Skin Layer`, `Muscle Layer`, and `Anatomy Layer` ship with identical flat (~16 KB) generator normal maps, so only `Heart Organ` enables `_NORMALMAP` with its detailed 4 MB normal map. Metallic/roughness channel packing into URP's `_MetallicGlossMap` is not automated.
- **Bone extraction / exploded view:** Currently bone inspection highlights in place; animated radial extraction of selected bones is a natural extension.
- **Optional external package:** `Packages/manifest.json` references `com.coplaydev.coplay` via GitHub URL (`#beta`), which requires internet and `git` on first open unless removed.
- **Static vs. runtime CI:** The included GitHub Actions workflow runs static integrity checks without requiring a Unity license. Full compile/build CI can be added using [GameCI](https://game.ci/) with your Unity license secret.

---

## Citation

If you use or build upon this project in academic or research work, please see [CITATION.cff](CITATION.cff) or use:

```bibtex
@software{de_anatomymr_2026,
  author = {De, Sagnik},
  title  = {AnatomyMR: Interactive Mixed Reality Human Anatomy Viewer},
  year   = {2026},
  note   = {Built with Unity 6, AR Foundation, OpenXR, and XR Interaction Toolkit}
}
```

## License

Released under the [MIT License](LICENSE). Third-party models and Unity packages remain subject to their respective licenses.
