using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Wfc.Core.Tiles;

namespace Wfc.IO
{
    /// <summary>Carrega um tileset no formato de configs/tileset.json.</summary>
    public static class TilesetLoader
    {
        public const int SupportedSchemaVersion = 1;

        public static Tileset LoadFile(string path) => Parse(File.ReadAllText(path), out _);

        public static Tileset LoadFile(string path, out string name) => Parse(File.ReadAllText(path), out name);

        public static Tileset Parse(string json, out string name)
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
            var root = doc.RootElement;

            int version = root.GetProperty("schemaVersion").GetInt32();
            if (version != SupportedSchemaVersion)
                throw new InvalidDataException($"schemaVersion {version} não suportada (esperado {SupportedSchemaVersion}).");
            name = root.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";

            var builder = new TilesetBuilder();
            int expectedId = 0;
            foreach (var t in root.GetProperty("tiles").EnumerateArray())
            {
                int id = t.GetProperty("id").GetInt32();
                if (id != expectedId) throw new InvalidDataException($"Ids dos módulos devem ser 0..n−1 em ordem (achei {id}).");
                builder.AddTile(new TileInfo(
                    t.GetProperty("name").GetString()!,
                    t.TryGetProperty("category", out var c) ? c.GetString() ?? "" : "",
                    t.GetProperty("navigable").GetBoolean(),
                    t.TryGetProperty("baseHeight", out var h) ? h.GetDouble() : 0.0,
                    t.GetProperty("weight").GetDouble(),
                    t.TryGetProperty("moveCost", out var mc) ? mc.GetInt32() : 1));
                expectedId++;
            }

            // Índice por nome para ler as regras.
            var tmpNames = new Dictionary<string, int>(StringComparer.Ordinal);
            int i = 0;
            foreach (var t in root.GetProperty("tiles").EnumerateArray()) tmpNames[t.GetProperty("name").GetString()!] = i++;

            var adjacency = root.GetProperty("adjacency");
            string mode = adjacency.GetProperty("mode").GetString() ?? "";
            if (mode != "symmetric-all-directions")
                throw new InvalidDataException($"Modo de adjacência não suportado: {mode}");

            foreach (var pair in adjacency.GetProperty("pairs").EnumerateArray())
            {
                if (pair.GetArrayLength() != 2) throw new InvalidDataException("Cada par de adjacência tem 2 nomes.");
                string a = pair[0].GetString()!, b = pair[1].GetString()!;
                if (!tmpNames.TryGetValue(a, out int ia)) throw new InvalidDataException($"Módulo desconhecido: {a}");
                if (!tmpNames.TryGetValue(b, out int ib)) throw new InvalidDataException($"Módulo desconhecido: {b}");
                builder.AllowAllDirections(ia, ib);
            }

            return builder.Build();
        }
    }
}
