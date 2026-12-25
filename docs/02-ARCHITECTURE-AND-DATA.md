# 02 — Architecture & Data Flow

## Runtime Bootstrap
- `JhatpatGameController` (MonoBehaviour on `JhatpatGameRoot`) orchestrates `RouteSystem`, `CityChunkStreamer`, `PosterStageController`, `ParticlePool`, `JhatpatAudioSynth`, and `JhatpatUIController`.
- **Layers / Cameras:**
  - `MainCamera` renders Race world (Layer `Default`), URP Post-Processing ON (Neutral Tonemapping + UnrealBloom-matched Bloom).
  - `PosterCamera` renders Comic Poster Stage (Layer `Poster`, placed cleanly at `(0, -500, 0)`), no fog, cel-shaded toon + inverted-hull ink outlines + comic sunburst halftone background.
  - `PortraitCamera` (offscreen RenderTexture `420x200`) renders each of the 6 crew heads on startup for Setup cards.
- **Persistence:** `PlayerPrefs` keys `jhatpat-setup` (JSON) and `jhatpat-best-{route}` (float seconds).
- **Input:** Exclusively Unity Input System (`Keyboard.current`, `Touchscreen.current`, `InputSystemUIInputModule`) matching `activeInputHandler: 1`.
