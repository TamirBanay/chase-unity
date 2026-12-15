using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Chase.EditorTools
{
    /// <summary>
    /// Writes an animated GIF from frames of the same size. One shared 256-colour palette is built
    /// with median cut over all frames, then every frame is LZW-compressed. Editor-only, used by AutoShot.
    /// </summary>
    public static class GifWriter
    {
        /// <param name="frames">Pixels in Unity order (bottom row first).</param>
        /// <param name="delay">Time per frame in hundredths of a second.</param>
        public static void Write(string path, List<Color32[]> frames, int width, int height, int delay)
        {
            var palette = BuildPalette(frames);
            var lookup = new byte[32768];
            for (int i = 0; i < lookup.Length; i++)
                lookup[i] = Nearest(palette, (i >> 10) * 8 + 4, ((i >> 5) & 31) * 8 + 4, (i & 31) * 8 + 4);

            using var s = new BinaryWriter(File.Create(path));
            s.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));
            s.Write((ushort)width);
            s.Write((ushort)height);
            s.Write((byte)0xF7); // global colour table, 8 bits per colour, 256 entries
            s.Write((byte)0);
            s.Write((byte)0);
            foreach (var c in palette) { s.Write(c.r); s.Write(c.g); s.Write(c.b); }

            // loop forever
            s.Write(new byte[] { 0x21, 0xFF, 11 });
            s.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            s.Write(new byte[] { 3, 1, 0, 0, 0 });

            var indices = new byte[width * height];
            foreach (var frame in frames)
            {
                s.Write(new byte[] { 0x21, 0xF9, 4, 0 });
                s.Write((ushort)delay);
                s.Write(new byte[] { 0, 0 });

                s.Write((byte)0x2C);
                s.Write((ushort)0); s.Write((ushort)0);
                s.Write((ushort)width); s.Write((ushort)height);
                s.Write((byte)0);

                for (int y = 0; y < height; y++)
                {
                    int src = (height - 1 - y) * width, dst = y * width; // GIF rows go top to bottom
                    for (int x = 0; x < width; x++)
                    {
                        var c = frame[src + x];
                        indices[dst + x] = lookup[((c.r >> 3) << 10) | ((c.g >> 3) << 5) | (c.b >> 3)];
                    }
                }
                Lzw(s, indices);
            }
            s.Write((byte)0x3B);
        }

        // ---------- palette: median cut over a 15-bit colour histogram ----------

        static Color32[] BuildPalette(List<Color32[]> frames)
        {
            var counts = new int[32768];
            foreach (var f in frames)
                for (int i = 0; i < f.Length; i += 3) // every third pixel is plenty
                    counts[((f[i].r >> 3) << 10) | ((f[i].g >> 3) << 5) | (f[i].b >> 3)]++;

            var colours = new List<int>();
            for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) colours.Add(i);

            var boxes = new List<List<int>> { colours };
            while (boxes.Count < 256)
            {
                // split the box with the widest colour range
                int best = -1, bestRange = 0, bestChannel = 0;
                for (int b = 0; b < boxes.Count; b++)
                {
                    if (boxes[b].Count < 2) continue;
                    for (int ch = 0; ch < 3; ch++)
                    {
                        int lo = 31, hi = 0;
                        foreach (var c in boxes[b]) { int v = Channel(c, ch); if (v < lo) lo = v; if (v > hi) hi = v; }
                        if (hi - lo > bestRange) { bestRange = hi - lo; best = b; bestChannel = ch; }
                    }
                }
                if (best < 0) break;

                var box = boxes[best];
                int channel = bestChannel;
                box.Sort((a, b) => Channel(a, channel).CompareTo(Channel(b, channel)));
                long total = 0, half = 0;
                foreach (var c in box) total += counts[c];
                int cut = 1;
                for (int i = 0; i < box.Count - 1; i++)
                {
                    half += counts[box[i]];
                    if (half * 2 >= total) { cut = i + 1; break; }
                }
                boxes[best] = box.GetRange(0, cut);
                boxes.Add(box.GetRange(cut, box.Count - cut));
            }

            var palette = new Color32[256];
            for (int b = 0; b < boxes.Count; b++)
            {
                long r = 0, g = 0, bl = 0, n = 0;
                foreach (var c in boxes[b])
                {
                    int w = counts[c];
                    r += Channel(c, 0) * w; g += Channel(c, 1) * w; bl += Channel(c, 2) * w; n += w;
                }
                if (n == 0) n = 1;
                palette[b] = new Color32((byte)(r * 8 / n + 4), (byte)(g * 8 / n + 4), (byte)(bl * 8 / n + 4), 255);
            }
            return palette;
        }

        static int Channel(int c, int ch) => ch == 0 ? c >> 10 : ch == 1 ? (c >> 5) & 31 : c & 31;

        static byte Nearest(Color32[] palette, int r, int g, int b)
        {
            int best = 0, bestD = int.MaxValue;
            for (int i = 0; i < palette.Length; i++)
            {
                int dr = palette[i].r - r, dg = palette[i].g - g, db = palette[i].b - b;
                int d = 2 * dr * dr + 4 * dg * dg + 3 * db * db;
                if (d < bestD) { bestD = d; best = i; }
            }
            return (byte)best;
        }

        // ---------- LZW, as the GIF format wants it ----------

        static void Lzw(BinaryWriter s, byte[] pixels)
        {
            const int MinCode = 8, Clear = 1 << MinCode, End = Clear + 1, MaxCodes = 4096;
            s.Write((byte)MinCode);

            var output = new List<byte>();
            int bitBuffer = 0, bitCount = 0;
            void Emit(int code, int size)
            {
                bitBuffer |= code << bitCount;
                bitCount += size;
                while (bitCount >= 8) { output.Add((byte)bitBuffer); bitBuffer >>= 8; bitCount -= 8; }
            }

            var table = new Dictionary<int, int>();
            int next = End + 1, codeSize = MinCode + 1;
            Emit(Clear, codeSize);

            int prefix = pixels[0];
            for (int i = 1; i < pixels.Length; i++)
            {
                int k = pixels[i];
                int key = (prefix << 8) | k;
                if (table.TryGetValue(key, out int code)) { prefix = code; continue; }

                Emit(prefix, codeSize);
                if (next < MaxCodes)
                {
                    table[key] = next++;
                    if (next > (1 << codeSize) && codeSize < 12) codeSize++;
                }
                else
                {
                    Emit(Clear, codeSize);
                    table.Clear();
                    next = End + 1;
                    codeSize = MinCode + 1;
                }
                prefix = k;
            }
            Emit(prefix, codeSize);
            Emit(End, codeSize);
            if (bitCount > 0) output.Add((byte)bitBuffer);

            for (int i = 0; i < output.Count; i += 255)
            {
                int n = Mathf.Min(255, output.Count - i);
                s.Write((byte)n);
                for (int j = 0; j < n; j++) s.Write(output[i + j]);
            }
            s.Write((byte)0);
        }
    }
}
