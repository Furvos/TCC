using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TccViewer
{
    /// <summary>
    /// Constrói o terreno de um mapa em pedaços (chunks) de até 64×64 células, com MeshCollider.
    /// Modo contínuo: alturas nos cantos das células (média das vizinhas + suavização configurável), cor sólida por célula.
    /// Modo em blocos: um prisma por célula, mostrando a grade crua do WFC.
    /// </summary>
    public static class TerrainBuilder
    {
        public const int ChunkSize = 64;

        public static GameObject Build(MapView v, Material material, Transform parent)
        {
            var root = new GameObject(v.BlockMode ? "Terreno (blocos)" : "Terreno (contínuo)");
            root.transform.SetParent(parent, false);
            if (!v.BlockMode) ComputeCorners(v);
            else v.CornerHeight = null;

            for (int cy = 0; cy < v.H; cy += ChunkSize)
            for (int cx = 0; cx < v.W; cx += ChunkSize)
            {
                int x1 = Mathf.Min(cx + ChunkSize, v.W), y1 = Mathf.Min(cy + ChunkSize, v.H);
                Mesh mesh = v.BlockMode ? BlockChunk(v, cx, cy, x1, y1) : SmoothChunk(v, cx, cy, x1, y1);
                var go = new GameObject($"chunk_{cx}_{cy}");
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
            return root;
        }

        // ------------------------------------------------------------------ contínuo
        private static void ComputeCorners(MapView v)
        {
            int W = v.W, H = v.H;
            var c = new float[H + 1, W + 1];
            for (int y = 0; y <= H; y++)
            for (int x = 0; x <= W; x++)
            {
                float s = 0; int n = 0;
                for (int dy = -1; dy <= 0; dy++)
                for (int dx = -1; dx <= 0; dx++)
                {
                    int xx = x + dx, yy = y + dy;
                    if (!v.InBounds(xx, yy)) continue;
                    s += v.CellHeight[yy, xx];
                    n++;
                }
                c[y, x] = s / n;
            }
            var tmp = new float[H + 1, W + 1];
            float k = v.Config.smoothingStrength;
            for (int pass = 0; pass < v.Config.smoothingPasses; pass++)
            {
                for (int y = 0; y <= H; y++)
                for (int x = 0; x <= W; x++)
                {
                    float s = 0; int n = 0;
                    if (x > 0) { s += c[y, x - 1]; n++; }
                    if (x < W) { s += c[y, x + 1]; n++; }
                    if (y > 0) { s += c[y - 1, x]; n++; }
                    if (y < H) { s += c[y + 1, x]; n++; }
                    tmp[y, x] = Mathf.Lerp(c[y, x], s / n, k);
                }
                var sw = c; c = tmp; tmp = sw;
            }
            v.CornerHeight = c;
        }

        private static Vector3 Corner(MapView v, int cx, int cy) =>
            new Vector3(cx * v.CellSize, v.CornerHeight[cy, cx], (v.H - cy) * v.CellSize) + v.Origin;

        private static Vector3 CornerNormal(MapView v, int cx, int cy)
        {
            float l = v.CornerHeight[cy, Mathf.Max(cx - 1, 0)], r = v.CornerHeight[cy, Mathf.Min(cx + 1, v.W)];
            float u = v.CornerHeight[Mathf.Max(cy - 1, 0), cx], d = v.CornerHeight[Mathf.Min(cy + 1, v.H), cx];
            // +Z do mundo = −y do mapa
            return new Vector3(l - r, 2f * v.CellSize, d - u).normalized;
        }

        private static Mesh SmoothChunk(MapView v, int x0, int y0, int x1, int y1)
        {
            int cells = (x1 - x0) * (y1 - y0);
            var verts = new List<Vector3>(cells * 4);
            var norms = new List<Vector3>(cells * 4);
            var cols = new List<Color>(cells * 4);
            var tris = new List<int>(cells * 6);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int b = verts.Count;
                // v0 = canto superior esquerdo visto de cima; sentido horário = normal para cima na Unity
                verts.Add(Corner(v, x, y)); norms.Add(CornerNormal(v, x, y));
                verts.Add(Corner(v, x + 1, y)); norms.Add(CornerNormal(v, x + 1, y));
                verts.Add(Corner(v, x + 1, y + 1)); norms.Add(CornerNormal(v, x + 1, y + 1));
                verts.Add(Corner(v, x, y + 1)); norms.Add(CornerNormal(v, x, y + 1));
                Color col = linear ? v.CellColor[y, x].linear : v.CellColor[y, x];
                cols.Add(col); cols.Add(col); cols.Add(col); cols.Add(col);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
            }
            return MakeMesh(verts, norms, cols, tris);
        }

        // ------------------------------------------------------------------ blocos
        private static Mesh BlockChunk(MapView v, int x0, int y0, int x1, int y1)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var cols = new List<Color>();
            var tris = new List<int>();
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float cs = v.CellSize;
            float minH = float.MaxValue;
            for (int y = 0; y < v.H; y++) for (int x = 0; x < v.W; x++) minH = Mathf.Min(minH, v.CellHeight[y, x]);
            float baseH = minH - v.Config.blockBaseDepth * cs;

            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                float h = v.CellHeight[y, x];
                Color top = linear ? v.CellColor[y, x].linear : v.CellColor[y, x];
                Color side = top * 0.72f; side.a = 1f;
                float xa = x * cs, xb = (x + 1) * cs, zt = (v.H - y) * cs, zb = (v.H - y - 1) * cs;
                Quad(verts, norms, cols, tris, Vector3.up, top,
                    new Vector3(xa, h, zt), new Vector3(xb, h, zt), new Vector3(xb, h, zb), new Vector3(xa, h, zb), v.Origin);
                // lados: só onde a vizinha é mais baixa (ou fora do mapa)
                float hn;
                hn = v.InBounds(x, y - 1) ? v.CellHeight[y - 1, x] : baseH;           // norte (+Z)
                if (hn < h) Quad(verts, norms, cols, tris, Vector3.forward, side,
                    new Vector3(xb, h, zt), new Vector3(xa, h, zt), new Vector3(xa, hn, zt), new Vector3(xb, hn, zt), v.Origin);
                hn = v.InBounds(x, y + 1) ? v.CellHeight[y + 1, x] : baseH;           // sul (−Z)
                if (hn < h) Quad(verts, norms, cols, tris, Vector3.back, side,
                    new Vector3(xa, h, zb), new Vector3(xb, h, zb), new Vector3(xb, hn, zb), new Vector3(xa, hn, zb), v.Origin);
                hn = v.InBounds(x + 1, y) ? v.CellHeight[y, x + 1] : baseH;           // leste (+X)
                if (hn < h) Quad(verts, norms, cols, tris, Vector3.right, side,
                    new Vector3(xb, h, zb), new Vector3(xb, h, zt), new Vector3(xb, hn, zt), new Vector3(xb, hn, zb), v.Origin);
                hn = v.InBounds(x - 1, y) ? v.CellHeight[y, x - 1] : baseH;           // oeste (−X)
                if (hn < h) Quad(verts, norms, cols, tris, Vector3.left, side,
                    new Vector3(xa, h, zt), new Vector3(xa, h, zb), new Vector3(xa, hn, zb), new Vector3(xa, hn, zt), v.Origin);
            }
            return MakeMesh(verts, norms, cols, tris);
        }

        /// <summary>Quadrilátero a-b-c-d em sentido horário visto de fora (frente na Unity).</summary>
        private static void Quad(List<Vector3> verts, List<Vector3> norms, List<Color> cols, List<int> tris,
                                 Vector3 n, Color c, Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 origin)
        {
            int i = verts.Count;
            verts.Add(a + origin); verts.Add(b + origin); verts.Add(cc + origin); verts.Add(d + origin);
            norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
            cols.Add(c); cols.Add(c); cols.Add(c); cols.Add(c);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }

        private static Mesh MakeMesh(List<Vector3> verts, List<Vector3> norms, List<Color> cols, List<int> tris)
        {
            var m = new Mesh();
            if (verts.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetColors(cols);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
