using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace TccViewer
{
    /// <summary>Uma entrada da tabela de módulos do arquivo de mapa.</summary>
    public sealed class TileInfo
    {
        public int Id;
        public string Name;
        public string Category;
        public float BaseHeight;
        public bool Navigable;
    }

    /// <summary>Posição de célula na grade completa (com borda). y cresce para baixo, como no arquivo.</summary>
    public struct Cell
    {
        public int X, Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public override string ToString() => $"({X}, {Y})";
    }

    /// <summary>
    /// Mapa no formato v1 (docs/MAP_FORMAT.md). O viewer só conhece este contrato, nunca o código dos geradores.
    /// </summary>
    public sealed class MapData
    {
        public const int SupportedSchemaVersion = 1;

        public string FilePath;
        public int SchemaVersion;
        public int Width, Height, BorderThickness;
        public Cell Spawn, Goal;
        public List<TileInfo> TileTable = new List<TileInfo>();
        /// <summary>tiles[y, x]; null quando o WFC falhou.</summary>
        public int[,] Tiles;
        public List<Cell> Path = new List<Cell>();
        public Dictionary<string, List<Cell>> ViolationCells = new Dictionary<string, List<Cell>>();

        // metadados
        public string Group = "", Config = "", Tileset = "", Commit = "";
        public long SeedBase, WfcSeed;
        public Dictionary<string, double> Metrics = new Dictionary<string, double>();
        public Dictionary<string, double> Violations = new Dictionary<string, double>();
        public bool GeneratorSuccess = true;

        public bool HasTiles => Tiles != null;
        public bool Feasible => Metrics.TryGetValue("feasible", out double f) && f > 0.5;
        public int InteriorSize => Width - 2 * BorderThickness;

        public TileInfo TileById(int id)
        {
            for (int i = 0; i < TileTable.Count; i++) if (TileTable[i].Id == id) return TileTable[i];
            return null;
        }

        public static MapData Load(string path)
        {
            var m = Parse(File.ReadAllText(path));
            m.FilePath = path;
            return m;
        }

        /// <summary>Lê e valida o JSON. Lança <see cref="InvalidDataException"/> com mensagem clara se o formato não servir.</summary>
        public static MapData Parse(string json)
        {
            if (!(MiniJson.Parse(json) is Dictionary<string, object> root))
                throw new InvalidDataException("O arquivo não é um objeto JSON de mapa.");

            var m = new MapData();
            m.SchemaVersion = Int(root, "schemaVersion");
            if (m.SchemaVersion != SupportedSchemaVersion)
                throw new InvalidDataException($"schemaVersion {m.SchemaVersion} não suportada: este viewer lê a versão {SupportedSchemaVersion} (docs/MAP_FORMAT.md).");
            m.Width = Int(root, "width");
            m.Height = Int(root, "height");
            m.BorderThickness = root.ContainsKey("borderThickness") ? Int(root, "borderThickness") : 0;
            m.Spawn = ReadCell(Req(root, "spawn"));
            m.Goal = ReadCell(Req(root, "goal"));

            foreach (var o in List(root, "tileTable"))
            {
                var t = (Dictionary<string, object>)o;
                m.TileTable.Add(new TileInfo
                {
                    Id = Int(t, "id"),
                    Name = Str(t, "name"),
                    Category = t.ContainsKey("category") ? Str(t, "category") : "",
                    BaseHeight = t.ContainsKey("baseHeight") ? (float)Num(t, "baseHeight") : 0f,
                    Navigable = t.ContainsKey("navigable") && t["navigable"] is bool b && b,
                });
            }

            object tilesObj = Req(root, "tiles");
            if (tilesObj != null)
            {
                var rows = (List<object>)tilesObj;
                if (rows.Count != m.Height) throw new InvalidDataException($"tiles tem {rows.Count} linhas, mas height = {m.Height}.");
                m.Tiles = new int[m.Height, m.Width];
                for (int y = 0; y < m.Height; y++)
                {
                    var row = (List<object>)rows[y];
                    if (row.Count != m.Width) throw new InvalidDataException($"A linha {y} de tiles tem {row.Count} colunas, mas width = {m.Width}.");
                    for (int x = 0; x < m.Width; x++)
                    {
                        int id = Convert.ToInt32(row[x], CultureInfo.InvariantCulture);
                        if (m.TileById(id) == null) throw new InvalidDataException($"Tile {id} em ({x}, {y}) não está na tileTable.");
                        m.Tiles[y, x] = id;
                    }
                }
            }

            if (root.TryGetValue("path", out object pathObj) && pathObj is List<object> pl)
                foreach (var c in pl) m.Path.Add(ReadCell(c));

            if (root.TryGetValue("violationCells", out object vcObj) && vcObj is Dictionary<string, object> vc)
                foreach (var kv in vc)
                {
                    var cells = new List<Cell>();
                    if (kv.Value is List<object> lst) foreach (var c in lst) cells.Add(ReadCell(c));
                    m.ViolationCells[kv.Key] = cells;
                }

            if (root.TryGetValue("metadata", out object metaObj) && metaObj is Dictionary<string, object> meta)
            {
                m.Group = meta.TryGetValue("group", out var g) ? g as string ?? "" : "";
                m.Config = meta.TryGetValue("config", out var cf) ? cf as string ?? "" : "";
                m.Tileset = meta.TryGetValue("tileset", out var ts) ? ts as string ?? "" : "";
                m.Commit = meta.TryGetValue("commit", out var cm) ? cm as string ?? "" : "";
                if (meta.TryGetValue("seedBase", out var sb) && sb is double sbd) m.SeedBase = (long)sbd;
                if (meta.TryGetValue("wfcSeed", out var ws) && ws is double wsd) m.WfcSeed = (long)wsd;
                if (meta.TryGetValue("generator", out var gen) && gen is Dictionary<string, object> gd && gd.TryGetValue("success", out var su) && su is bool sbo)
                    m.GeneratorSuccess = sbo;
                ReadNumbers(meta, "metrics", m.Metrics);
                ReadNumbers(meta, "violations", m.Violations);
            }
            return m;
        }

        // ------------------------------------------------------------------ auxiliares
        private static void ReadNumbers(Dictionary<string, object> meta, string key, Dictionary<string, double> into)
        {
            if (!meta.TryGetValue(key, out var o) || !(o is Dictionary<string, object> d)) return;
            foreach (var kv in d) if (kv.Value is double v) into[kv.Key] = v;
        }

        private static object Req(Dictionary<string, object> d, string key)
        {
            if (!d.TryGetValue(key, out var v)) throw new InvalidDataException($"Campo obrigatório ausente: '{key}'.");
            return v;
        }

        private static int Int(Dictionary<string, object> d, string key) => Convert.ToInt32(Num(d, key));

        private static double Num(Dictionary<string, object> d, string key)
        {
            if (Req(d, key) is double v) return v;
            throw new InvalidDataException($"O campo '{key}' deveria ser um número.");
        }

        private static string Str(Dictionary<string, object> d, string key) =>
            Req(d, key) as string ?? throw new InvalidDataException($"O campo '{key}' deveria ser texto.");

        private static List<object> List(Dictionary<string, object> d, string key) =>
            Req(d, key) as List<object> ?? throw new InvalidDataException($"O campo '{key}' deveria ser uma lista.");

        /// <summary>Célula como {"x":..,"y":..} ou [x, y].</summary>
        private static Cell ReadCell(object o)
        {
            if (o is Dictionary<string, object> d) return new Cell(Int(d, "x"), Int(d, "y"));
            if (o is List<object> l && l.Count == 2) return new Cell(Convert.ToInt32(l[0]), Convert.ToInt32(l[1]));
            throw new InvalidDataException("Célula em formato inesperado (esperado {x, y} ou [x, y]).");
        }
    }
}
