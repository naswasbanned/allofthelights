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
        public static readonly Color WallSterileWhite  = Hex("#D8DEE2");
        public static readonly Color WallAccentAero    = Hex("#3FA6C9");
        public static readonly Color WallTrimCharcoal  = Hex("#2A3038");
        public static readonly Color FloorLinoleum     = Hex("#323942");
        public static readonly Color CeilingAcoustic   = Hex("#8E969C");
        public static readonly Color DoorWoodSlate     = Hex("#534137");
        public static readonly Color MetalBrushed      = Hex("#7A8692");
        public static readonly Color PropMutedSlate    = Hex("#4A535E");
        public static readonly Color GlassAeroTint     = Hex("#6EC4DE", 0.36f);
        public static readonly Color GlassAeroEmission = Hex("#16394D");

        // --- Lighting & Trilight Gradient Ambient ---
        public static readonly Color LightOffice         = Hex("#F5F1E2");
        public static readonly Color LightMoon           = Hex("#7FB5F0");
        public static readonly Color LightFlashlight     = Hex("#FFF3D9");
        public static readonly Color LightElevatorCabin  = Hex("#F5CA88");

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
