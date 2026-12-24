using UnityEditor;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Draws the road texture (Resources/World/Road.png): 2 x 2 city cells of asphalt with lane lines, crossings, stop lines,
    /// cracks, repairs and manholes. It tiles, with a junction at each cell corner, so one ground quad shows the whole city.
    /// Alpha is smoothness: puddles are smooth, so they shine in the rain.
    ///   Unity -batchmode -quit -projectPath . -executeMethod Chase.EditorTools.SurfaceBaker.Bake (it calls this)
    /// </summary>
    public static class RoadBaker
    {
        const int Size = 2048, Cells = 2;
        const float World = Cells * Cfg.Cell, PerPixel = World / Size;
        const string Path = "Assets/Resources/World/Road.png";

        /// <summary>A photo of asphalt, laid over the drawn road (set by SurfaceBaker).</summary>
        public static Texture2D Asphalt;

        public static void Bake()
        {
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                px[y * Size + x] = At((x + .5f) * PerPixel, (y + .5f) * PerPixel);

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            System.IO.Directory.CreateDirectory("Assets/Resources/World");
            System.IO.File.WriteAllBytes(Path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(Path);

            var imp = (TextureImporter)AssetImporter.GetAtPath(Path);
            imp.mipmapEnabled = true;            // without mipmaps the lines shimmer far up the screen
            imp.anisoLevel = 8;                  // the camera is tilted
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.maxTextureSize = Size;
            imp.alphaIsTransparency = false;     // alpha is smoothness, not opacity
            imp.SaveAndReimport();
            Debug.Log("RoadBaker saved " + Path);
        }

        static Color At(float x, float z)
        {
            const float C = Cfg.Cell, R = Cfg.Road;
            // distance from the nearest road centre line on each axis (signed), and the position along the cell
            float dx = x - Mathf.Round(x / C) * C, dz = z - Mathf.Round(z / C) * C;
            float ax = Mathf.Abs(dx), az = Mathf.Abs(dz);
            bool onX = ax < R, onZ = az < R; // on a road running along Z, along X

            // asphalt: broad stains, fine grain, and lanes polished by tyres
            float broad = Noise(x, z, 5), fine = Noise(x, z, 160), grain = Noise(x, z, 640);
            float v = .235f + (broad - .5f) * .07f + (fine - .5f) * .035f + (grain - .5f) * .05f;
            if (onX != onZ)
            {
                float across = onX ? ax : az;
                v -= .022f * Mathf.Exp(-Sq((across - 1.05f) / .3f)) + .022f * Mathf.Exp(-Sq((across - 2.45f) / .3f));
                v -= .05f * Mathf.SmoothStep(0f, 1f, (across - 3.1f) / .9f); // dirt gathers at the kerb
            }

            // repaired patches and thin cracks
            float patch = Noise(x + 11f, z + 3f, 9);
            if (patch > .73f) v -= .035f;
            float crack = Mathf.Abs(Noise(x + 5f, z + 17f, 14) - .5f);
            if (crack < .006f && broad > .5f) v -= .07f;

            if (Asphalt) v *= Mathf.Clamp(1f + (Asphalt.GetPixelBilinear(x / 8f, z / 8f).grayscale / .33f - 1f) * 1.6f, .5f, 1.7f);
            v *= .62f; // wet asphalt is nearly black
            var c = new Color(v * .97f, v, v * 1.05f);
            float smooth = .22f + .6f * Mathf.SmoothStep(0f, 1f, (Noise(x + 23f, z + 7f, 7) - .56f) / .12f); // puddles

            // paint, worn away in places
            float wear = Mathf.Lerp(.45f, 1f, Mathf.SmoothStep(0f, 1f, (Noise(x, z, 130) - .25f) / .35f));
            var white = new Color(.66f, .67f, .66f); var yellow = new Color(.72f, .5f, .13f);
            float w = 0f, ye = 0f;
            if (onX && !onZ) Lines(ax, az, dx * dz < 0f, ref w, ref ye);
            if (onZ && !onX) Lines(az, ax, dx * dz > 0f, ref w, ref ye);
            c = Color.Lerp(c, yellow, ye * wear);
            c = Color.Lerp(c, white, w * wear);

            // manholes: one on some roads, in a lane
            Manhole(new Vector2(x - 21.75f, z - 8.6f), ref c);
            Manhole(new Vector2(x - 31f, z - 18.2f), ref c);

            c.a = Mathf.Lerp(smooth, .3f, Mathf.Max(w, ye));
            return c;
        }

        /// <summary>across: distance from the centre line. along: distance from the junction's centre. toward: the lane driving to it.</summary>
        static void Lines(float across, float along, bool toward, ref float white, ref float yellow)
        {
            const float R = Cfg.Road;
            if (along > R + 2.6f)
            {
                yellow = Mathf.Max(yellow, Band(across, .17f, .06f));   // double centre line
                white = Mathf.Max(white, Band(across, 3.55f, .05f));    // edge line
            }
            if (along > R + .25f && along < R + 1.75f)                  // zebra crossing
            {
                float k = Mathf.Repeat(across + .3f, 1.2f);
                if (across < R - .35f) white = Mathf.Max(white, Mathf.Clamp01((.3f - Mathf.Abs(k - .3f)) / PerPixel));
            }
            // stop line, only in the lane that drives toward the junction (traffic keeps right)
            if (toward && across > .4f && across < 3.5f) white = Mathf.Max(white, Band(along, R + 2.25f, .15f));
        }

        static void Manhole(Vector2 p, ref Color c)
        {
            float d = p.magnitude;
            if (d > .42f) return;
            float ridge = d > .34f ? .12f : .19f + .05f * Mathf.Sign(Mathf.Sin(p.x * 42f) * Mathf.Sin(p.y * 42f));
            c = new Color(ridge, ridge * 1.02f, ridge * 1.08f);
        }

        static float Band(float v, float centre, float half) => Mathf.Clamp01((half - Mathf.Abs(v - centre)) / PerPixel + .5f);
        static float Sq(float v) => v * v;

        /// <summary>Smooth value noise with 'waves' waves across the texture; it wraps, so the texture tiles.</summary>
        static float Noise(float x, float z, int waves)
        {
            float u = Mathf.Repeat(x / World, 1f) * waves, v = Mathf.Repeat(z / World, 1f) * waves;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            float fu = u - i, fv = v - j;
            fu = fu * fu * (3f - 2f * fu); fv = fv * fv * (3f - 2f * fv);
            float H(int a, int b) => CityGrid.Hash(a % waves + waves * 7, b % waves + waves * 3);
            return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), fu), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), fu), fv);
        }
    }
}
