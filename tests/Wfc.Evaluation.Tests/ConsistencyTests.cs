using System;
using System.Collections.Generic;
using Wfc.Core.Layout;
using Wfc.Core.Solver;
using Xunit;

namespace Wfc.Evaluation.Tests
{
    /// <summary>
    /// Confere a avaliação em mapas reais do WFC contra implementações de referência simples e lentas.
    /// </summary>
    public class ConsistencyTests
    {
        private static (int[] tiles, MapLayout layout) G1(int size, ulong seed)
        {
            var ts = AsciiMap.Tileset;
            var anchors = AnchorSampler.Sample(seed, size, size);
            var layout = MapLayout.Create(size, size, anchors, ts.IndexOf("border"), ts.IndexOf("grass"));
            var r = new WfcSolver(ts, layout.Width, layout.Height).Run(seed, layout.FixedTiles);
            return (r.Tiles!, layout);
        }

        [Fact]
        public void AStarLength_EqualsBfsDistance_AndPathIsValid()
        {
            var roles = AsciiMap.Roles;
            int withPath = 0;
            for (ulong seed = 0; seed < 200; seed++)
            {
                var (tiles, layout) = G1(32, seed);
                var e = new MapEvaluator(roles, layout.Width, layout.Height).Evaluate(tiles, layout.Spawn, layout.Goal);
                int bfs = ReferenceBfs(tiles, layout, roles);
                Assert.Equal(bfs, e.PathLength);
                Assert.Equal(bfs >= 0, e.HasPath);
                if (!e.HasPath) continue;
                withPath++;
                Assert.Equal(layout.Spawn, e.Path![0]);
                Assert.Equal(layout.Goal, e.Path[e.Path.Count - 1]);
                for (int i = 0; i < e.Path.Count; i++)
                {
                    Assert.True(roles.Navigable[tiles[e.Path[i].Y * layout.Width + e.Path[i].X]]);
                    if (i > 0) Assert.Equal(1, e.Path[i - 1].ManhattanTo(e.Path[i]));
                }
            }
            Assert.True(withPath > 0);
        }

        /// <summary>
        /// Grades aleatórias (não do WFC) com ~45% de células não navegáveis, para haver muitos mapas desconectados.
        /// Nos mapas G1 do WFC quase sempre há caminho, então eles não testariam V_conn &gt; 0.
        /// </summary>
        [Fact]
        public void VConn_EqualsReferenceDijkstra()
        {
            var roles = AsciiMap.Roles;
            var ts = AsciiMap.Tileset;
            int[] pool =
            {
                ts.IndexOf("grass"), ts.IndexOf("forest"), ts.IndexOf("path"), ts.IndexOf("hill"),
                ts.IndexOf("mountain"), ts.IndexOf("river"), ts.IndexOf("lake"),
            };
            int disconnected = 0;
            for (ulong seed = 0; seed < 300; seed++)
            {
                var anchors = AnchorSampler.Sample(seed, 24, 24);
                var layout = MapLayout.Create(24, 24, anchors, ts.IndexOf("border"), ts.IndexOf("grass"));
                var rng = new Wfc.Core.Random.Pcg32(seed, 7);
                var tiles = new int[layout.CellCount];
                for (int c = 0; c < tiles.Length; c++)
                    tiles[c] = layout.FixedTiles[c] >= 0 ? layout.FixedTiles[c] : pool[rng.NextInt(pool.Length)];

                var e = new MapEvaluator(roles, layout.Width, layout.Height).Evaluate(tiles, layout.Spawn, layout.Goal);
                Assert.Equal(ReferenceCrossings(tiles, layout, roles), e.VConn);
                Assert.Equal(e.VConn, e.ConnCells.Count);
                Assert.Equal(ReferenceBfs(tiles, layout, roles), e.PathLength);
                if (e.VConn > 0) disconnected++;
            }
            Assert.True(disconnected > 50, $"poucos mapas desconectados na amostra ({disconnected})");
        }

        [Fact]
        public void Evaluator_IsReusableAcrossMaps()
        {
            var roles = AsciiMap.Roles;
            var (t1, l1) = G1(32, 1);
            var (t2, l2) = G1(32, 2);
            var shared = new MapEvaluator(roles, l1.Width, l1.Height);
            shared.Evaluate(t1, l1.Spawn, l1.Goal);
            var a = shared.Evaluate(t2, l2.Spawn, l2.Goal);
            var b = new MapEvaluator(roles, l2.Width, l2.Height).Evaluate(t2, l2.Spawn, l2.Goal);
            Assert.Equal(b.VConn, a.VConn);
            Assert.Equal(b.VRiver, a.VRiver);
            Assert.Equal(b.VMountain, a.VMountain);
            Assert.Equal(b.PathLength, a.PathLength);
            Assert.Equal(b.ReachableNavigable, a.ReachableNavigable);
        }

        /// <summary>BFS simples, sem nada reaproveitado do avaliador.</summary>
        private static int ReferenceBfs(int[] tiles, MapLayout layout, TileRoles roles)
        {
            int w = layout.Width, n = tiles.Length;
            var dist = new int[n];
            Array.Fill(dist, -1);
            int s = layout.CellIndex(layout.Spawn), g = layout.CellIndex(layout.Goal);
            var q = new Queue<int>();
            dist[s] = 0;
            q.Enqueue(s);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                foreach (int nb in Neighbors(c, w, layout.Height))
                {
                    if (dist[nb] >= 0 || !roles.Navigable[tiles[nb]]) continue;
                    dist[nb] = dist[c] + 1;
                    q.Enqueue(nb);
                }
            }
            return dist[g];
        }

        /// <summary>Dijkstra com fila de prioridade: custo 1 ao entrar em célula não navegável; border proibida.</summary>
        private static int ReferenceCrossings(int[] tiles, MapLayout layout, TileRoles roles)
        {
            int w = layout.Width, n = tiles.Length;
            var dist = new int[n];
            Array.Fill(dist, int.MaxValue);
            int s = layout.CellIndex(layout.Spawn), g = layout.CellIndex(layout.Goal);
            var pq = new PriorityQueue<int, int>();
            dist[s] = 0;
            pq.Enqueue(s, 0);
            while (pq.TryDequeue(out int c, out int d))
            {
                if (d > dist[c]) continue;
                foreach (int nb in Neighbors(c, w, layout.Height))
                {
                    if (roles.IsBorder[tiles[nb]]) continue;
                    int nd = d + (roles.Navigable[tiles[nb]] ? 0 : 1);
                    if (nd >= dist[nb]) continue;
                    dist[nb] = nd;
                    pq.Enqueue(nb, nd);
                }
            }
            return dist[g];
        }

        private static IEnumerable<int> Neighbors(int c, int w, int h)
        {
            int x = c % w, y = c / w;
            if (y > 0) yield return c - w;
            if (x + 1 < w) yield return c + 1;
            if (y + 1 < h) yield return c + w;
            if (x > 0) yield return c - 1;
        }
    }
}
