# 01 — Scope & Strict Parity Specification

## Goal
100% strict 1-to-1 Unity recreation of **Jhatpat Rush** (Bengaluru 3D delivery-scooter arcade racer):
- **Screens:** Comic Home Menu (with live cel-shaded 3D poster + Objectives/Powerups/Controls modals), Rider Setup (name `0/14`, 6 crews with 3D toon portraits, Night/Day toggle, Race/Keep-away modes, 3 Bengaluru routes with live 2D route maps, Traffic & Music switches, PlayerPrefs persistence), In-Race HUD (top notifications, countdown, shout, animated turn chevrons, world-projected pickup labels, race/rival info cards, radial powerup cooldown slot, rotating circular minimap, km/h speedometer, pause button, FPS/tris stats, touch controls), Pause overlay, Results overlay.
- **Gameplay:** Exact road-space scooter physics (heading-relative steering, lean, fork turn, brake skid, kerb sparks, median crash), 5 rival AI scooters with rubber-banding & powerups, 18 streaming traffic vehicles (autos, cars, trucks, bus, civilian scooters) + 5 swaying street cows, 3 powerups (Pari Power ghost, Sutli Bomb arc throw + blast, Filter Kaapi boost), parcel claiming/snatching/dropping, Race & 2:30 Keep-away modes, 3 cameras (`Chase`/`Side`/`Bonnet`), 3 zoom levels (`Near`/`Mid`/`Far`), Bloom toggle (`G`), Stats toggle (`I`), Horn (`H`), Sound toggle (`M`).
- **Audio:** Real-time synthesized engine (3 oscillators + LPF), 16-step procedural music loop, and all game SFX.

## Non-Goals
- No unrequested monetization, online multiplayer, or extraneous features not present in the source HTML game.
