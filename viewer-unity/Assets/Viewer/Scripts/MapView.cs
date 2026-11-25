using UnityEngine;

namespace TccViewer
{
    /// <summary>
    /// Um mapa posto no mundo: alturas e cores por célula, conversão célula ↔ posição.
    /// A célula (x, y) do arquivo ocupa X ∈ [x, x+1] e Z ∈ [H−y−1, H−y] (vezes cellSize), a partir de Origin,
    /// de modo que, vista de cima com o norte para +Z, a orientação é a mesma das figuras do TCC.
    /// </summary>
    public sealed class MapView
    {
        public readonly MapData Map;
        public readonly BiomeConfig Config;
        public readonly Vector3 Origin;
        public readonly float[,] CellHeight;   // [y, x], em unidades do mundo
        public readonly Color[,] CellColor;
        public readonly bool[,] Walkable;
        public float[,] CornerHeight;          // [cy, cx], (H+1)×(W+1), preenchido pelo TerrainBuilder (modo contínuo)
        public bool BlockMode;

        public int W => Map.Width;
        public int H => Map.Height;
        public float CellSize => Config.cellSize;

        public MapView(MapData map, BiomeConfig cfg, Vector3 origin)
        {
            Map = map;
            Config = cfg;
            Origin = origin;
            CellHeight = new float[H, W];
            CellColor = new Color[H, W];
            Walkable = new bool[H, W];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                TileInfo t = map.HasTiles ? map.TileById(map.Tiles[y, x]) : null;
                BiomeEntry e = t != null ? cfg.Find(t.Name) : null;
                float h = e != null ? e.height : (t != null ? t.BaseHeight : 0f);
                CellHeight[y, x] = h * cfg.heightScale * cfg.cellSize;
                CellColor[y, x] = e != null ? e.color : (t != null ? new Color(0.6f, 0.2f, 0.6f) : new Color(0.3f, 0.3f, 0.3f));
                Walkable[y, x] = e != null ? e.walkable : (t != null && t.Navigable);
            }
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;

        /// <summary>Centro da célula na superfície (altura da célula, ou da superfície suavizada se houver).</summary>
        public Vector3 CellCenter(int x, int y, float lift = 0f)
        {
            float cs = CellSize;
            float h = SurfaceHeight(x, y);
            return Origin + new Vector3((x + 0.5f) * cs, h + lift, (H - y - 0.5f) * cs);
        }

        public float SurfaceHeight(int x, int y)
        {
            if (!BlockMode && CornerHeight != null)
                return 0.25f * (CornerHeight[y, x] + CornerHeight[y, x + 1] + CornerHeight[y + 1, x] + CornerHeight[y + 1, x + 1]);
            return CellHeight[y, x];
        }

        /// <summary>Célula sob uma posição do mundo (pode cair fora do mapa).</summary>
        public void WorldToCell(Vector3 p, out int x, out int y)
        {
            Vector3 l = (p - Origin) / CellSize;
            x = Mathf.FloorToInt(l.x);
            y = H - 1 - Mathf.FloorToInt(l.z);
        }

        public Vector3 Center => Origin + new Vector3(W * CellSize * 0.5f, 0f, H * CellSize * 0.5f);
    }
}
