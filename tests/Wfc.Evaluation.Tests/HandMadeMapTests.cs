using System.Linq;
using Wfc.Core.Layout;
using Xunit;

namespace Wfc.Evaluation.Tests
{
    /// <summary>
    /// Mapas montados à mão com resposta conhecida para cada métrica e cada violação.
    /// O valor esperado de cada teste foi calculado a mão; o raciocínio está no comentário.
    /// </summary>
    public class HandMadeMapTests
    {
        [Fact]
        public void StraightCorridor_IsFeasibleWithKnownQuality()
        {
            var m = AsciiMap.Parse(
                "#######",
                "#S...G#",
                "#######");
            var e = m.Evaluate();

            Assert.True(e.Feasible);
            Assert.Equal(0, e.VConn);
            Assert.Equal(0, e.VRiver);
            Assert.Equal(0, e.VMountain);
            Assert.Equal(4, e.PathLength);         // 4 passos
            Assert.Equal(4, e.AnchorDistance);
            Assert.Equal(0.0, e.QSinuosity, 12);   // L/D − 1 = 0
            Assert.Equal(1.0, e.QReach, 12);       // 5 de 5 navegáveis
            Assert.Equal(0.2, e.QVariety, 12);     // só "plain" (border não conta)
            Assert.Equal(0.4, e.Quality, 12);      // (0 + 1 + 0,2) / 3
            Assert.Equal(0.0, e.ViolationSum, 12);
        }

        [Fact]
        public void MountainWall_ForcesDetour_SinuositySaturates()
        {
            var m = AsciiMap.Parse(
                "########",
                "#S.M.G.#",
                "#..M...#",
                "#..M...#",
                "#..M...#",
                "#......#",
                "########");
            var e = m.Evaluate();

            // Montanha de 4 células: não viola. Caminho: 4 para baixo, 4 para a direita, 4 para cima = 12.
            Assert.True(e.Feasible);
            Assert.Equal(12, e.PathLength);
            Assert.Equal(4, e.AnchorDistance);
            Assert.Equal(1.0, e.QSinuosity, 12);   // 12/4 − 1 = 2 → satura em 1
            Assert.Equal(1.0, e.QReach, 12);       // 26 navegáveis, todas alcançáveis
            Assert.Equal(26, e.TotalNavigable);
            Assert.Equal(0.4, e.QVariety, 12);     // plain + relief (montanha ao lado do caminho)
            Assert.Equal(0.8, e.Quality, 12);      // (1 + 1 + 0,4) / 3

            // Caminho válido: começa no spawn, termina no objetivo, passos de 1 célula, só navegáveis.
            Assert.Equal(m.Spawn, e.Path![0]);
            Assert.Equal(m.Goal, e.Path![e.Path.Count - 1]);
            for (int i = 1; i < e.Path.Count; i++) Assert.Equal(1, e.Path[i - 1].ManhattanTo(e.Path[i]));
        }

        [Fact]
        public void PartialSinuosity_IsProportional()
        {
            var m = AsciiMap.Parse(
                "########",
                "#S.M.G.#",
                "#..M...#",
                "#......#",
                "########");
            var e = m.Evaluate();
            // Mountain de 2 células viola V_mountain; a sinuosidade continua calculada (há caminho).
            // Caminho: 2 para baixo, 4 para a direita, 2 para cima = 8 → 8/4 − 1 = 1.
            Assert.Equal(8, e.PathLength);
            Assert.Equal(1.0, e.QSinuosity, 12);
            Assert.Equal(1, e.VMountain);
            Assert.False(e.Feasible);
            Assert.True(double.IsNaN(e.Quality)); // qualidade só vale para factíveis

            var m2 = AsciiMap.Parse(
                "#########",
                "#S..M..G#",
                "#...M...#",
                "#...M...#",
                "#...M...#",
                "#.......#",
                "#.......#",
                "#.......#",
                "#.......#",
                "#########");
            var e2 = m2.Evaluate();
            // D = 6. Desvio pela linha 5: 4 + 6 + 4 = 14 → 14/6 − 1 = 1,33 → 1. Teste de valor intermediário abaixo.
            Assert.Equal(14, e2.PathLength);

            var m3 = AsciiMap.Parse(
                "##########",
                "#S.......#",
                "#........#",
                "#MMMMMMM.#",
                "#G.......#",
                "##########");
            var e3 = m3.Evaluate();
            // D = 3 (spawn (1,1), objetivo (1,4)). Caminho: 7 à direita, 3 para baixo, 7 à esquerda = 17...
            // menor caminho: (1,1)→(8,1)→(8,4)→(1,4) = 7 + 3 + 7 = 17 → satura.
            Assert.Equal(17, e3.PathLength);

            var m4 = AsciiMap.Parse(
                "#########",
                "#S.....G#",
                "#.......#",
                "#########");
            var e4 = m4.Evaluate();
            Assert.Equal(0.0, e4.QSinuosity, 12);

            var m5 = AsciiMap.Parse(
                "##########",
                "#S.M....G#",
                "#..M.....#",
                "#..M.....#",
                "#..M.....#",
                "#........#",
                "##########");
            var e5 = m5.Evaluate();
            // D = 7. Desvio: 4 para baixo + 7 à direita + 4 para cima = 15 → 15/7 − 1 = 8/7 → satura em 1.
            Assert.Equal(15, e5.PathLength);

            var m6 = AsciiMap.Parse(
                "############",
                "#S.M......G#",
                "#..M.......#",
                "#..........#",
                "############");
            var e6 = m6.Evaluate();
            // D = 9. Desvio: 2 + 9 + 2 = 13 → 13/9 − 1 = 4/9 ≈ 0,444 (valor intermediário).
            Assert.Equal(13, e6.PathLength);
            Assert.Equal(4.0 / 9.0, e6.QSinuosity, 12);
        }

        [Fact]
        public void RiverWall_DisconnectsAnchors_VConnIsOne()
        {
            var m = AsciiMap.Parse(
                "#######",
                "#S.~.G#",
                "#..~..#",
                "#######");
            var e = m.Evaluate();
            // Rio de borda a borda (válido), mas separa as âncoras: atravessar 1 célula de rio.
            Assert.False(e.HasPath);
            Assert.Equal(1, e.VConn);
            Assert.Equal(0, e.VRiver);
            Assert.Single(e.ConnCells);
            Assert.Equal(3, e.ConnCells[0].X); // qualquer uma das duas células do rio
            Assert.Equal(4, e.ReachableNavigable);
            Assert.Equal(8, e.TotalNavigable);
            Assert.False(e.Feasible);
            Assert.True(double.IsNaN(e.QSinuosity));
        }

        [Fact]
        public void DoubleRiver_VConnTwo_AndOne2x2Block()
        {
            var m = AsciiMap.Parse(
                "########",
                "#S.~~.G#",
                "#..~~..#",
                "########");
            var e = m.Evaluate();
            Assert.Equal(2, e.VConn);           // duas colunas de rio
            Assert.Equal(1, e.RiverBlocks2x2);  // as 4 células formam um bloco 2×2
            Assert.Equal(0, e.RiverBadEndpoints); // cada célula tem 2 vizinhas rio: nenhuma extremidade
            Assert.Equal(0, e.RiverNotLine);      // tem bloco 2×2: já cobrado em (c), não conta de novo
            Assert.Equal(1, e.VRiver);
            Assert.Equal(4, e.RiverCells.Count);
        }

        [Fact]
        public void GoalBehindMountain_VConnCountsOneCrossing()
        {
            // Montanha cerca o objetivo junto à borda; a borda é intransponível (D-027). Menor travessia = 1 montanha.
            var m = AsciiMap.Parse(
                "#######",
                "#S..MG#",
                "#...MM#",
                "#.....#",
                "#######");
            var e = m.Evaluate();
            Assert.Equal(1, e.VConn);
            Assert.Equal(1, e.VMountain); // grupo (4,1),(4,2),(5,2) tem 3 células → viola
        }

        [Fact]
        public void DanglingRiver_TwoBadEndpoints()
        {
            var m = AsciiMap.Parse(
                "#######",
                "#S....#",
                "#.~~~.#",
                "#....G#",
                "#######");
            var e = m.Evaluate();
            Assert.Equal(2, e.RiverBadEndpoints); // (2,2) e (4,2) não encostam em lago nem borda
            Assert.Equal(2, e.VRiver);
            Assert.Equal(0, e.VConn);
            Assert.False(e.Feasible);
            Assert.Equal(2, e.RiverCells.Count);
        }

        [Fact]
        public void RiverFromBorderToLake_IsValid()
        {
            var m = AsciiMap.Parse(
                "#######",
                "#S.~..#",
                "#..~..#",
                "#..L..#",
                "#....G#",
                "#######");
            var e = m.Evaluate();
            Assert.Equal(0, e.VRiver);
            Assert.True(e.Feasible);
            // Todo caminho cruza x = 3 na linha 4, vizinha do lago: categorias plain + water = 2/5.
            Assert.Equal(0.4, e.QVariety, 12);
        }

        [Fact]
        public void FarLooseEnd_CostsCellsMissingToOutlet()
        {
            var m = AsciiMap.Parse(
                "###########",
                "#S........#",
                "#.........#",
                "#.........#",
                "#.........#",
                "#....~....#",
                "#....~....#",
                "#....~....#",
                "#....~....#",
                "#........G#",
                "###########");
            // Rio vertical de (5,5) a (5,8). Ponta de baixo (5,8): borda em (5,10), distância 2 → falta 1 célula.
            // Ponta de cima (5,5): borda mais próxima a 5 células ((0,5), (10,5) ou (5,0)) → faltam 4.
            var e = m.Evaluate();
            Assert.Equal(2, e.RiverBadEndpoints);
            Assert.Equal(5, e.RiverEndpointGap); // 1 + 4
            Assert.Equal(5, e.VRiver);
        }

        [Fact]
        public void LooseEndNearLake_UsesLakeDistance()
        {
            var m = AsciiMap.Parse(
                "#########",
                "#S......#",
                "#.......#",
                "#..~~...#",
                "#....L..#",
                "#......G#",
                "#########");
            // Ponta (4,3): lago em (5,4) a distância 2 → falta 1. Ponta (3,3): lago a 3, borda a 3 → faltam 2.
            var e = m.Evaluate();
            Assert.Equal(3, e.RiverEndpointGap);
        }

        [Fact]
        public void IsolatedRiverCell_CountsAsOneEndpoint()
        {
            var m = AsciiMap.Parse(
                "#######",
                "#S....#",
                "#..~..#",
                "#....G#",
                "#######");
            var e = m.Evaluate();
            Assert.Equal(1, e.RiverBadEndpoints);
            Assert.Equal(1, e.VRiver);
        }

        [Fact]
        public void RiverRing_IsClosedLoop_AndEnclosedCellIsUnreachable()
        {
            var m = AsciiMap.Parse(
                "#########",
                "#S......#",
                "#..~~~..#",
                "#..~.~..#",
                "#..~~~..#",
                "#......G#",
                "#########");
            var e = m.Evaluate();
            Assert.Equal(1, e.RiverNotLine);      // anel: não é linha
            Assert.Equal(0, e.RiverBadEndpoints);
            Assert.Equal(0, e.RiverBlocks2x2);
            Assert.Equal(1, e.VRiver);
            Assert.Equal(8, e.RiverCells.Count);
            Assert.Equal(27, e.TotalNavigable);       // 35 internas − 8 de rio
            Assert.Equal(26, e.ReachableNavigable);   // a grama no meio do anel fica isolada
            Assert.Equal(26.0 / 27.0, e.QReach, 12);
        }

        [Fact]
        public void SmallMountainGroups_AreCounted()
        {
            var m = AsciiMap.Parse(
                "##########",
                "#S.M.....#",
                "#.....MM.#",
                "#.....M..#",
                "#MMMM...G#",
                "##########");
            var e = m.Evaluate();
            // Grupos: 1 célula (viola), 3 células (viola), 4 células (não viola).
            Assert.Equal(2, e.VMountain);
            Assert.Equal(4, e.MountainCells.Count);
            Assert.Equal(0, e.VConn);
        }

        [Fact]
        public void WfcFailure_GivesWorstNormalizedViolations()
        {
            var ev = new MapEvaluator(AsciiMap.Roles, 5, 5);
            var e = ev.Evaluate(null, new GridPoint(1, 1), new GridPoint(3, 3));
            Assert.True(e.WfcFailed);
            Assert.Equal(1, e.VWfc);
            Assert.False(e.Feasible);
            Assert.True(double.IsPositiveInfinity(e.ViolationSum)); // fica atrás de qualquer mapa (D-036)
            Assert.True(double.IsNaN(e.Quality));
        }

        [Fact]
        public void Normalization_DividesWithoutCap()
        {
            var m = AsciiMap.Parse(
                "########",
                "#S.~~.G#",
                "#..~~..#",
                "########");
            // Brutas: V_conn = 2, V_river = 1, V_mountain = 0.
            var e = m.Evaluate(new ViolationNormalization { Conn = 4, River = 0.5, Mountain = 3 });
            Assert.Equal(0.5, e.NConn, 12);   // 2/4
            Assert.Equal(2.0, e.NRiver, 12);  // 1/0,5 = 2, sem teto (D-036)
            Assert.Equal(0.0, e.NMountain, 12);
            Assert.Equal(2.5, e.ViolationSum, 12);
            Assert.False(e.Feasible); // normalização não muda a factibilidade

            // Com o teto antigo (D-012 original), a mesma violação ficaria em 1.
            var capped = m.Evaluate(new ViolationNormalization { Conn = 4, River = 0.5, Mountain = 3, Cap = true });
            Assert.Equal(1.0, capped.NRiver, 12);
        }
    }
}
