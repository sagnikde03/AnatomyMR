# Contributing

Contributions, bug reports, and research extensions are welcome.

## Development Workflow

1. Use **Unity `6000.3.5f2`** so serialized scenes, prefabs, and package versions match the repository.
2. Always commit Unity `.meta` files alongside any added, renamed, or moved assets/scripts.
3. Keep serialized field names stable (or use `[FormerlySerializedAs]`) to avoid breaking references in `Assets/Scenes/AVMRAnatomyViewer.unity`.
4. Avoid committing generated folders (`Library/`, `Temp/`, `Obj/`, `Builds/`, `Logs/`, `UserSettings/`).

## Before Opening a Pull Request

1. Run the static integrity check:
   ```bash
   python3 scripts/validate_project.py
   ```
2. Open the project in Unity `6000.3.5f2` and verify **zero console errors**.
3. Run **Tools → AVMR → Validate Project** and confirm it reports `PASSED`.
4. If you change `AVMRSampleProjectBuilder.cs`, re-run **Tools → AVMR → Build Anatomy Viewer Scene** and test layer switching, grab/return, rotation, and skeleton bone hover/select/deselect.
