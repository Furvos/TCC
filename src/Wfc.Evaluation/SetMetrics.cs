using System;
using System.Collections.Generic;

namespace Wfc.Evaluation
{
    /// <summary>
    /// Métricas de conjunto de mapas (variância estrutural e entropia). Todas usam só a área interna
    /// (sem o anel de borda, que é igual em todos os mapas e inflaria a semelhança).
    /// </summary>
    public static class SetMetrics
    {
        /// <summary>
        /// Distância de Hamming média normalizada entre todos os pares: fração de células internas diferentes,
        /// média sobre os n(n−1)/2 pares. 0 = mapas idênticos; 1 = nenhuma célula em comum.
        /// </summary>
        public static double MeanPairwiseHamming(IReadOnlyList<int[]> maps, int width, int height, int border = 1)
        {
            if (maps.Count < 2) return double.NaN;
            int cells = (width - 2 * border) * (height - 2 * border);
            double sum = 0;
            long pairs = 0;
            for (int i = 0; i < maps.Count; i++)
            for (int j = i + 1; j < maps.Count; j++)
            {
                int diff = 0;
                for (int y = border; y < height - border; y++)
                for (int x = border; x < width - border; x++)
                {
                    int c = y * width + x;
                    if (maps[i][c] != maps[j][c]) diff++;
                }
                sum += (double)diff / cells;
                pairs++;
            }
            return sum / pairs;
        }

        /// <summary>
        /// Distribuição dos padrões 2×2 (janelas inteiramente na área interna). Chave = 4 módulos em 6 bits cada,
        /// na ordem (x,y), (x+1,y), (x,y+1), (x+1,y+1). Valores = frequências relativas (somam 1).
        /// </summary>
        public static Dictionary<int, double> PatternDistribution2x2(int[] map, int width, int height, int border = 1)
        {
            var counts = new Dictionary<int, int>();
            int total = 0;
            for (int y = border; y + 1 < height - border; y++)
            for (int x = border; x + 1 < width - border; x++)
            {
                int c = y * width + x;
                int key = map[c] | (map[c + 1] << 6) | (map[c + width] << 12) | (map[c + width + 1] << 18);
                counts.TryGetValue(key, out int k);
                counts[key] = k + 1;
                total++;
            }
            var dist = new Dictionary<int, double>(counts.Count);
            foreach (var kv in counts) dist[kv.Key] = (double)kv.Value / total;
            return dist;
        }

        /// <summary>Divergência de Jensen–Shannon em base 2, entre 0 (iguais) e 1 (sem padrão em comum).</summary>
        public static double JensenShannon(Dictionary<int, double> p, Dictionary<int, double> q)
        {
            double js = 0;
            foreach (var kv in p)
            {
                q.TryGetValue(kv.Key, out double qv);
                double m = 0.5 * (kv.Value + qv);
                js += 0.5 * kv.Value * Math.Log(kv.Value / m, 2);
            }
            foreach (var kv in q)
            {
                p.TryGetValue(kv.Key, out double pv);
                double m = 0.5 * (kv.Value + pv);
                js += 0.5 * kv.Value * Math.Log(kv.Value / m, 2);
            }
            return Math.Max(0, Math.Min(1, js));
        }

        /// <summary>Média da divergência de Jensen–Shannon entre as distribuições de padrões 2×2 de todos os pares.</summary>
        public static double MeanPairwisePatternDivergence(IReadOnlyList<int[]> maps, int width, int height, int border = 1)
        {
            if (maps.Count < 2) return double.NaN;
            var dists = new List<Dictionary<int, double>>(maps.Count);
            foreach (var m in maps) dists.Add(PatternDistribution2x2(m, width, height, border));
            double sum = 0;
            long pairs = 0;
            for (int i = 0; i < dists.Count; i++)
            for (int j = i + 1; j < dists.Count; j++)
            {
                sum += JensenShannon(dists[i], dists[j]);
                pairs++;
            }
            return sum / pairs;
        }

        /// <summary>Entropia de Shannon (bits) da distribuição de módulos na área interna de um mapa.</summary>
        public static double TileEntropy(int[] map, int width, int height, int tileCount, int border = 1)
        {
            var counts = new int[tileCount];
            int total = 0;
            for (int y = border; y < height - border; y++)
            for (int x = border; x < width - border; x++)
            {
                counts[map[y * width + x]]++;
                total++;
            }
            double h = 0;
            foreach (int k in counts)
            {
                if (k == 0) continue;
                double p = (double)k / total;
                h -= p * Math.Log(p, 2);
            }
            return h;
        }
    }
}
