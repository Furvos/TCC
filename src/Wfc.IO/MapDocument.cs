using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Wfc.Core.Layout;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;

namespace Wfc.IO
{
    /// <summary>
    /// Contrato com o visualizador (docs/MAP_FORMAT.md, samples/map.schema.v1.json).
    /// Toda coordenada é da grade completa (com o anel de borda); tiles[y][x].
    /// </summary>
    public sealed class MapDocument
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public int Width { get; set; }
        public int Height { get; set; }
        public int BorderThickness { get; set; }
        /// <summary>tiles[y][x]; null quando o WFC falhou.</summary>
        public int[][]? Tiles { get; set; }
        public List<TileTableEntry> TileTable { get; set; } = new List<TileTableEntry>();
        public GridPoint Spawn { get; set; }
        public GridPoint Goal { get; set; }
        /// <summary>Caminho spawn→objetivo como lista de células, ou null se não há caminho / não calculado.</summary>
        public List<GridPoint>? Path { get; set; }
        /// <summary>Células em violação, por tipo (ex.: "river", "mountain", "conn").</summary>
        public SortedDictionary<string, List<GridPoint>> ViolationCells { get; set; } =
            new SortedDictionary<string, List<GridPoint>>(StringComparer.Ordinal);
        public MapMetadata Metadata { get; set; } = new MapMetadata();
    }

    public sealed class TileTableEntry
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public double BaseHeight { get; set; }
        public bool Navigable { get; set; }
    }

    public sealed class MapMetadata
    {
        public string Group { get; set; } = "";
        public ulong SeedBase { get; set; }
        public ulong WfcSeed { get; set; }
        public string Config { get; set; } = "";
        public string Tileset { get; set; } = "";
        public string Commit { get; set; } = "";
        public GeneratorInfo Generator { get; set; } = new GeneratorInfo();
        public SortedDictionary<string, double> Metrics { get; set; } = new SortedDictionary<string, double>(StringComparer.Ordinal);
        public SortedDictionary<string, double> Violations { get; set; } = new SortedDictionary<string, double>(StringComparer.Ordinal);
    }

    public sealed class GeneratorInfo
    {
        public bool Success { get; set; }
        public string FailureReason { get; set; } = "None";
        public int Contradictions { get; set; }
        public int Backtracks { get; set; }
        public int Restarts { get; set; }
        public int Observations { get; set; }
        public double ElapsedMs { get; set; }
    }

    public static class MapDocumentFactory
    {
        /// <summary>Documento a partir de uma grade já pronta (ex.: o mapa de um indivíduo do GA).</summary>
        public static MapDocument FromTiles(Tileset tileset, MapLayout layout, int[]? tiles, MapMetadata metadata, GeneratorInfo generator)
        {
            var doc = new MapDocument
            {
                Width = layout.Width, Height = layout.Height, BorderThickness = MapLayout.BorderThickness,
                Spawn = layout.Spawn, Goal = layout.Goal, Metadata = metadata,
            };
            for (int t = 0; t < tileset.Count; t++)
            {
                var info = tileset[t];
                doc.TileTable.Add(new TileTableEntry { Id = t, Name = info.Name, Category = info.Category, BaseHeight = info.BaseHeight, Navigable = info.Navigable });
            }
            if (tiles != null)
            {
                doc.Tiles = new int[layout.Height][];
                for (int y = 0; y < layout.Height; y++)
                {
                    doc.Tiles[y] = new int[layout.Width];
                    Array.Copy(tiles, y * layout.Width, doc.Tiles[y], 0, layout.Width);
                }
            }
            metadata.Generator = generator;
            return doc;
        }

        public static MapDocument FromResult(Tileset tileset, MapLayout layout, WfcResult result, MapMetadata metadata)
        {
            if (result.Width != layout.Width || result.Height != layout.Height)
                throw new ArgumentException("Resultado e layout com tamanhos diferentes.");

            var doc = new MapDocument
            {
                Width = layout.Width,
                Height = layout.Height,
                BorderThickness = MapLayout.BorderThickness,
                Spawn = layout.Spawn,
                Goal = layout.Goal,
                Metadata = metadata,
            };
            for (int t = 0; t < tileset.Count; t++)
            {
                var info = tileset[t];
                doc.TileTable.Add(new TileTableEntry
                {
                    Id = t, Name = info.Name, Category = info.Category, BaseHeight = info.BaseHeight, Navigable = info.Navigable,
                });
            }
            if (result.Tiles != null)
            {
                doc.Tiles = new int[layout.Height][];
                for (int y = 0; y < layout.Height; y++)
                {
                    doc.Tiles[y] = new int[layout.Width];
                    Array.Copy(result.Tiles, y * layout.Width, doc.Tiles[y], 0, layout.Width);
                }
            }
            metadata.WfcSeed = result.Seed;
            metadata.Generator = new GeneratorInfo
            {
                Success = result.Success,
                FailureReason = result.FailureReason.ToString(),
                Contradictions = result.Contradictions,
                Backtracks = result.Backtracks,
                Restarts = result.Restarts,
                Observations = result.Observations,
                ElapsedMs = result.ElapsedMs,
            };
            return doc;
        }
    }

    /// <summary>
    /// Escreve e lê o formato de mapa. A escrita é feita à mão para manter cada linha da grade numa
    /// linha do arquivo (legível e com diff útil no git).
    /// </summary>
    public static class MapDocumentJson
    {
        private static readonly JsonSerializerOptions StringOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        public static string Write(MapDocument doc)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            Prop(sb, 1, "schemaVersion", Num(doc.SchemaVersion), true);
            Prop(sb, 1, "width", Num(doc.Width), true);
            Prop(sb, 1, "height", Num(doc.Height), true);
            Prop(sb, 1, "borderThickness", Num(doc.BorderThickness), true);
            Prop(sb, 1, "spawn", Point(doc.Spawn), true);
            Prop(sb, 1, "goal", Point(doc.Goal), true);

            sb.Append("  \"tileTable\": [\n");
            for (int i = 0; i < doc.TileTable.Count; i++)
            {
                var t = doc.TileTable[i];
                sb.Append("    {\"id\": ").Append(Num(t.Id))
                  .Append(", \"name\": ").Append(Str(t.Name))
                  .Append(", \"category\": ").Append(Str(t.Category))
                  .Append(", \"baseHeight\": ").Append(Num(t.BaseHeight))
                  .Append(", \"navigable\": ").Append(t.Navigable ? "true" : "false")
                  .Append('}').Append(i + 1 < doc.TileTable.Count ? ",\n" : "\n");
            }
            sb.Append("  ],\n");

            if (doc.Tiles == null)
            {
                sb.Append("  \"tiles\": null,\n");
            }
            else
            {
                sb.Append("  \"tiles\": [\n");
                for (int y = 0; y < doc.Tiles.Length; y++)
                {
                    sb.Append("    [");
                    for (int x = 0; x < doc.Tiles[y].Length; x++)
                    {
                        if (x > 0) sb.Append(',');
                        sb.Append(Num(doc.Tiles[y][x]));
                    }
                    sb.Append(']').Append(y + 1 < doc.Tiles.Length ? ",\n" : "\n");
                }
                sb.Append("  ],\n");
            }

            Prop(sb, 1, "path", doc.Path == null ? "null" : Points(doc.Path), true);

            sb.Append("  \"violationCells\": {");
            int k = 0;
            foreach (var kv in doc.ViolationCells)
            {
                sb.Append(k++ == 0 ? "\n" : ",\n").Append("    ").Append(Str(kv.Key)).Append(": ").Append(Points(kv.Value));
            }
            sb.Append(k > 0 ? "\n  },\n" : "},\n");

            var m = doc.Metadata;
            sb.Append("  \"metadata\": {\n");
            Prop(sb, 2, "group", Str(m.Group), true);
            Prop(sb, 2, "seedBase", Num(m.SeedBase), true);
            Prop(sb, 2, "wfcSeed", Num(m.WfcSeed), true);
            Prop(sb, 2, "config", Str(m.Config), true);
            Prop(sb, 2, "tileset", Str(m.Tileset), true);
            Prop(sb, 2, "commit", Str(m.Commit), true);
            var g = m.Generator;
            Prop(sb, 2, "generator",
                "{\"success\": " + (g.Success ? "true" : "false") +
                ", \"failureReason\": " + Str(g.FailureReason) +
                ", \"contradictions\": " + Num(g.Contradictions) +
                ", \"backtracks\": " + Num(g.Backtracks) +
                ", \"restarts\": " + Num(g.Restarts) +
                ", \"observations\": " + Num(g.Observations) +
                ", \"elapsedMs\": " + Num(System.Math.Round(g.ElapsedMs, 3)) + "}", true);
            Prop(sb, 2, "metrics", Dict(m.Metrics), true);
            Prop(sb, 2, "violations", Dict(m.Violations), false);
            sb.Append("  }\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        public static void WriteFile(string path, MapDocument doc)
        {
            var dir = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, Write(doc), new UTF8Encoding(false));
        }

        public static MapDocument Read(string json)
        {
            using var jd = JsonDocument.Parse(json);
            var r = jd.RootElement;
            int version = r.GetProperty("schemaVersion").GetInt32();
            if (version != MapDocument.CurrentSchemaVersion)
                throw new InvalidDataException($"schemaVersion {version} incompatível (esperado {MapDocument.CurrentSchemaVersion}).");

            var doc = new MapDocument
            {
                SchemaVersion = version,
                Width = r.GetProperty("width").GetInt32(),
                Height = r.GetProperty("height").GetInt32(),
                BorderThickness = r.GetProperty("borderThickness").GetInt32(),
                Spawn = ReadPoint(r.GetProperty("spawn")),
                Goal = ReadPoint(r.GetProperty("goal")),
            };
            foreach (var t in r.GetProperty("tileTable").EnumerateArray())
            {
                doc.TileTable.Add(new TileTableEntry
                {
                    Id = t.GetProperty("id").GetInt32(),
                    Name = t.GetProperty("name").GetString() ?? "",
                    Category = t.GetProperty("category").GetString() ?? "",
                    BaseHeight = t.GetProperty("baseHeight").GetDouble(),
                    Navigable = t.GetProperty("navigable").GetBoolean(),
                });
            }
            var tiles = r.GetProperty("tiles");
            if (tiles.ValueKind != JsonValueKind.Null)
            {
                doc.Tiles = new int[tiles.GetArrayLength()][];
                int y = 0;
                foreach (var row in tiles.EnumerateArray())
                {
                    doc.Tiles[y] = new int[row.GetArrayLength()];
                    int x = 0;
                    foreach (var v in row.EnumerateArray()) doc.Tiles[y][x++] = v.GetInt32();
                    y++;
                }
            }
            var path = r.GetProperty("path");
            if (path.ValueKind != JsonValueKind.Null) doc.Path = ReadPoints(path);
            foreach (var kv in r.GetProperty("violationCells").EnumerateObject()) doc.ViolationCells[kv.Name] = ReadPoints(kv.Value);

            var m = r.GetProperty("metadata");
            doc.Metadata.Group = m.GetProperty("group").GetString() ?? "";
            doc.Metadata.SeedBase = m.GetProperty("seedBase").GetUInt64();
            doc.Metadata.WfcSeed = m.GetProperty("wfcSeed").GetUInt64();
            doc.Metadata.Config = m.GetProperty("config").GetString() ?? "";
            doc.Metadata.Tileset = m.GetProperty("tileset").GetString() ?? "";
            doc.Metadata.Commit = m.GetProperty("commit").GetString() ?? "";
            var g = m.GetProperty("generator");
            doc.Metadata.Generator = new GeneratorInfo
            {
                Success = g.GetProperty("success").GetBoolean(),
                FailureReason = g.GetProperty("failureReason").GetString() ?? "",
                Contradictions = g.GetProperty("contradictions").GetInt32(),
                Backtracks = g.GetProperty("backtracks").GetInt32(),
                Restarts = g.GetProperty("restarts").GetInt32(),
                Observations = g.GetProperty("observations").GetInt32(),
                ElapsedMs = g.GetProperty("elapsedMs").GetDouble(),
            };
            foreach (var kv in m.GetProperty("metrics").EnumerateObject()) doc.Metadata.Metrics[kv.Name] = kv.Value.GetDouble();
            foreach (var kv in m.GetProperty("violations").EnumerateObject()) doc.Metadata.Violations[kv.Name] = kv.Value.GetDouble();
            return doc;
        }

        private static void Prop(StringBuilder sb, int indent, string name, string value, bool comma)
        {
            sb.Append(' ', indent * 2).Append(Str(name)).Append(": ").Append(value).Append(comma ? ",\n" : "\n");
        }

        private static string Num(long v) => v.ToString(CultureInfo.InvariantCulture);
        private static string Num(ulong v) => v.ToString(CultureInfo.InvariantCulture);
        private static string Num(double v) => v.ToString("R", CultureInfo.InvariantCulture);
        private static string Str(string s) => JsonSerializer.Serialize(s, StringOptions);
        private static string Point(GridPoint p) => "{\"x\": " + Num(p.X) + ", \"y\": " + Num(p.Y) + "}";

        private static string Points(List<GridPoint> pts)
        {
            var sb = new StringBuilder("[");
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('[').Append(Num(pts[i].X)).Append(", ").Append(Num(pts[i].Y)).Append(']');
            }
            return sb.Append(']').ToString();
        }

        private static string Dict(SortedDictionary<string, double> d)
        {
            if (d.Count == 0) return "{}";
            var sb = new StringBuilder("{");
            int i = 0;
            foreach (var kv in d)
            {
                if (i++ > 0) sb.Append(", ");
                sb.Append(Str(kv.Key)).Append(": ").Append(Num(kv.Value));
            }
            return sb.Append('}').ToString();
        }

        private static GridPoint ReadPoint(JsonElement e) => new GridPoint(e.GetProperty("x").GetInt32(), e.GetProperty("y").GetInt32());

        private static List<GridPoint> ReadPoints(JsonElement arr)
        {
            var list = new List<GridPoint>();
            foreach (var p in arr.EnumerateArray()) list.Add(new GridPoint(p[0].GetInt32(), p[1].GetInt32()));
            return list;
        }
    }
}
