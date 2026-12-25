# 04 — Decisions & Fix Log

- **ADR-01 (Unity 6000.3.29f1 URP + Input System):** Template sets `activeInputHandler: 1`; all keyboard/touch/UI input uses `UnityEngine.InputSystem` + `InputSystemUIInputModule` to prevent legacy Input errors.
- **ADR-02 (Left-Handed Coordinate Transform):** Mapped Three.js forward `-Z` to Unity forward `+Z` with `Pos(s,x,y) = (X + cos(h)*x, Y + y, Z - sin(h)*x)` and negated local mesh Z so all vehicle headings, slopes, leans, and camera trails align identically.
- **ADR-03 (Pre-Baked Crisp Procedural Textures + Custom URP HLSL):** Generated the 2048x2048 shop/brand/billboard/LED atlas, icons, facades, and skylines using the authentic Bangers and Chakra Petch TTF fonts, paired with exact URP HLSL ports of all custom shaders (`mRoad`, `sky`, `mGhost`, `mToon`, `INK`, `posterBg`, `mActor` rim).
