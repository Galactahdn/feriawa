# AGENTS.md

## Project and commands

- Unity **6000.6.10f1** project (URP, New Input System only). Open
  `/home/alwbrije/Descargas/JuegoBackrooms` as a Unity project; runtime code is
  global-namespace C# under `Assets/Scripts`, editor-only code under `Assets/Editor`.
- `Assembly-CSharp*.csproj`, `Assembly-CSharp-Editor.csproj`, `JuegoBackrooms.slnx`,
  `Library/`, `Temp/`, `Logs/`, and `UserSettings/` are generated. Never hand-edit or
  commit them.
- There are no tests, linters, CI workflows, or build scripts. Verify by opening a
  scene in the Unity Editor and using Play mode. Do not start a second Unity or
  `-batchmode` instance while the Editor already has the project open (project lock).
- Code identifiers, UI text, comments, and commit messages are in Spanish. Keep new
  gameplay strings/identifiers Spanish for consistency.

## Scene and runtime flow

- Entry scene is `Assets/Scenes/MenuPrincipal.unity`; `MenuSelector.Jugar()` loads
  `NivelBackrooms`. Both are registered in `ProjectSettings/EditorBuildSettings.asset`.
  Add any new playable scene there as well.
- `BackroomsGame` self-installs through `[RuntimeInitializeOnLoadMethod]` only when the
  active scene is named exactly `NivelBackrooms` (`BackroomsGame.ComprobarEscena`).
  Renaming that scene or creating another gameplay scene requires updating this check;
  merely placing the component in the scene is not how it boots.
- Input is read directly from `UnityEngine.InputSystem` (`Keyboard.current`,
  `Mouse.current`). `Assets/InputSystem_Actions.inputactions` is the stock template and
  is not the control map used by the game.
- Character choice flows through static `GameData.personajeSeleccionado`
  (0 = Explorador, 1 = Técnico, 2 = Atleta) from the menu into
  `MovimientoBackrooms.AplicarPersonaje()`.

## Architecture

- `GeneradorNivel` builds the level procedurally on a 6-unit grid and provides BFS
  routefinding over `Celdas`; there is no NavMesh. `UtilidadesBackrooms` synthesizes all
  core materials, textures, and audio in code, so the main level has no external art or
  audio dependencies.
- `BackroomsGame` is the singleton orchestrator (`BackroomsGame.Instance`) for level
  generation, atmosphere/post-processing, HUD, objectives, and the enemy. Other scripts
  interact through it.
- `GeneradorNivel.Celdas` is a runtime dictionary reconstructed from serialized
  `celdasSerializadas` via `ReconstruirDesdeSerializacion()`. Preserve both when changing
  generation/persistence code.
- `BackroomsGame.PrepararEntorno()` configures fog, ambient light, camera, and the
  `Global Volume`; the profile is loaded from `Resources/Backrooms/PerfilBackrooms` or
  created at runtime.

## Editing the level

- Use the Editor menu `Herramientas > Backrooms`:
  1. `Preparar recursos` — writes `Assets/Resources/Backrooms` (currently not present in
     the repo until this runs).
  2. `Generar vista previa en la escena` — creates and saves `__NivelEditado`.
  3. `Borrar vista previa`.
  4. `Abrir perfil del Global Volume`.
- At Play, the saved `__NivelEditado` is reused only if it exists **and** its
  `GeneradorNivel` has non-empty serialized cells; otherwise it is hidden and a fresh
  level is generated. Tapes, fuses, door, and enemy from the preview are used as placed;
  runtime spawning happens only when not using the preview.
- Make scene/prefab changes in Unity, not by hand-editing `.unity`, `.prefab`, `.mat`, or
  `.asset` YAML. Keep every asset's `.meta` file paired and committed; scene references
  depend on GUIDs. Avoid renaming serialized public/`[SerializeField]` fields because
  scenes bind by name—use `[FormerlySerializedAs]` if a rename is unavoidable.

## Current work in progress

- `Assets/Feria/fer.unity` plus `Assets/Feria/elemejntos/` (FBX models, materials,
  textures) are a separate fair scene/asset drop. The scene is not in build settings or
  the menu, and because its name is not `NivelBackrooms`, `BackroomsGame` does not start
  there. It is untracked work in progress; do not delete or restructure it, and do not
  assume it is wired into gameplay.

## Git

- The working tree may contain uncommitted Unity/Packages edits and untracked `Feria` /
  `_Recovery` assets. Do not revert or clean changes you did not make.
