using Wfc.Core.Tiles;

namespace Wfc.Core.Solver
{
    /// <summary>Confere se uma grade respeita as regras de adjacência do tileset.</summary>
    public static class AdjacencyValidator
    {
        /// <summary>Número de pares de vizinhos (horizontais e verticais) proibidos pelo tileset.</summary>
        public static int CountInvalidPairs(Tileset tileset, int[] tiles, int width, int height)
        {
            int invalid = 0;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int a = tiles[y * width + x];
                if (x + 1 < width && !tileset.Allows(a, Direction.Right, tiles[y * width + x + 1])) invalid++;
                if (y + 1 < height && !tileset.Allows(a, Direction.Down, tiles[(y + 1) * width + x])) invalid++;
            }
            return invalid;
        }
    }
}
