using System;
using System.IO;
using Wfc.Core.Layout;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;
using Wfc.IO;

namespace Wfc.Core.Tests
{
    internal static class TestData
    {
        private static Tileset? _tileset;

        /// <summary>O tileset aprovado (configs/tileset.json, copiado para a saída do build).</summary>
        public static Tileset Tileset => _tileset ??= TilesetLoader.LoadFile(
            Path.Combine(AppContext.BaseDirectory, "TestData", "tileset.json"));

        private static Tileset? _tilesetV2;

        /// <summary>Tileset da rodada de coerência (configs/tileset-v2.json, D-043).</summary>
        public static Tileset TilesetV2 => _tilesetV2 ??= TilesetLoader.LoadFile(
            Path.Combine(AppContext.BaseDirectory, "TestData", "tileset-v2.json"));

        /// <summary>Layout G1 (borda + âncoras da seed-base).</summary>
        public static MapLayout Layout(int size, ulong seedBase)
        {
            var anchors = AnchorSampler.Sample(seedBase, size, size);
            return MapLayout.Create(size, size, anchors, Tileset.IndexOf("border"), Tileset.IndexOf("grass"));
        }

        public static WfcResult RunG1(int size, ulong seedBase, WfcSolver? solver = null)
        {
            var layout = Layout(size, seedBase);
            solver ??= new WfcSolver(Tileset, layout.Width, layout.Height);
            return solver.Run(seedBase, layout.FixedTiles);
        }

        /// <summary>
        /// Tileset propositalmente restritivo: coloração de grafo com 3 cores (vizinhos sempre diferentes).
        /// A propagação de arco não basta para resolver a grade, então o WFC entra em contradição e precisa de
        /// backtracking. (Um ciclo de 5 módulos e a coloração com 4 cores não geraram contradição nenhuma em
        /// 50 seeds 20×20, por isso não servem para validar o contador.)
        /// </summary>
        public static Tileset ThreeColoringTileset()
        {
            var b = new TilesetBuilder();
            for (int i = 0; i < 3; i++) b.AddTile($"color{i}", 1.0);
            for (int i = 0; i < 3; i++)
            for (int j = i + 1; j < 3; j++)
                b.AllowAllDirections(i, j);
            return b.Build();
        }

        /// <summary>FNV-1a de 64 bits sobre a grade (para testes de regressão de determinismo).</summary>
        public static ulong Hash(int[] tiles)
        {
            ulong h = 14695981039346656037UL;
            foreach (int t in tiles)
            {
                h ^= (uint)t;
                h *= 1099511628211UL;
            }
            return h;
        }
    }
}
