using System;
using System.IO;
using Wfc.Evaluation;
using Wfc.IO;
using Xunit;

namespace Wfc.Evaluation.Tests
{
    /// <summary>Custo de terreno no A* (D-043): o caminho desvia de floresta e colina quando compensa.</summary>
    public class TerrainCostTests
    {
        private static TileRoles RolesV2 => new TileRoles(TilesetLoader.LoadFile(
            Path.Combine(AppContext.BaseDirectory, "TestData", "tileset-v2.json")));

        // Linha reta S→G atravessa 3 colinas (custo 3 cada); o desvio por grama custa menos.
        private static AsciiMap HillWall() => AsciiMap.Parse(
            "#########",
            "#.......#",
            "#S.hhh.G#",
            "#.......#",
            "#########");

        [Fact]
        public void UniformCost_GoesStraight()
        {
            var e = HillWall().Evaluate();
            Assert.Equal(6, e.PathLength);
            Assert.Equal(0.0, e.QSinuosity, 9);
        }

        [Fact]
        public void TerrainCost_DetoursAroundHills()
        {
            var e = HillWall().Evaluate(roles: RolesV2);
            Assert.Equal(8, e.PathLength);                 // sobe uma linha, atravessa, desce
            Assert.True(e.QSinuosity > 0);
            foreach (var p in e.Path!) Assert.False(p.Y == 2 && p.X >= 3 && p.X <= 5, $"o caminho passou pela colina em {p.X},{p.Y}");
        }

        [Fact]
        public void TerrainCost_DoesNotChangeConnectivityViolation()
        {
            var a = HillWall().Evaluate();
            var b = HillWall().Evaluate(roles: RolesV2);
            Assert.Equal(a.VConn, b.VConn);
            Assert.Equal(a.HasPath, b.HasPath);
        }
    }
}
