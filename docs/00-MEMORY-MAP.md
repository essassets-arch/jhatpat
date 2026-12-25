# Jhatpat Rush (Unity 6 URP) — Master Memory Map

## Stack & Version
- **Engine:** Unity `6000.3.29f1` (URP `17.3.0`, uGUI/TMP `2.0.0`, Input System `1.20.1`, Pipeline `1.2.0`)
- **Scene:** `Assets/Scenes/JhatpatRush.unity` (single authoritative scene containing Race Stage + Comic Poster Stage + Portrait Stage + uGUI Canvas + Audio Synth + Global URP Volume)
- **Fonts:** `Assets/Fonts/Bangers-Regular.ttf`, `Assets/Fonts/ChakraPetch-{Medium,SemiBold,Bold}.ttf` + TMP FontAssets in `Assets/Resources/Fonts/`

## Directory Ownership
- `Assets/Shaders/` — Custom URP HLSL shaders (`JhatpatRoad`, `JhatpatSky`, `JhatpatSolid`, `JhatpatActor`, `JhatpatGlow`, `JhatpatSign`, `JhatpatGhost`, `JhatpatToon`, `JhatpatOutline`, `JhatpatPosterBg`, `JhatpatBeam`, `JhatpatParticle`, `JhatpatShadow`)
- `Assets/Resources/Textures/` — Procedural/baked textures (`atlas.png`, `facade_night.png`, `facade_day.png`, `skyline_night.png`, `skyline_day.png`, `shadow_blob.png`, all 9 `icon_*.png` + `pickup_*.png` for `chai`, `turbo`, `belt`, `chappal`, `bomb`, `kesari`, `nimbu`, `wings`, `rocket`, plus `fx_kesari_splat.png` and `fx_bhulaa_vignette.png`)
- `Assets/Scripts/Core/` — `JhatpatConfig.cs`, `DeterministicRng.cs`, `JhatpatMath.cs`
- `Assets/Scripts/World/` — `RouteSystem.cs`, `MeshBuilder.cs`, `VehicleMeshFactory.cs`, `CityChunkStreamer.cs`
- `Assets/Scripts/Visuals/` — `PosterStageController.cs`, `ParticlePool.cs`, `MinimapRenderer.cs`, `RoutePreviewRenderer.cs`
- `Assets/Scripts/Gameplay/` — `JhatpatGameController.cs`, `ActorState.cs`
- `Assets/Scripts/Audio/` — `JhatpatAudioSynth.cs` (real-time scooter engine + fallback synth), `JhatpatMediaPackLoader.cs` (runtime StreamingAssets WAV loader + music ducking + dialogue/SFX playback)
- `Assets/StreamingAssets/MediaPack/` — Complete original audio pack in one folder: `dialogues/` (22 Hindi/Hinglish parody WAVs), `music/` (4 stereo WAV tracks), `sfx/` (15 studio SFX WAVs), `manifest.json`, `README.txt`
- `Assets/Scripts/UI/` — `JhatpatUIController.cs`, `SkewGraphic.cs`, `TouchHoldButton.cs`
- `Assets/Scripts/Editor/` — `JhatpatSceneBuilder.cs` (sets up TMP fonts, URP Volume, Scene hierarchy, BuildSettings)

## Single-Source Coordinate Convention (Unity Left-Handed)
- Road forward = `+Z`, right = `+X`, up = `+Y`
- `X[i] = X[i-1] + sin(H[i]) * 2`, `Z[i] = Z[i-1] + cos(H[i]) * 2`
- `Pos(s, x, y) = (At(X,s) + cos(h)*x, At(Y,s) + y, At(Z,s) - sin(h)*x)`
- Road width `W = 9`, `S0 = -120`, `STEP = 2`, `SEND = 6480`, `N = 3301` (supports all 8 Bengaluru routes up to 6.0 km Outer Ring + seamless Deathmatch loop wrap)
