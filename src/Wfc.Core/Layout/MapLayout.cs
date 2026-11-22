using System;
using Wfc.Core.Random;

namespace Wfc.Core.Layout
{
    /// <summary>Posição de uma célula na grade (x para a direita, y para baixo).</summary>
    public readonly struct GridPoint : IEquatable<GridPoint>
    {
        public GridPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public int ManhattanTo(GridPoint other) => System.Math.Abs(X - other.X) + System.Math.Abs(Y - other.Y);
        public bool Equals(GridPoint other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is GridPoint p && Equals(p);
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
    }

    /// <summary>Opções do sorteio de spawn e objetivo (SPEC 2).</summary>
    public sealed class AnchorOptions
    {
        /// <summary>Âncoras em metades opostas do mapa (corte vertical ou horizontal sorteado).</summary>
        public bool OppositeHalves { get; set; } = true;

        /// <summary>Distância mínima de Manhattan entre as âncoras. Null = W/2 (área interna).</summary>
        public int? MinDistance { get; set; }

        public int MaxAttempts { get; set; } = 100_000;
    }

    /// <summary>Spawn e objetivo em coordenadas da área interna.</summary>
    public readonly struct Anchors
    {
        public Anchors(GridPoint spawn, GridPoint goal)
        {
            Spawn = spawn;
            Goal = goal;
        }

        public GridPoint Spawn { get; }
        public GridPoint Goal { get; }
    }

    public static class AnchorSampler
    {
        /// <summary>
        /// Sorteia as âncoras a partir da seed-base, num fluxo próprio do PCG32.
        /// A mesma seed-base produz as mesmas âncoras em todos os grupos (G1 a G4).
        /// </summary>
        public static Anchors Sample(ulong seedBase, int interiorWidth, int interiorHeight, AnchorOptions? options = null)
        {
            options ??= new AnchorOptions();
            if (interiorWidth < 2 || interiorHeight < 2) throw new ArgumentOutOfRangeException(nameof(interiorWidth));
            int minDist = options.MinDistance ?? interiorWidth / 2;
            var rng = new Pcg32(seedBase, SeedStreams.Anchors);

            for (int attempt = 0; attempt < options.MaxAttempts; attempt++)
            {
                GridPoint a, b;
                if (options.OppositeHalves)
                {
                    bool verticalCut = rng.NextInt(2) == 0;
                    bool spawnFirstHalf = rng.NextInt(2) == 0;
                    GridPoint p1, p2;
                    if (verticalCut)
                    {
                        int half = interiorWidth / 2;
                        p1 = new GridPoint(rng.NextInt(half), rng.NextInt(interiorHeight));
                        p2 = new GridPoint(half + rng.NextInt(interiorWidth - half), rng.NextInt(interiorHeight));
                    }
                    else
                    {
                        int half = interiorHeight / 2;
                        p1 = new GridPoint(rng.NextInt(interiorWidth), rng.NextInt(half));
                        p2 = new GridPoint(rng.NextInt(interiorWidth), half + rng.NextInt(interiorHeight - half));
                    }
                    (a, b) = spawnFirstHalf ? (p1, p2) : (p2, p1);
                }
                else
                {
                    a = new GridPoint(rng.NextInt(interiorWidth), rng.NextInt(interiorHeight));
                    b = new GridPoint(rng.NextInt(interiorWidth), rng.NextInt(interiorHeight));
                }

                if (!a.Equals(b) && a.ManhattanTo(b) >= minDist) return new Anchors(a, b);
            }

            throw new InvalidOperationException("Não foi possível sortear âncoras com as restrições dadas.");
        }
    }

    /// <summary>
    /// Grade completa de um experimento: área interna W×H cercada por um anel de borda (SPEC 1, D-005),
    /// com spawn e objetivo pré-colapsados (SPEC 2, D-007). Coordenadas desta classe são da grade completa.
    /// </summary>
    public sealed class MapLayout
    {
        private MapLayout(int interiorWidth, int interiorHeight, int[] fixedTiles, GridPoint spawn, GridPoint goal)
        {
            InteriorWidth = interiorWidth;
            InteriorHeight = interiorHeight;
            FixedTiles = fixedTiles;
            Spawn = spawn;
            Goal = goal;
        }

        public const int BorderThickness = 1;

        public int InteriorWidth { get; }
        public int InteriorHeight { get; }
        public int Width => InteriorWidth + 2 * BorderThickness;
        public int Height => InteriorHeight + 2 * BorderThickness;
        public int CellCount => Width * Height;

        /// <summary>Módulo fixo por célula, ou −1 para célula livre. Não modificar.</summary>
        public int[] FixedTiles { get; }

        public GridPoint Spawn { get; }
        public GridPoint Goal { get; }

        public int CellIndex(GridPoint p) => p.Y * Width + p.X;

        public static MapLayout Create(int interiorWidth, int interiorHeight, Anchors anchors, int borderTile, int anchorTile)
        {
            int w = interiorWidth + 2 * BorderThickness;
            int h = interiorHeight + 2 * BorderThickness;
            var fixedTiles = new int[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool ring = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                fixedTiles[y * w + x] = ring ? borderTile : -1;
            }

            var spawn = new GridPoint(anchors.Spawn.X + BorderThickness, anchors.Spawn.Y + BorderThickness);
            var goal = new GridPoint(anchors.Goal.X + BorderThickness, anchors.Goal.Y + BorderThickness);
            fixedTiles[spawn.Y * w + spawn.X] = anchorTile;
            fixedTiles[goal.Y * w + goal.X] = anchorTile;
            return new MapLayout(interiorWidth, interiorHeight, fixedTiles, spawn, goal);
        }
    }
}
