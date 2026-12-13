// The light that hangs around the dots. A blur effect of Windows would do the same, but the whole program then
// waits for the graphics card at every single picture (5 ms and more). Here it takes a tenth of a millisecond.
using System;

namespace RetroDeck
{
    public partial class Oel
    {
        public const int HazeEdge = 5, HazeW = W + 2 * HazeEdge, HazeH = H + 2 * HazeEdge;      // it reaches a little over the edge
        public readonly int[] Haze = new int[HazeW * HazeH];
        readonly ulong[] side = new ulong[HazeW * H];           // blurred sideways; every colour has 16 bits of its own
        readonly bool[] dark = new bool[H];
        readonly ulong[] hazeRow = new ulong[HazeW];
        const ulong Half = 0x0080008000800080, Bytes = 0x00FF00FF00FF00FF;
        static readonly ulong[] Soft = Bell(1.25);

        // How much the dots at a distance of 0, 1, 2 ... count; all together 256.
        static ulong[] Bell(double wide)
        {
            var w = new double[HazeEdge + 1];
            double sum = 0;
            for (int i = 0; i <= HazeEdge; i++) { w[i] = Math.Exp(-i * i / (2 * wide * wide)); sum += i == 0 ? w[i] : 2 * w[i]; }
            var bell = new ulong[HazeEdge + 1];
            ulong rest = 256;
            for (int i = HazeEdge; i > 0; i--) { bell[i] = (ulong)Math.Round(w[i] / sum * 256); rest -= 2 * bell[i]; }
            bell[0] = rest;
            return bell;
        }

        // Blurs what comes from the given rows of dots.
        public void Spread(int top, int bottom)
        {
            for (int y = top; y <= bottom; y++)
            {
                int from = y * W, to = y * HazeW;
                Array.Clear(side, to, HazeW);
                bool none = true;
                for (int x = 0; x < W; x++)
                {
                    uint c = (uint)Halo[from + x];
                    if (c == 0) continue;
                    none = false;
                    ulong v = (c & 0xFF00FF) | (ulong)((c >> 8) & 0xFF00FF) << 32;
                    int at = to + x + HazeEdge;
                    side[at] += v * Soft[0];
                    for (int k = 1; k <= HazeEdge; k++) { ulong part = v * Soft[k]; side[at - k] += part; side[at + k] += part; }
                }
                dark[y] = none;
                if (!none) for (int x = to; x < to + HazeW; x++) side[x] = ((side[x] + Half) >> 8) & Bytes;
            }
            for (int y = top; y <= bottom + 2 * HazeEdge; y++)          // rows of the haze: row 0 lies HazeEdge above the dots
            {
                Array.Clear(hazeRow, 0, HazeW);
                for (int k = -HazeEdge; k <= HazeEdge; k++)
                {
                    int row = y - HazeEdge + k;
                    if (row < 0 || row >= H || dark[row]) continue;
                    ulong much = Soft[Math.Abs(k)];
                    if (much == 0) continue;
                    for (int x = 0, at = row * HazeW; x < hazeRow.Length; x++, at++) hazeRow[x] += side[at] * much;
                }
                for (int x = 0, to = y * HazeW; x < hazeRow.Length; x++, to++)
                {
                    ulong v = ((hazeRow[x] + Half) >> 8) & Bytes;
                    Haze[to] = (int)((uint)v | (uint)(v >> 32) << 8);
                }
            }
        }
    }
}
