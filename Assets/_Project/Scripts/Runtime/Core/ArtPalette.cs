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
        public static readonly Color Act4ConcreteSunlit     = Hex("#CFC8B6");
        public static readonly Color Act4ConcreteShade      = Hex("#7D817C");
        public static readonly Color Act4ConcreteWarm       = Hex("#DDD6C4");
        public static readonly Color Act4MossOvergrowth     = Hex("#53733E");
        public static readonly Color Act4MossDeep           = Hex("#2C3E21");
        public static readonly Color Act4SkyPale            = Hex("#BFD4E2");
        public static readonly Color Act4SkyDusk            = Hex("#293C59");
        public static readonly Color Act4SkyGolden          = Hex("#E8C496");
        public static readonly Color Act4SkylineNear        = Hex("#364B63");
        public static readonly Color Act4SkylineFar         = Hex("#758FA8");
        public static readonly Color Act4SkylineDusk        = Hex("#1A2434");
        public static readonly Color Act4HazardYellow       = Hex("#D8A628");
        public static readonly Color Act4SunbeamWarm        = Hex("#FFE6B0");
        public static readonly Color Act4LightDaylight      = Hex("#FFEBC8");
        public static readonly Color Act4LightColdSky       = Hex("#BBD6EC");
        public static readonly Color Act4LightGolden        = Hex("#FFD59A");
        public static readonly Color Act4ExitGlow           = Hex("#FFE2A8");
        public static readonly Color Act4BrassAccent        = Hex("#B5925A");
        public static readonly Color AmbientAct4LitSky      = Hex("#BFD6E8");
        public static readonly Color AmbientAct4LitEquator  = Hex("#99B0C0");
        public static readonly Color AmbientAct4LitGround   = Hex("#76838C");
        public static readonly Color AmbientAct4IndSky      = Hex("#A6BDD0");
        public static readonly Color AmbientAct4IndEquator  = Hex("#8498A8");
        public static readonly Color AmbientAct4IndGround   = Hex("#616B73");
        public static readonly Color AmbientAct4GoldSky     = Hex("#F2D2A4");
        public static readonly Color AmbientAct4GoldEquator = Hex("#C9A682");
        public static readonly Color AmbientAct4GoldGround  = Hex("#8E7560");
        public static readonly Color AmbientAct4DuskSky     = Hex("#5B78A3");
        public static readonly Color AmbientAct4DuskEquator = Hex("#3F5270");
        public static readonly Color AmbientAct4DuskGround  = Hex("#2A3444");
        public static readonly Color AmbientAct4DarkSky     = Hex("#0E1A2B");
        public static readonly Color AmbientAct4DarkEquator = Hex("#091320");
        public static readonly Color AmbientAct4DarkGround  = Hex("#040910");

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

        // --- Act 5 Floor 23 Poolrooms (Luminous Warm Ivory Cream Ceramic <= 0.88 + Soft Light Grout + Emerald-Teal Water, Target Ref #1) ---
        public static readonly Color PoolTileIvory       = Hex("#E0DDD0"); // (0.878, 0.867, 0.816) <= 0.88
        public static readonly Color PoolTileFloorIvory  = Hex("#DEDBD0"); // (0.871, 0.859, 0.816) <= 0.88
        public static readonly Color PoolTileWarmNat     = Hex("#DDD9CC"); // (0.867, 0.851, 0.800) <= 0.88
        public static readonly Color PoolGroutGreenGrey  = Hex("#CBCAC0"); // subtle light grey-cream (~9% below tile)
        public static readonly Color PoolGroutWarm       = Hex("#C9C6BB"); // subtle warm cream grout (~9% below tile)
        public static readonly Color PoolTerracotta      = Hex("#91503A");
        public static readonly Color PoolStripeAmber     = Hex("#CC703D");
        public static readonly Color PoolTunnelWarmDark  = Hex("#282520");
        public static readonly Color PoolSkylightWarm    = Hex("#FEFBF0");
        public static readonly Color PoolWaterShallow    = Hex("#1C9486"); // ~(0.11, 0.58, 0.52) Ref #1 shallow turquoise-green
        public static readonly Color PoolWaterDeep       = Hex("#0B524C"); // ~(0.043, 0.322, 0.298) rich emerald-teal deep
        public static readonly Color PoolWaterOliveShal  = Hex("#22887D");
        public static readonly Color PoolWaterOliveDeep  = Hex("#0C4B45");
        public static readonly Color PoolCausticsWarm    = Hex("#FFFBE8");
        public static readonly Color PoolCausticsWater   = Hex("#CEF2E8");
        public static readonly Color PoolSunKeyWarm      = Hex("#FFF8E6");
        public static readonly Color PoolFillCream       = Hex("#F7F4E9");
        public static readonly Color PoolBounceWarm      = Hex("#F5F1E5");
        public static readonly Color PoolAmbientSky      = Hex("#C2BDA9");
        public static readonly Color PoolAmbientEquator  = Hex("#ABA694");
        public static readonly Color PoolAmbientGround   = Hex("#908C7B");
        public static readonly Color PoolHazeCream       = Hex("#ECEAE0");
        public static readonly Color PoolLadderSteel     = Hex("#EBEAE6");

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
