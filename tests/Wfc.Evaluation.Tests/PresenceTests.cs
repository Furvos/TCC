using Xunit;

namespace Wfc.Evaluation.Tests
{
    /// <summary>Exigência de presença de rios e montanhas (Factível por ausência, D-031).</summary>
    public class PresenceTests
    {
        private static readonly string[] RiverAndChain =
        {
            "##########",
            "#S..~....#",
            "#...~.MM.#",
            "#...~.MM.#",
            "#...L....#",
            "#.......G#",
            "##########",
        };

        [Fact]
        public void ValidRiverAndChain_MeetRequirement()
        {
            var m = AsciiMap.Parse(RiverAndChain);
            // Rio de 3 células da borda ao lago (válido). Só conta o corpo: a célula junto à borda (D-032) e a
            // célula junto ao lago (D-033) ficam de fora → 1. Cadeia de 4 montanhas.
            var e = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 1, MountainMinSize = 4 });
            Assert.Equal(1, e.LongestValidRiver);
            Assert.Equal(1, e.LongestRiverLine);
            Assert.Equal(4, e.LargestMountain);
            Assert.Equal(0, e.VPresence);
            Assert.True(e.Feasible);
        }

        [Fact]
        public void MissingCells_AreCounted()
        {
            var m = AsciiMap.Parse(RiverAndChain);
            // Faltam 5 − 1 = 4 células de rio e 8 − 4 = 4 de montanha.
            var e = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 5, MountainMinSize = 8 });
            Assert.Equal(8, e.VPresence);
            Assert.False(e.Feasible);
            Assert.Equal(0, e.VRiver);   // o rio continua bem formado
            Assert.Equal(0, e.VMountain);
        }

        [Fact]
        public void EmptyMap_IsInfeasible_WhenPresenceRequired()
        {
            var m = AsciiMap.Parse(
                "########",
                "#S.....#",
                "#......#",
                "#.....G#",
                "########");
            var off = m.Evaluate();
            Assert.True(off.Feasible); // sem exigência: factível por ausência
            var on = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 3, MountainMinSize = 8 });
            Assert.Equal(0, on.LongestValidRiver);
            Assert.Equal(0, on.LargestMountain);
            Assert.Equal(11, on.VPresence); // 3 + 8
            Assert.False(on.Feasible);
        }

        [Fact]
        public void UnfinishedRiver_CountsForPresence_ButIsNotValid()
        {
            var m = AsciiMap.Parse(
                "##########",
                "#S.......#",
                "#.~~~~~..#",
                "#.......G#",
                "##########");
            // Rio em linha de 5 células com as duas pontas soltas: conta para a presença (o GA pode crescê-lo
            // aos poucos, D-033), mas não é rio válido e V_river cobra as 2 pontas. O mapa segue infactível.
            var e = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 3, MountainMinSize = 0 });
            Assert.Equal(2, e.VRiver);
            Assert.Equal(0, e.LongestValidRiver);
            Assert.Equal(5, e.LongestRiverLine);
            Assert.Equal(0, e.VPresence);
            Assert.False(e.Feasible);
        }

        [Fact]
        public void RiverWith2x2Block_DoesNotCountAsPresent()
        {
            var m = AsciiMap.Parse(
                "#######",
                "#S~~..#",
                "#.~~..#",
                "#....G#",
                "#######");
            // 4 células de rio encostadas na borda (sem pontas soltas), mas formam um bloco 2×2.
            var e = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 2, MountainMinSize = 0 });
            Assert.Equal(1, e.RiverBlocks2x2);
            Assert.Equal(0, e.LongestValidRiver);
            Assert.Equal(0, e.LongestRiverLine); // bloco não é linha
            Assert.Equal(2, e.VPresence);
        }

        [Fact]
        public void RiverAlongBorder_DoesNotCount()
        {
            var m = AsciiMap.Parse(
                "##########",
                "#~~~~~~~~#",
                "#S.......#",
                "#.......G#",
                "##########");
            // 8 células de rio, todas encostadas na borda de cima: rio válido (sem pontas soltas), mas
            // comprimento contado = 0.
            var e = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 4, MountainMinSize = 0 });
            Assert.Equal(0, e.VRiver);
            Assert.Equal(0, e.LongestValidRiver);
            Assert.Equal(4, e.VPresence);

            var inland = AsciiMap.Parse(
                "##########",
                "#S..~....#",
                "#...~....#",
                "#...~....#",
                "#...~....#",
                "#...~...G#",
                "##########");
            // Rio de borda a borda pelo interior: 5 células, 2 encostam na borda → conta 3.
            var e2 = inland.Evaluate(presence: new PresenceRequirement { RiverMinLength = 3, MountainMinSize = 0 });
            Assert.Equal(0, e2.VRiver);
            Assert.Equal(3, e2.LongestValidRiver);
            Assert.Equal(0, e2.VPresence);
        }

        [Fact]
        public void RingTouchingBorder_IsNotALine()
        {
            var m = AsciiMap.Parse(
                "#########",
                "#.~~~...#",
                "#.~F~..S#",
                "#.~~~...#",
                "#......G#",
                "#########");
            // Anel de 8 células (sem pontas) em volta de uma floresta. Não encosta na borda nem em lago, mas
            // mesmo que encostasse seria anel: V_river cobra 1 componente sem forma de linha.
            var e = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 3, MountainMinSize = 0 });
            Assert.Equal(1, e.RiverNotLine);
            Assert.Equal(0, e.RiverBadEndpoints);
            Assert.Equal(0, e.LongestRiverLine);
            Assert.Equal(3, e.VPresence);

            var touching = AsciiMap.Parse(
                "#########",
                "#~~~....#",
                "#~F~...S#",
                "#~~~....#",
                "#......G#",
                "#########");
            // Mesmo anel encostado na borda: antes da D-033 não violava; agora viola.
            var e2 = touching.Evaluate(presence: PresenceRequirement.None);
            Assert.Equal(1, e2.RiverNotLine);
            Assert.Equal(1, e2.VRiver);
        }

        [Fact]
        public void BranchingRiver_IsNotALine()
        {
            var m = AsciiMap.Parse(
                "#########",
                "#S..~...#",
                "#...~...#",
                "#.~~~~~.#",
                "#...~...#",
                "#...~..G#",
                "#########");
            // Cruz: a célula central tem 4 vizinhas rio. Pontas: (4,1) e (4,5) na borda; (2,3) e (6,3) soltas.
            var e = m.Evaluate(presence: PresenceRequirement.None);
            Assert.Equal(1, e.RiverNotLine);
            Assert.Equal(2, e.RiverBadEndpoints);
            Assert.Equal(3, e.VRiver);
            Assert.Equal(0, e.LongestRiverLine);
        }

        [Fact]
        public void RiverAroundLake_CountsLittle()
        {
            var m = AsciiMap.Parse(
                "##########",
                "#S.......#",
                "#..~~~~..#",
                "#..~LL~..#",
                "#..~~~...#",
                "#.......G#",
                "##########");
            // Rio em "C" de 9 células contornando o lago, pontas (6,3) e (5,4), ambas no lago: rio válido.
            // Das 9 células, só os cantos (3,2), (6,2) e (3,4) não encostam no lago → comprimento 3.
            var e = m.Evaluate(presence: new PresenceRequirement { RiverMinLength = 16, MountainMinSize = 0 });
            Assert.Equal(0, e.VRiver);
            Assert.Equal(3, e.LongestValidRiver);
        }

        [Fact]
        public void DefaultRequirement_IsHalfInteriorWidthAndEight()
        {
            var ev = new MapEvaluator(AsciiMap.Roles, 34, 34);
            Assert.Equal(16, ev.Presence.RiverMinLength);
            Assert.Equal(8, ev.Presence.MountainMinSize);
            var ev64 = new MapEvaluator(AsciiMap.Roles, 66, 66);
            Assert.Equal(32, ev64.Presence.RiverMinLength);
        }

        [Fact]
        public void Normalization_AppliesToPresence()
        {
            var m = AsciiMap.Parse(RiverAndChain);
            var e = m.Evaluate(new ViolationNormalization { Presence = 16 },
                               new PresenceRequirement { RiverMinLength = 5, MountainMinSize = 8 });
            Assert.Equal(0.5, e.NPresence, 12); // 8 / 16
            Assert.Equal(0.5, e.ViolationSum, 12);
        }
    }
}
