using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Single source of truth for All of the Lights (Docs/ART_BIBLE.md).
    /// Clean Liminal Low-Poly + Realistic PBR (Frutiger Aero x Portal x Mirror's Edge x Backrooms).
    /// </summary>
    public static class ArtPalette
    {
        // --- Architecture (Act 1 Sterile Corporate / Mirror's Edge x Frutiger Aero) ---
        public static readonly Color WallSterileWhite  = Hex("#ECEFE9");
        public static readonly Color WallAccentAero    = Hex("#3FA6C9");
        public static readonly Color WallTrimCharcoal  = Hex("#2A3038");
        public static readonly Color FloorLinoleum     = Hex("#BDC5CE"); // Clean tidy matte office tile tint (Act 1)
        public static readonly Color CeilingAcoustic   = Hex("#CFD4D8");
        public static readonly Color DoorWoodSlate     = Hex("#A68E7C");
        public static readonly Color MetalBrushed      = Hex("#B5C0CA");
        public static readonly Color PropMutedSlate    = Hex("#7D8792");
        public static readonly Color CarpetLobbySlate  = Hex("#7B8694");
        public static readonly Color GlassAeroTint     = Hex("#B5D8E4", 0.11f);
        public static readonly Color GlassAeroEmission = Color.black; // No self-glow in dark rooms!
        public static readonly Color SwitchLedGreen    = new Color(0.01f, 0.90f, 0.08f, 1f); // Pure emerald green post-ACES (reads #00E676, never cyan!)
        public static readonly Color SwitchBodyWhite   = Hex("#E8EEF2"); // Crisp clean cool off-white matte polymer matching spec sheet
        public static readonly Color PcCyanFanLed      = Hex("#00D4FF");

        // --- Act 2 Uncanny Office Architecture & Accents ---
        public static readonly Color WallUncannyPlaster   = Hex("#D4D8CE");
        public static readonly Color FloorUncannyConcrete = Hex("#B6BBB8");
        public static readonly Color CeilingUncanny       = Hex("#C4CBC2");
        public static readonly Color DoorUncannyDark      = Hex("#8C7366");
        public static readonly Color RustUncannyTint      = Hex("#B58068");
        public static readonly Color BrickUncannyTint     = Hex("#DFC8C0");
        public static readonly Color BloodStainDark       = Hex("#541414");
        public static readonly Color BloodStainEdge       = Hex("#2C0909");
        public static readonly Color LightUncannyGreen    = Hex("#BFE0BA");
        public static readonly Color LightUncannyDim      = Hex("#E4DBC6");
        public static readonly Color MonsterDarkBody      = Hex("#0E1217");
        public static readonly Color MonsterEyeGlow       = Hex("#F03E2E");

        // --- Act 3 Brutalist Lockdown (Floors 10-13) ---
        public static readonly Color WallBrutalistConcrete = Hex("#A4AAAE");
        public static readonly Color PlankTimberTint       = Hex("#9A7858");
        public static readonly Color ChainLinkSteel        = Hex("#CFD6DC");
        public static readonly Color AmbientAct3LitSky     = Hex("#545E66");
        public static readonly Color AmbientAct3LitEquator = Hex("#3C444B");
        public static readonly Color AmbientAct3LitGround  = Hex("#22272B");
        public static readonly Color AmbientAct3DarkSky    = Hex("#06090E");
        public static readonly Color AmbientAct3DarkEquator= Hex("#04060A");
        public static readonly Color AmbientAct3DarkGround = Hex("#020306");

        // --- Act 4 The Reveal (Overgrown Megastructure, Open Sky & Distant Skyline) ---
        public static readonly Color Act4ConcreteSunlit     = Hex("#C9C2AF");
        public static readonly Color Act4ConcreteShade      = Hex("#8F9189");
        public static readonly Color Act4MossOvergrowth     = Hex("#5E7846");
        public static readonly Color Act4MossDeep           = Hex("#35472C");
        public static readonly Color Act4SkyPale            = Hex("#A9C4DA");
        public static readonly Color Act4SkyDusk            = Hex("#4F6487");
        public static readonly Color Act4SkylineNear        = Hex("#40566E");
        public static readonly Color Act4SkylineFar         = Hex("#7E97B0");
        public static readonly Color Act4SunbeamWarm        = Hex("#FFE8B5");
        public static readonly Color Act4LightDaylight      = Hex("#FFEBC8");
        public static readonly Color Act4LightColdSky       = Hex("#BFD8EA");
        public static readonly Color Act4ExitGlow           = Hex("#FFE2A8");
        public static readonly Color AmbientAct4LitSky      = Hex("#8FA9BE");
        public static readonly Color AmbientAct4LitEquator  = Hex("#6E7F8B");
        public static readonly Color AmbientAct4LitGround   = Hex("#4D5354");
        public static readonly Color AmbientAct4DarkSky     = Hex("#0B1524");
        public static readonly Color AmbientAct4DarkEquator = Hex("#07101B");
        public static readonly Color AmbientAct4DarkGround  = Hex("#03070C");

        // --- Act 2 Darker Shadow Ambience ---
        public static readonly Color AmbientAct2LitSky      = Hex("#525E5B");
        public static readonly Color AmbientAct2LitEquator  = Hex("#3B4341");
        public static readonly Color AmbientAct2LitGround   = Hex("#242928");
        public static readonly Color AmbientAct2DarkSky     = Hex("#090E16");
        public static readonly Color AmbientAct2DarkEquator = Hex("#060A10");
        public static readonly Color AmbientAct2DarkGround  = Hex("#030508");

        // --- Lighting & Trilight Gradient Ambient ---
        public static readonly Color LightOffice         = Hex("#F5F1E2");
        public static readonly Color LightMoon           = Hex("#7FB5F0");
        public static readonly Color LightFlashlight     = Hex("#FFF3D9");
        public static readonly Color LightElevatorCabin  = Hex("#F5CA88");

        // --- Hero Elevator Cabin & Modular Panel ---
        public static readonly Color ElevatorSteel       = Hex("#C6CDD4");
        public static readonly Color ElevatorChrome      = Hex("#DCE2E8");
        public static readonly Color ElevatorBrassTrim   = Hex("#C59D5F");
        public static readonly Color ElevatorDarkRecess  = Hex("#1D2228");
        public static readonly Color ElevatorFloorStone  = Hex("#363B42");
        public static readonly Color ElevatorMirrorTint  = Hex("#2A343E", 0.56f);
        public static readonly Color ElevatorMirrorEmit  = Hex("#0A1016");
        public static readonly Color ElevatorButtonIdle  = Hex("#A68F5A");
        public static readonly Color ElevatorButtonAmber = Hex("#FFB21E");
        public static readonly Color ElevatorButtonAlert = Hex("#F0382B");

        public static readonly Color AmbientLitSky       = Hex("#586575");
        public static readonly Color AmbientLitEquator   = Hex("#3E4754");
        public static readonly Color AmbientLitGround    = Hex("#232830");

        public static readonly Color AmbientDarkSky      = Hex("#080D1A");
        public static readonly Color AmbientDarkEquator  = Hex("#050912");
        public static readonly Color AmbientDarkGround   = Hex("#030509");

        public static readonly Color CameraBackdropDark  = Hex("#05080F");

        // --- Strictly Reserved Gameplay Signal Colors ---
        public static readonly Color FogBody             = Hex("#060A0D", 1.0f); // Pitch-dark light-absorbing smoke core (CS2-style)
        public static readonly Color FogEdge             = Hex("#162126", 1.0f); // Subtle sculpted dark-slate volumetric puff rim
        public static readonly Color FogPlumeStart       = Hex("#141E23", 0.84f);
        public static readonly Color FogPlumeEnd         = Hex("#05080A", 0.0f);

        public static readonly Color SignalSafeExit      = Hex("#34F29E");
        public static readonly Color SignalSafeExitIdle  = Hex("#14261E");
        public static readonly Color SignalHighlight     = Hex("#34F29E", 0.78f);
        public static readonly Color SignalWarning       = Hex("#E0A928");
        public static readonly Color SignalDanger        = Hex("#F0382B");
        public static readonly Color SwitchOffDark       = Hex("#2B1112");

        // --- HUD / UI Typography ---
        public static readonly Color UiTextPrimary       = Hex("#EEF3F6", 0.96f);
        public static readonly Color UiTextMuted         = Hex("#B5C4CE", 0.88f);
        public static readonly Color UiReticleIdle       = Hex("#E8F1F5", 0.68f);
        public static readonly Color UiBackdropEnd       = Hex("#06090F", 0.86f);
        public static readonly Color UiVignetteFogLight  = Hex("#3D5E66");
        public static readonly Color UiVignetteFogDeep   = Hex("#0B1418");

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(1f, 0f, 1f, alpha);
        }
    }
}
