using Wfc.Evaluation;
using Xunit;

namespace Wfc.Evaluation.Tests
{
    /// <summary>V_road — Estrada ligando spawn e objetivo (D-045).</summary>
    public class RoadTests
    {
        private static PresenceRequirement RoadOnly => new PresenceRequirement { RiverMinLength = 0, MountainMinSize = 0, Road = true };

        [Fact]
        public void NotRequired_IsZero()
        {
            var e = AsciiMap.Parse(
                "#######",
                "#S...G#",
                "#######").Evaluate();
            Assert.Equal(0, e.VRoad);
            Assert.True(e.Feasible);
        }

        [Fact]
        public void FullRoad_IsZeroAndFeasible()
        {
            var e = AsciiMap.Parse(
                "#######",
                "#S===G#",
                "#######").Evaluate(presence: RoadOnly);
            Assert.Equal(0, e.VRoad);
            Assert.True(e.Feasible);
        }

        [Fact]
        public void NoRoad_CountsRouteCellsExceptAnchors()
        {
            var e = AsciiMap.Parse(
                "#######",
                "#S...G#",
                "#######").Evaluate(presence: RoadOnly);
            Assert.Equal(3, e.RoadOffRoute);
            Assert.Equal(0, e.RoadOrphans);
            Assert.Equal(3, e.VRoad);
            Assert.False(e.Feasible);
        }

        [Fact]
        public void GapInRoad_IsGraded()
        {
            var e = AsciiMap.Parse(
                "#########",
                "#S=..==G#",
                "#########").Evaluate(presence: RoadOnly);
            Assert.Equal(2, e.RoadOffRoute);
        }

        [Fact]
        public void DetourAlongRoad_BeatsShortOffRoad()
        {
            // Reto pela grama: 3 células fora da estrada. Pela estrada de cima: 0.
            var e = AsciiMap.Parse(
                "#######",
                "#=====#",
                "#S...G#",
                "#######").Evaluate(presence: RoadOnly);
            Assert.Equal(0, e.RoadOffRoute);
            Assert.Equal(0, e.RoadOrphans);
        }

        [Fact]
        public void OrphanRoadCells_AreCounted()
        {
            var e = AsciiMap.Parse(
                "#########",
                "#S=====G#",
                "#.......#",
                "#.==...=#",
                "#########").Evaluate(presence: RoadOnly);
            Assert.Equal(0, e.RoadOffRoute);
            Assert.Equal(3, e.RoadOrphans);
            Assert.Equal(3, e.VRoad);
        }

        [Fact]
        public void OrphansTolerated_WhenDisabled()
        {
            var p = RoadOnly;
            p.RoadOrphans = false;
            var e = AsciiMap.Parse(
                "#########",
                "#S=====G#",
                "#.......#",
                "#.==...=#",
                "#########").Evaluate(presence: p);
            Assert.Equal(3, e.RoadOrphans); // ainda medidas
            Assert.Equal(0, e.VRoad);
            Assert.True(e.Feasible);
        }

        [Fact]
        public void BranchConnectedToMainRoad_IsNotOrphan()
        {
            var e = AsciiMap.Parse(
                "#########",
                "#S=====G#",
                "#...=...#",
                "#...=...#",
                "#########").Evaluate(presence: RoadOnly);
            Assert.Equal(0, e.VRoad);
        }

        [Fact]
        public void BridgeCountsAsRoad()
        {
            var e = AsciiMap.Parse(
                "#####L####",
                "#S==b==G.#",
                "#####L####").Evaluate(presence: RoadOnly);
            Assert.Equal(0, e.RoadOffRoute);
        }

        [Fact]
        public void Disconnected_StaysGraded()
        {
            var e = AsciiMap.Parse(
                "#########",
                "#S=.M.=G#",
                "#########").Evaluate(presence: RoadOnly);
            Assert.False(e.HasPath);
            Assert.Equal(3, e.RoadOffRoute); // grama, montanha, grama
        }

        [Fact]
        public void NormalizedRoad_EntersViolationSum()
        {
            var norm = new ViolationNormalization { Road = 3 };
            var e = AsciiMap.Parse(
                "#######",
                "#S...G#",
                "#######").Evaluate(norm, RoadOnly);
            Assert.Equal(1.0, e.NRoad, 9);
            Assert.Equal(1.0, e.ViolationSum, 9);
        }
    }
}
