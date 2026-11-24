using System;
using System.IO;
using Wfc.Core.Layout;
using Wfc.Core.Tiles;
using Wfc.Evaluation;
using Wfc.IO;

namespace Wfc.Evaluation.Tests
{
    /// <summary>
    /// Mapas desenhados em texto para os testes. Legenda:
    /// # border · . grass · F forest · h hill · M mountain · ~ river · L lake · s sand · = path · b bridge
    /// S spawn (grass) · G objetivo (grass)
    /// </summary>
    internal sealed class AsciiMap
    {
        private static Tileset? _tileset;
        public static Tileset Tileset => _tileset ??= TilesetLoader.LoadFile(
            Path.Combine(AppContext.BaseDirectory, "TestData", "tileset.json"));

        public static TileRoles Roles => new TileRoles(Tileset);

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int[] Tiles { get; private set; } = Array.Empty<int>();
        public GridPoint Spawn { get; private set; }
        public GridPoint Goal { get; private set; }

        public static AsciiMap Parse(params string[] rows)
        {
            var ts = Tileset;
            var m = new AsciiMap { Height = rows.Length, Width = rows[0].Length };
            m.Tiles = new int[m.Width * m.Height];
            for (int y = 0; y < m.Height; y++)
            {
                if (rows[y].Length != m.Width) throw new ArgumentException($"Linha {y} com largura diferente.");
                for (int x = 0; x < m.Width; x++)
                {
                    char ch = rows[y][x];
                    string name = ch switch
                    {
                        '#' => "border", '.' => "grass", 'F' => "forest", 'h' => "hill", 'M' => "mountain",
                        '~' => "river", 'L' => "lake", 's' => "sand", '=' => "path", 'b' => "bridge",
                        'S' => "grass", 'G' => "grass",
                        _ => throw new ArgumentException($"Caractere desconhecido: {ch}"),
                    };
                    m.Tiles[y * m.Width + x] = ts.IndexOf(name);
                    if (ch == 'S') m.Spawn = new GridPoint(x, y);
                    if (ch == 'G') m.Goal = new GridPoint(x, y);
                }
            }
            return m;
        }

        /// <summary>
        /// Avalia o mapa. Por padrão a exigência de presença (D-031) fica desligada, para que cada teste
        /// isole uma regra; os testes de presença passam a exigência explicitamente.
        /// </summary>
        public MapEvaluation Evaluate(ViolationNormalization? norm = null, PresenceRequirement? presence = null, TileRoles? roles = null)
        {
            var ev = new MapEvaluator(roles ?? Roles, Width, Height) { Presence = presence ?? PresenceRequirement.None };
            if (norm != null) ev.Normalization = norm;
            return ev.Evaluate(Tiles, Spawn, Goal);
        }
    }
}
