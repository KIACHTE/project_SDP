# project_SDP — Session Handoff (2026-12-14)

Noir detective game in **Unity 6000.2.5f1, URP (Forward+)**, new Input System. The whole game takes place in one interrogation room. There is no voice-over, so the audio is kept sparse and quiet.
Tools used: **Unity MCP** (editor control, `execute_code`) and **Blender** through the MCP Blender bridge (models exported as FBX into Unity; glTFast is not installed).

---

## Scenes (Build Settings order)
| # | Scene | Purpose |
|---|-------|---------|
| 0 | `Assets/Scenes/MainMenu.unity` | Rainy noir street main menu |
| 1 | `Assets/Scenes/SampleScene.unity` | The game: interrogation room |

---

## 1. Interrogation room (`SampleScene`)
- **Root `InterrogationRoom`** with groups Shell / Details / Furniture / Lighting / FX / Audio. Interior is 6 (x) × 5 (z) × 3 m high, centred at the origin.
  - **Shell:** walls, floor and ceiling (primitive cubes with colliders). Grimy green-grey plaster, a dark enamel lower wall band with rails, concrete floor.
  - **Details:**
    - Steel door on the west wall, with warm light under it and a frosted window.
    - One-way mirror on the north wall, behind the suspect.
    - Window with venetian blinds on the east wall; moonlight comes through it in stripes.
    - Security camera in the NE corner.
  - **Furniture (from Blender):** `IR_Table` with a cuff ring; `IR_Chair_Suspect` at z≈+0.78, rotated 183°; `IR_Chair_Detective` at z≈−0.9, rotated 9°; `IR_Lamp`, a hanging lamp. Table props: folder, papers, cup, ashtray.
  - **Lighting:**
    - Warm hanging-lamp spot (`Key_HangingLamp`).
    - Blue moonlight spot through the blinds.
    - Bounce/fill point lights.
    - Under-door spill light.
    - Baked reflection probe.
    - The `Directional Light` is disabled.
  - **FX:** fake volumetric light cone (custom shader `Noir/LightBeam`, `Assets/Shaders/IR_LightBeam.shader`) and dust-mote particles.
- **Post-processing:** `Assets/Settings/IR_NoirProfile.asset`. ACES tonemapping, desaturated high contrast, split toning, vignette, film grain, bloom, chromatic aberration, subtle motion blur.
- **Disabled, not deleted:** the old `Ground`, `TestObject` and `Directional Light`, and the old `Player` capsule. On `Player`, only the renderer, CharacterController and `PlayerCapsuleController` are off; the object stays active because it also carries `AISetupPanelController`.
- **In-game UI:**
  - **Esc** (gamepad Start) opens the pause menu: `PauseCanvas` + `Assets/Scripts/Menu/PauseMenuController.cs`. It has CONTINUE, SETTINGS (the same `SettingsPanelController` as the main menu), AI CONFIGURATION and QUIT TO MAIN MENU (fades out, then loads `MainMenu`; `GameSession` saves on unload). It sets `Time.timeScale = 0` while open. Esc steps back one level: AI test panel → closed, settings or AI setup → pause menu, pause menu → game. The canvas sort order is −10, so the AI setup canvas (0) draws above its dim layer.
  - **AI CONFIGURATION** shows the `ai_setup` panel (`AISetupPanelController.Show()`). Tab no longer opens it. The panel (the `Canvas` object, scaled with screen size at 1920×1080) is restyled to the menu theme: grey header, label column at x=174, dark fields with an underline at x=530, orange-hover text buttons (TEST CONNECTION, BACK). Provider names are shown upper-case, and the custom-model placeholder shows the provider's default model. The custom-model field used to contain the literal text "Enter Custom Model" as its value; it is now empty.
  - **T** toggles the AI chat test panel (`AIChatTestPanelController`), which used to be on E.
  - **`Assets/Scripts/Core/UiBlocker.cs`**: in-game windows report themselves as open or closed. While any is open, `DetectiveFirstPersonController` frees the cursor and ignores input. A click re-locks the cursor only when nothing is open.
  - `Player` still carries an empty, unused `AISetupPanelController` (no references); it is harmless.

## 2. Detective first-person controller
`Detective` object: CharacterController + `DetectiveFirstPersonController` + `DetectiveFoley`. Hierarchy: `Detective / CameraPivot / Main Camera`.
- **Script:** `Assets/Scripts/Player/DetectiveFirstPersonController.cs`. Cinematic camera features:
  - damped look
  - inertial movement (walk 1.6 m/s, Shift 2.6 m/s)
  - footstep head bob, with an `onFootstep` event
  - Perlin handheld drift and breathing
  - lean into strafes and turns
  - FOV easing (base 50°)
  - auto-focus Bokeh depth of field: 35 mm, f/5.6, **minimum focus 1.3 m** (fixes the full-screen blur when looking down). It is added at runtime to the volume profile's runtime copy, never to the asset.
  - 2:1 letterbox bars that animate in
  - interaction prompt in the bottom bar
- **Cursor:** follows `UiBlocker` (free while the pause menu or an AI panel is open). Input is also blocked while a TMP input field is focused.
- **Sitting:** `DetectiveSeat.cs` is on `IR_Chair_Detective` only. Press **F** (gamepad X) near the chair while looking at it. Eye height drops 1.62 → 1.18 m; seated look is limited to ±80° yaw. Press F again to stand up behind the chair.
- **Save API:** `Teleport(pos, yaw)` and `SafePosition` (returns the stand point while seated).

## 3. Audio (all procedurally synthesized, no external assets)
- **Generator:** `Assets/Scripts/Editor/NoirAudioGenerator.cs`. Menu: **Tools → Interrogation Room → Generate Audio**. Deterministic; writes 22 WAV files to `Assets/Audio/Generated/`.
- **Room sounds:**
  - room tone (2D)
  - lamp hum (3D, near the table)
  - rain on the window (main background sound)
  - `RoomAmbienceEvents.cs`: distant thunder every 70–150 s and a siren every 120–260 s, with at least 25 s between events
  - `AudioReverbZone` (Room preset)
- **Foley:**
  - footsteps (6 variants, no repeats)
  - coat rustle scaled by walking speed
  - chair sit/stand sounds played by `DetectiveSeat`
- **Menu sounds:** `Amb_RainStreet`, `Sfx_LampSpark_01-03`, `Ui_Click`.
- **Possible upgrade:** the fal.ai audio generator in MCP is not configured (it needs a paid key). Real CC0 recordings can be dropped into the same slots.

## 4. Main menu (`MainMenu.unity`)
- **Environment:** a wet street (tileable puddle textures; smoothness comes from the albedo alpha). Buildings with random lit windows; a dark shop window behind the bench.
  - `StreetLamp_Main`: warm orange spot light, glow light and light cone.
  - Bench under the lamp.
  - `DistantFigure`: a silhouette in a hat and long coat, placed in front of `StreetLamp_Far`, a cold blue light about 20 m away.
  - Rain particles (lit plus a faint layer) and ground splashes.
  - Fake wet-asphalt glint quads (these only work because the camera is static).
  - Baked reflection probe and fog.
- **Scripts:** `Assets/Scripts/Menu/`
  - `LampFlicker.cs`: constant pulse; every 5–16 s a stutter (with spark ticks) or a brief sag. Drives the lights, emission (through MaterialPropertyBlock), cone and buzz together.
  - `LightningController.cs`: every 14–35 s a soft flash in strobes (directional light at 0.55, **no shadows**, smoothed rise/fall), plus sky, fog and flat-ambient flash, then delayed thunder. The old 2.2 shadowed flash flattened the facades and drew hard shadow edges.
  - `MenuCameraDrift.cs`: subtle drift plus mouse parallax.
  - `MainMenuController.cs`:
    - PLAY: new save, fade, load `SampleScene`.
    - CONTINUE: save list, newest first, dates in English (InvariantCulture); greyed out when there are no saves. Each row has a DELETE button on the right (click once, it turns into CONFIRM DELETE? for 3 s, click again to delete).
    - SETTINGS: `SettingsPanelController.cs` (on `SettingsPanel`) builds the rows at runtime as `LABEL < VALUE >`, cloning the panel's BACK button and Header for style. Graphics: display mode, resolution, quality (Low/Medium/High), vsync. Sound: master volume. Controls: mouse sensitivity, invert Y.
    - QUIT.
    - Esc goes back from sub-panels. Fades in from black on start.
- **UI:** `MenuCanvas`, simple left-aligned TMP text buttons (LiberationSans SDF), orange on hover. The title **"THE INTERROGATION" is a placeholder**.
- **Post-processing:** `Assets/Settings/MM_MenuProfile.asset`. Uses **Neutral tonemapping**, because ACES crushed this dark scene about 5× darker.

## 5. Save system
- **`Assets/Scripts/Core/SaveSystem.cs`** (static):
  - `CreateNew`, `ListSaves`, `SetCurrent`, `SaveCurrent`, `HasSaves`
  - JSON files in `%USERPROFILE%/AppData/LocalLow/DefaultCompany/project_SDP/saves/<id>.json`, written via a temp file and then swapped in
  - `SaveData`: id, caseNumber, timestamps (UTC), playTimeSeconds, sceneName, player pose
- **`Assets/Scripts/Core/GameSession.cs`** (on the `GameSession` object in `SampleScene`): restores the detective's pose, counts play time, and autosaves every 60 s, on scene unload and on quit. It does nothing if the scene is started directly, because then there is no current save. It also resets `AudioListener.volume` to 1, since the menu fades it out.

## 5b. Settings
- **`Assets/Scripts/Core/GameSettings.cs`** (static): stored in PlayerPrefs (`settings.*`), applied before the first scene loads.
  - Quality changes the active URP asset: Medium = the asset's own values; Low = render scale 0.55, shadows 12 m, no MSAA; High = render scale 0.9, shadows 30 m, MSAA 2×. In the editor the asset's original values (and vsync) are put back when play mode ends.
  - Resolution and display mode apply only in builds.
  - Master volume = `AudioListener.volume`. The menu fade and `GameSession` use it instead of 1.
  - Mouse sensitivity (multiplier) and invert Y are read by `DetectiveFirstPersonController.ReadLook`.

## 6. Rendering / project settings changed
- **`Assets/Settings/PC_RPAsset`:**
  - Render Scale **0.7** with **FSR** upscaling (sharpness 0.55), for performance and a filmic softness
  - additional-light shadows ON, shadow atlas 2048, soft shadows Medium
  - depth texture ON (needed by the light-cone shader), HDR ON, shadow distance 20
- **Lighting bake:** both scenes use `Assets/Settings/Lighting_EnvironmentOnly.lighting` (no baked or realtime GI) and have been baked once. This is **required in Unity 6** for the ambient light and default reflections to exist in Play mode and builds; without it the menu looked washed out with bright puddles. Re-run **Generate Lighting** after changing environment settings.

---

## Gotchas learned (for the next AI)
- **`execute_code` compiler:** it uses CodeDom, so **C# 6 only**. No local functions, `out var` or tuples; use `System.Func`/`System.Action` lambdas. A lambda parameter cannot reuse the name of an outer local. Write `UnityEngine.Object`, not `Object` (the name is ambiguous).
- **Unity fake null:** `GetComponent(...) ?? AddComponent(...)` does **not** work. Use an explicit `== null` check.
- **Blocked in `execute_code`:** `AssetDatabase.DeleteAsset` and `File.Delete` are blocked by the safety filter. Reuse assets, or delete via shell.
- **Play mode:** check `EditorApplication.isPlayingOrWillChangePlaymode` before editing. Edits made in Play mode are lost; this happened once when the user pressed Play mid-session.
- **Background editor:** while unfocused, the editor barely advances frames (`Time.deltaTime` = 0 outside real frames). Runtime behaviour can't be verified live; test logic through reflection, and ask the user to test with Unity focused.
- **Blender FBX axes:** Blender +X → Unity −X and Blender +Y → Unity −Z. Chairs face +Z in Unity by default.
- **Light-cone shader:** its `_Length` property must equal the cone's world length (it is world-space).
- **System locale is Turkish:** format user-facing dates with `CultureInfo.InvariantCulture`.

## Not done yet / ideas
- Suspect character, interrogation and dialogue gameplay (the AI chat system already exists under `Assets/Scripts/AI`).
- Replace the placeholder title.
- Optionally replace the synthesized footstep and chair sounds with real recordings.
- `Assets/Screenshots/` holds test screenshots and can be deleted.
