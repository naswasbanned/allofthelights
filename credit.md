# Credits — *All of the Lights*

Third-party 3D assets, textures, and audio used in this project.  
See [ASSET_LICENSES.md](ASSET_LICENSES.md) as the **single source of truth** for commercial-release license tracking of all newly imported environment assets.

## 3D Models & Rigging

### First-Person Arms & Flashlight (`FPS_GuardArms_Flashlight`)
- **Title:** *Unity 5 - Flashlight with Hand* (BlendSwap #88445)
- **Author:** Giovanni Cartella (aka. John's Art) — originally created for the *Horror Development Kit*
- **Source:** http://www.blendswap.com/blends/view/88445
- **License:** Creative Commons Attribution-ShareAlike 3.0 ([CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/))
- **Modifications:** Removed stray cross-arm vertex weights and unused groups, baked new satin-matte skin textures onto the existing UV layout, authored replacement PBR flashlight materials (original textures were not bundled), baked FK animations for `FPS_Idle`, `FPS_FlashClick`, `FPS_Interact`, `FPS_DoorBash_Fail`, `FPS_DoorBash_Break`, and `FPS_DoorSlam`, and integrated into Unity URP (`Assets/_Project/Models/Player/FPS_GuardArms_Flashlight.fbx`, `BlenderSource/FPS_GuardArms_Flashlight.blend`).
- **ShareAlike note:** Any redistributed copies or derivative versions of this asset must credit the original author and remain under **CC BY-SA 3.0**.

## Audio / Sound Effects

All entries mirrored from [Assets/_Project/Audio/CREDITS.txt](Assets/_Project/Audio/CREDITS.txt).

| File(s) | Title | Author | Source | License |
| --- | --- | --- | --- | --- |
| `SFX_SwitchToggle_371372.mp3` (`SFX_SwitchClick_A/B.wav`) | `E4_switch on.mp3` | Iamgiorgio | https://freesound.org/people/Iamgiorgio/sounds/371372/ | CC0 |
| `SFX_Flashlight_863876.mp3` (`SFX_FlashlightClick.wav`) | `Flashlight Switch` | DavidJohnson2019 | https://freesound.org/people/DavidJohnson2019/sounds/863876/ | CC0 |
| `SFX_Footsteps_830501_raw.mp3` (`SFX_Footstep_01..04.wav`) | `Footsteps On Hard Laminate Floor` | shaunhillyard | https://freesound.org/people/shaunhillyard/sounds/830501/ | CC0 |
| `SFX_Door_684537_raw.mp3` (`SFX_Door.wav`) | `Doors - Wood Door With Latch` | PNMCarrieRailfan | https://freesound.org/people/PNMCarrieRailfan/sounds/684537/ | **CC BY-NC 4.0** (non-commercial) |
| `SFX_GasRelease_555745_raw.mp3` (`SFX_GasRelease.wav`) | `Gas Pressure Release.wav` | MGA95 | https://freesound.org/people/MGA95/sounds/555745/ | CC BY 4.0 |
| `SFX_PowerDown.wav` | `PowerDown2.wav` | duckduckpony | https://freesound.org/people/duckduckpony/sounds/187326/ | CC BY 4.0 |
| `SFX_ElevatorDing.wav` | `Elevator_DingDong.wav` | uniuniversal | https://freesound.org/people/uniuniversal/sounds/634327/ | CC0 |
| `SFX_ElevatorRide_Loop.wav` | `elevator travel 7b` | Yoyodaman234 | https://freesound.org/people/Yoyodaman234/sounds/341196/ | CC0 |
| `SFX_FogHiss_Loop.wav` | `Deep_Space_Hiss_14` | SignatureSoundsOrg | https://freesound.org/people/SignatureSoundsOrg/sounds/869194/ | CC0 |
| `SFX_QuietOffice_Loop.wav` | `Quiet office` | richwise | https://freesound.org/people/richwise/sounds/474861/ | CC0 |
| `SFX_Heartbeat_Loop.wav` | `heartbeat-80bpm.wav` | loudernoises | https://freesound.org/people/loudernoises/sounds/332820/ | CC0 |

> **Commercial release reminder:** `SFX_Door` (`PNMCarrieRailfan`, Freesound #684537) is licensed **CC BY-NC 4.0** (non-commercial only) — replace it with a CC0/CC-BY sound before any commercial release.
