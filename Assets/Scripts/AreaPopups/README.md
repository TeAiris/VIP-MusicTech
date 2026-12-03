# Area trigger popups (Studio.unity & VR)

Movement-based interactive studio tutorials: walk or fly near any studio component to trigger a world-space popup where the user can click through sub-parts and gear types.

## Using in `Studio.unity`

1. Open `Assets/Scenes/Studio.unity`.
2. Press **Play** (in headset or Play Mode).
3. Move near any of the 8 studio stations — the world-space popup fades in and billboards toward you.
4. Click the **topic tabs** at the top of the popup (or **< Prev / Next >**) to explore sub-parts and gear types.

### Stations wired to `RecordingStudio.glb`

| Station | Anchored object | Interactive topics |
| --- | --- | --- |
| Drum Kit | `TR_DrumKit` | Overview, Kick, Snare, Toms, Cymbals |
| Vocal Booth & Microphones | `B_VocalMic` | Overview, Condenser, Dynamic, Ribbon, Placement |
| Guitars | `TR_Guitar_Electric` / `TR_Guitar_Acoustic` | Overview, Electric, Acoustic, DI vs Mic |
| Guitar Amplifiers | `TR_Amp_Cab4x12` / `TR_Amp_Combo` | Overview, 4x12 Stack, Combo, Miking |
| Grand Piano | `GrandPiano (Fixed)` / `TR_GrandPiano` | Overview, Keys, Pedals, Miking |
| Control Room & Mixing Desk | `CR_Desk` | Overview, Gain, Mix, Monitors |
| Outboard Gear Racks | `CR_Rack_A` / `CR_Rack_B` | Overview, Preamps, Comp, EQ & Patch |
| Tracking Room Overdub Mic | `TR_Mic_Overdub` | Overview, Room Sound, Cue Box |

## Inspector options on `Studio Area Popups`

- **Build On Awake**: generates the trigger zones and popups at runtime aligned to the studio objects.
- **Show Zone Markers**: toggle translucent cubes if you want to visualize the trigger volumes in Play Mode.
- **Add Editor Fly Fallback**: enable if testing on desktop without a headset or `StudioFlyCamera`.

## Editor menus

- **Tools → Music Studio → Add Studio Area Popups To Current Scene** — add `StudioScenePopupBootstrap` to the open scene.
- **Tools → Music Studio → Add Presence Probe To Selection** — mark an XR Origin or camera as the player.
- **Tools → Music Studio → Create Area Popup Demo** — standalone 4-zone demo layout.
