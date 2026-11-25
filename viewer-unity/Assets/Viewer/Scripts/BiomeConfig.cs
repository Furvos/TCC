using System;
using System.Collections.Generic;
using UnityEngine;

namespace TccViewer
{
    /// <summary>Aparência de um módulo (tile) no terreno 3D.</summary>
    [Serializable]
    public sealed class BiomeEntry
    {
        [Tooltip("Nome do módulo, como na tileTable do arquivo de mapa (ex.: grass, river).")]
        public string tileName = "grass";
        [Tooltip("Altura em unidades de célula, antes de multiplicar por Height Scale. Água fica abaixo de 0.")]
        public float height;
        public Color color = Color.green;
        [Tooltip("Se o jogador pode andar sobre o módulo no modo a pé.")]
        public bool walkable = true;
    }

    /// <summary>
    /// Mapeamento módulo → altura, cor e navegabilidade (requisito 2 do viewer). Nenhum valor fica fixo no código:
    /// crie o asset em TCC ▸ Criar BiomeConfig editável e ajuste no Inspector. Sem o asset, valem os padrões de CreateDefault.
    /// </summary>
    [CreateAssetMenu(menuName = "TCC/Biome Config", fileName = "BiomeConfig")]
    public sealed class BiomeConfig : ScriptableObject
    {
        public List<BiomeEntry> entries = new List<BiomeEntry>();

        [Header("Escala")]
        [Tooltip("Tamanho de uma célula em unidades do mundo.")]
        public float cellSize = 1f;
        [Tooltip("Multiplica as alturas de todos os módulos.")]
        public float heightScale = 1.5f;

        [Header("Suavização (modo contínuo)")]
        [Range(0, 12)] public int smoothingPasses = 2;
        [Range(0f, 1f)] public float smoothingStrength = 0.5f;

        [Header("Modo em blocos")]
        [Tooltip("Base dos blocos, abaixo da célula mais baixa.")]
        public float blockBaseDepth = 0.5f;

        public BiomeEntry Find(string tileName)
        {
            for (int i = 0; i < entries.Count; i++)
                if (string.Equals(entries[i].tileName, tileName, StringComparison.OrdinalIgnoreCase)) return entries[i];
            return null;
        }

        public static BiomeConfig CreateDefault()
        {
            var c = CreateInstance<BiomeConfig>();
            c.name = "BiomeConfig (padrão)";
            c.entries = DefaultEntries();
            return c;
        }

        /// <summary>Padrões do tileset hybrid-10 / hybrid-10-v2, com as mesmas cores das figuras do TCC.</summary>
        public static List<BiomeEntry> DefaultEntries() => new List<BiomeEntry>
        {
            E("grass",    0.00f, "#8CC56A", true),
            E("forest",   0.15f, "#2F6B45", true),
            E("hill",     0.70f, "#A99A5B", true),
            E("mountain", 2.50f, "#75675C", false),
            E("river",   -0.40f, "#3D86C9", false),
            E("lake",    -0.60f, "#24518C", false),
            E("sand",    -0.08f, "#EEDFA8", true),
            E("path",     0.02f, "#D9822B", true),
            E("bridge",   0.05f, "#5B3A1E", true),
            E("border",   1.20f, "#222222", false),
        };

        private static BiomeEntry E(string n, float h, string hex, bool walk)
        {
            ColorUtility.TryParseHtmlString(hex, out Color col);
            return new BiomeEntry { tileName = n, height = h, color = col, walkable = walk };
        }
    }
}
