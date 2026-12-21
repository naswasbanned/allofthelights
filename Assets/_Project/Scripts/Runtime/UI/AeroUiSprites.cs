using System.Collections.Generic;
using UnityEngine;

namespace AllOfTheLights
{
    /// <summary>
    /// Procedural anti-aliased 9-sliced satin-matte frosted glass UI sprites matching our
    /// approved Figma "UI Design — Aero Satin (v2)" kit (Rusty Windows 7 × Old iPhone × PSP/PS3).
    /// Zero flat neon boxes, zero missing external textures, cached once at runtime.
    /// </summary>
    public static class AeroUiSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GlassPanel => GetOrCreate("glass_panel", () =>
            BuildRoundedGlassBox(96, 96, 12f, 16,
                Hex("#E2E6E7", 0.30f), Hex("#A1ACB0", 0.14f), 0.30f,
                Hex("#364147", 0.38f), Hex("#1B2226", 0.66f),
                Hex("#E8EDEE", 0.52f), Hex("#10161A", 0.62f)));

        public static Sprite GlassHeaderBar => GetOrCreate("glass_header_bar", () =>
            BuildRoundedTopBar(96, 48, 11f, 14,
                Hex("#EAEFEF", 0.34f), Hex("#BAC4C7", 0.18f), 0.48f,
                Hex("#5E696E", 0.24f), Hex("#3A4347", 0.36f),
                Hex("#FFFFFF", 0.26f)));

        public static Sprite GlassFooterBar => GetOrCreate("glass_footer_bar", () =>
            BuildRoundedBottomBar(96, 48, 11f, 14,
                Hex("#222A2E", 0.42f), Hex("#182024", 0.56f), 0.50f,
                Hex("#12181B", 0.62f), Hex("#0D1215", 0.68f),
                Hex("#E8EDEE", 0.16f)));

        public static Sprite PlayPillActive => GetOrCreate("play_pill_active", () =>
            BuildRoundedGlassBox(96, 56, 10f, 14,
                Hex("#94C3CF", 0.78f), Hex("#5D93A2", 0.64f), 0.48f,
                Hex("#34616F", 0.74f), Hex("#224550", 0.86f),
                Hex("#EEF5F7", 0.76f), Hex("#102228", 0.65f)));

        public static Sprite PlayPillHover => GetOrCreate("play_pill_hover", () =>
            BuildRoundedGlassBox(96, 56, 10f, 14,
                Hex("#AAD2DC", 0.88f), Hex("#6FA5B4", 0.76f), 0.48f,
                Hex("#3F7282", 0.82f), Hex("#2B5562", 0.92f),
                Hex("#FFFFFF", 0.88f), Hex("#102228", 0.65f)));

        public static Sprite PillIdle => GetOrCreate("pill_idle", () =>
            BuildRoundedGlassBox(96, 56, 10f, 14,
                Hex("#E2E8EA", 0.28f), Hex("#A3B1B6", 0.14f), 0.48f,
                Hex("#54646C", 0.26f), Hex("#273137", 0.46f),
                Hex("#E8EDEE", 0.44f), Hex("#12181C", 0.56f)));

        public static Sprite PillHover => GetOrCreate("pill_hover", () =>
            BuildRoundedGlassBox(96, 56, 10f, 14,
                Hex("#EEF3F5", 0.42f), Hex("#BAC8CC", 0.24f), 0.48f,
                Hex("#697A82", 0.34f), Hex("#334047", 0.56f),
                Hex("#F6F9FA", 0.64f), Hex("#12181C", 0.56f)));

        public static Sprite ActiveStepRow => GetOrCreate("active_step_row", () =>
            BuildRoundedGlassBox(96, 44, 8f, 12,
                Hex("#8EBCC8", 0.40f), Hex("#4D8A9B", 0.26f), 0.50f,
                Hex("#2E5663", 0.38f), Hex("#1E3A43", 0.50f),
                Hex("#E8EDEE", 0.54f), Hex("#102026", 0.45f)));

        public static Sprite CapsuleAero => GetOrCreate("capsule_aero", () =>
            BuildRoundedGlassBox(96, 48, 22f, 24,
                Hex("#7AA2AE", 0.50f), Hex("#547883", 0.26f), 0.48f,
                Hex("#23343C", 0.46f), Hex("#172329", 0.68f),
                Hex("#E8EDEE", 0.50f), Hex("#0E1518", 0.55f)));

        public static Sprite CapsuleFrost => GetOrCreate("capsule_frost", () =>
            BuildRoundedGlassBox(96, 48, 22f, 24,
                Hex("#C5CFD2", 0.48f), Hex("#8D9B9F", 0.24f), 0.48f,
                Hex("#343F45", 0.46f), Hex("#1F272B", 0.68f),
                Hex("#E8EDEE", 0.48f), Hex("#0E1316", 0.55f)));

        public static Sprite CapsulePatina => GetOrCreate("capsule_patina", () =>
            BuildRoundedGlassBox(96, 48, 22f, 24,
                Hex("#C2B088", 0.48f), Hex("#92805B", 0.26f), 0.48f,
                Hex("#3F3524", 0.48f), Hex("#282116", 0.68f),
                Hex("#EFE7D6", 0.48f), Hex("#15110A", 0.55f)));

        public static Sprite CapsuleRust => GetOrCreate("capsule_rust", () =>
            BuildRoundedGlassBox(96, 48, 22f, 24,
                Hex("#A6655B", 0.52f), Hex("#7F453C", 0.28f), 0.48f,
                Hex("#3E1F1B", 0.50f), Hex("#281310", 0.72f),
                Hex("#F0D9D5", 0.48f), Hex("#180A08", 0.58f)));

        public static Sprite Keycap => GetOrCreate("keycap", () =>
            BuildRoundedGlassBox(48, 36, 7f, 10,
                Hex("#F2F5F6", 0.96f), Hex("#D6DFE2", 0.90f), 0.48f,
                Hex("#BAC6CA", 0.94f), Hex("#A3B0B5", 0.98f),
                Hex("#FFFFFF", 0.85f), Hex("#202A30", 0.48f)));

        public static Sprite OrbAqua  => GetOrCreate("orb_aqua",  () => BuildAeroOrb(Hex("#8AC0CE"), Hex("#4D8A9B"), Hex("#2F6170"), Hex("#1E434F")));
        public static Sprite OrbSage  => GetOrCreate("orb_sage",  () => BuildAeroOrb(Hex("#97B089"), Hex("#6E8A63"), Hex("#496141"), Hex("#31442B")));
        public static Sprite OrbBrass => GetOrCreate("orb_brass", () => BuildAeroOrb(Hex("#D2BA8D"), Hex("#B09464"), Hex("#816840"), Hex("#5B4729")));
        public static Sprite OrbRust  => GetOrCreate("orb_rust",  () => BuildAeroOrb(Hex("#BD6F62"), Hex("#8F4337"), Hex("#682B22"), Hex("#471B15")));

        public static Sprite SoftCircle => GetOrCreate("soft_circle", () => BuildCircle(48));

        public static Sprite FogVignette => GetOrCreate("fog_vignette", () => BuildVignette(128));

        public static Sprite ScrimVertical => GetOrCreate("scrim_vertical", () =>
            BuildVerticalScrim(4, 256,
                new[] { 0f, 0.28f, 0.68f, 1f },
                new[] { Hex("#171C1F", 0.72f), Hex("#171C1F", 0.14f), Hex("#171C1F", 0.18f), Hex("#121619", 0.80f) }));

        public static Sprite ScrimActOverlay => GetOrCreate("scrim_act", () =>
            BuildVerticalScrim(4, 256,
                new[] { 0f, 0.48f, 0.52f, 1f },
                new[] { Hex("#151B1F", 0.56f), Hex("#14191D", 0.42f), Hex("#101417", 0.52f), Hex("#0B0E11", 0.68f) }));

        public static Sprite ScrimLose => GetOrCreate("scrim_lose", () =>
            BuildVerticalScrim(4, 256,
                new[] { 0f, 0.50f, 1f },
                new[] { Hex("#1D1716", 0.78f), Hex("#141315", 0.86f), Hex("#0B0B0D", 0.94f) }));

        public static Sprite PlayGlyph => GetOrCreate("glyph_play", () => BuildPlayTriangle(48, Hex("#EFF4F5")));
        public static Sprite ExclamGlyph => GetOrCreate("glyph_exclam", () => BuildExclamation(48, Hex("#F2EDE5")));
        public static Sprite CheckGlyph => GetOrCreate("glyph_check", () => BuildCheckmark(36, Hex("#EFF4F0")));

        private static Sprite GetOrCreate(string key, System.Func<Sprite> factory)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            s = factory();
            Cache[key] = s;
            return s;
        }

        private static Color Hex(string hex, float a = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) { c.a = a; return c; }
            return new Color(1f, 0f, 1f, a);
        }

        private static float SdfRoundedBox(Vector2 p, Vector2 halfSize, float r)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x) - halfSize.x + r, Mathf.Abs(p.y) - halfSize.y + r);
            return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - r;
        }

        private static Sprite BuildRoundedGlassBox(int w, int h, float radius, int border,
            Color top, Color midTop, float splitPos, Color midBot, Color bot,
            Color innerRim, Color outerRim)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);

            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y / (float)(h - 1)); // 0=top, 1=bottom
                Color fill;
                if (v < splitPos - 0.015f) fill = Color.Lerp(top, midTop, v / Mathf.Max(0.01f, splitPos));
                else if (v > splitPos + 0.015f) fill = Color.Lerp(midBot, bot, (v - splitPos) / Mathf.Max(0.01f, 1f - splitPos));
                else fill = Color.Lerp(midTop, midBot, (v - (splitPos - 0.015f)) / 0.03f);

                for (int x = 0; x < w; x++)
                {
                    float sdf = SdfRoundedBox(new Vector2(x, y) - center, half, radius);
                    float edgeAlpha = Mathf.Clamp01(0.5f - sdf);
                    if (edgeAlpha <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color c = fill;
                    // Double Win7 Aero bevel rim: outer dark hairline + crisp inner silver-white lip
                    if (sdf > -1.35f) c = Color.Lerp(c, outerRim, Mathf.Clamp01((sdf + 1.35f) / 1.1f) * outerRim.a);
                    else if (sdf > -2.85f)
                    {
                        float t = 1f - Mathf.Abs(sdf + 2.05f) / 0.85f;
                        c = Color.Lerp(c, new Color(innerRim.r, innerRim.g, innerRim.b, 1f), Mathf.Clamp01(t) * innerRim.a);
                    }
                    // Subtle top-lip specular sheen (Win7 / iOS glass signature)
                    if (v < 0.14f && sdf < -1.8f)
                        c = Color.Lerp(c, Color.white, (1f - v / 0.14f) * 0.12f);

                    c.a *= edgeAlpha;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        private static Sprite BuildRoundedTopBar(int w, int h, float radius, int border,
            Color top, Color midTop, float splitPos, Color midBot, Color bot, Color bottomLine)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);

            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y / (float)(h - 1));
                Color fill = v < splitPos ? Color.Lerp(top, midTop, v / splitPos) : Color.Lerp(midBot, bot, (v - splitPos) / (1f - splitPos));
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float sdf = p.y > 0f ? SdfRoundedBox(p, half, radius) : Mathf.Max(Mathf.Abs(p.x) - half.x, -p.y - half.y);
                    float ea = Mathf.Clamp01(0.5f - sdf);
                    if (ea <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    Color c = fill;
                    if (y == 0) c = Color.Lerp(c, bottomLine, bottomLine.a);
                    c.a *= ea;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, 4, border, border));
        }

        private static Sprite BuildRoundedBottomBar(int w, int h, float radius, int border,
            Color top, Color midTop, float splitPos, Color midBot, Color bot, Color topLine)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);

            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y / (float)(h - 1));
                Color fill = v < splitPos ? Color.Lerp(top, midTop, v / splitPos) : Color.Lerp(midBot, bot, (v - splitPos) / (1f - splitPos));
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float sdf = p.y < 0f ? SdfRoundedBox(p, half, radius) : Mathf.Max(Mathf.Abs(p.x) - half.x, p.y - half.y);
                    float ea = Mathf.Clamp01(0.5f - sdf);
                    if (ea <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }
                    Color c = fill;
                    if (y == h - 1) c = Color.Lerp(c, topLine, topLine.a);
                    c.a *= ea;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, 4));
        }

        private static Sprite BuildAeroOrb(Color top, Color mid, Color bot, Color edge)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float outerR = size * 0.46f;
            float innerR = size * 0.37f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float r = p.magnitude;
                    float outerA = Mathf.Clamp01(outerR - r + 0.8f);
                    if (outerA <= 0f) { tex.SetPixel(x, y, Color.clear); continue; }

                    float ny = p.y / outerR; // +1 top, -1 bottom
                    // Double frosted silver bezel ring (Win7 Power Orb!)
                    Color bezel = Color.Lerp(Hex("#7C8990"), Hex("#EAEFF0"), Mathf.Clamp01((ny + 1f) * 0.5f));
                    if (r > outerR - 2.0f) bezel = Color.Lerp(bezel, Hex("#1A2226"), 0.55f);

                    if (r > innerR)
                    {
                        float innerLip = Mathf.Clamp01((innerR + 2.2f - r) / 2.2f);
                        bezel = Color.Lerp(bezel, Hex("#161E22"), innerLip * 0.52f);
                        bezel.a = outerA * 0.94f;
                        tex.SetPixel(x, y, bezel);
                        continue;
                    }

                    // Satin-matte gradient glass dome
                    float dy = 1f - ((p.y / innerR) * 0.5f + 0.5f); // 0 top, 1 bottom
                    Color dome = dy < 0.48f ? Color.Lerp(top, mid, dy / 0.48f) : Color.Lerp(mid, bot, (dy - 0.48f) / 0.52f);
                    float rimDark = Mathf.SmoothStep(0.68f, 1.0f, r / innerR);
                    dome = Color.Lerp(dome, edge, rimDark * 0.65f);

                    // Soft satin top-half crescent highlight (matte-shiny, NOT overly glossy!)
                    Vector2 sp = new Vector2(p.x / (innerR * 0.72f), (p.y - innerR * 0.34f) / (innerR * 0.42f));
                    float sheenDist = sp.magnitude;
                    if (sheenDist < 1f && p.y > 0f)
                    {
                        float sa = Mathf.Clamp01((1f - sheenDist) * 1.4f) * Mathf.Clamp01(p.y / (innerR * 0.48f));
                        dome = Color.Lerp(dome, Color.white, sa * 0.38f);
                    }

                    dome.a = 1f;
                    tex.SetPixel(x, y, dome);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Vector2 c = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float rad = size * 0.46f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(rad - (new Vector2(x, y) - c).magnitude + 0.7f)));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildVignette(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0.35f, 1.35f, Mathf.Sqrt(nx * nx + ny * ny))));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildVerticalScrim(int w, int h, float[] stops, Color[] cols)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float v = 1f - (y / (float)(h - 1));
                Color c = cols[cols.Length - 1];
                for (int i = 0; i < stops.Length - 1; i++)
                {
                    if (v >= stops[i] && v <= stops[i + 1])
                    {
                        float t = (v - stops[i]) / Mathf.Max(0.0001f, stops[i + 1] - stops[i]);
                        c = Color.Lerp(cols[i], cols[i + 1], t);
                        break;
                    }
                }
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildPlayTriangle(int size, Color col)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    float left = 0.34f;
                    float right = 0.72f;
                    float halfH = Mathf.Lerp(0.28f, 0f, Mathf.Clamp01((nx - left) / (right - left)));
                    bool inside = nx >= left && nx <= right && Mathf.Abs(ny - 0.5f) <= halfH;
                    tex.SetPixel(x, y, inside ? col : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildExclamation(int size, Color col)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            {
                float ny = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (float)(size - 1);
                    bool stem = Mathf.Abs(nx - 0.5f) <= 0.065f && ny >= 0.38f && ny <= 0.76f;
                    bool dot = (new Vector2(nx - 0.5f, ny - 0.24f)).magnitude <= 0.072f;
                    tex.SetPixel(x, y, (stem || dot) ? col : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildCheckmark(int size, Color col)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Vector2 a = new Vector2(0.22f, 0.48f);
            Vector2 b = new Vector2(0.42f, 0.28f);
            Vector2 d = new Vector2(0.78f, 0.70f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x / (float)(size - 1), y / (float)(size - 1));
                    float dist = Mathf.Min(DistToSeg(p, a, b), DistToSeg(p, b, d));
                    tex.SetPixel(x, y, new Color(col.r, col.g, col.b, Mathf.Clamp01((0.085f - dist) * 28f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static float DistToSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }
    }
}
