using System;
using System.Collections.Generic;

namespace Wfc.Core.Tiles
{
    /// <summary>Direções da vizinhança de 4. y cresce para baixo; célula = y·W + x.</summary>
    public static class Direction
    {
        public const int Up = 0;
        public const int Right = 1;
        public const int Down = 2;
        public const int Left = 3;
        public const int Count = 4;

        public static readonly int[] Dx = { 0, 1, 0, -1 };
        public static readonly int[] Dy = { -1, 0, 1, 0 };

        public static int Opposite(int d) => (d + 2) & 3;
    }

    /// <summary>Descrição de um módulo (tile).</summary>
    public sealed class TileInfo
    {
        public TileInfo(string name, string category, bool navigable, double baseHeight, double weight, int moveCost = 1)
        {
            if (moveCost < 1) throw new ArgumentOutOfRangeException(nameof(moveCost), "moveCost precisa ser ≥ 1.");
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Nome vazio.", nameof(name));
            if (weight < 0 || double.IsNaN(weight) || double.IsInfinity(weight))
                throw new ArgumentOutOfRangeException(nameof(weight));
            Name = name;
            Category = category ?? "";
            Navigable = navigable;
            BaseHeight = baseHeight;
            Weight = weight;
            MoveCost = moveCost;
        }

        public string Name { get; }
        public string Category { get; }
        public bool Navigable { get; }
        public double BaseHeight { get; }
        public double Weight { get; }
        /// <summary>Custo de atravessar o módulo no A* (D-043). 1 = custo uniforme.</summary>
        public int MoveCost { get; }
    }

    /// <summary>
    /// Conjunto de módulos com as regras de adjacência em bitset.
    /// Compat[d][a] = conjunto de módulos permitidos na vizinha de direção d de uma célula com o módulo a.
    /// Imutável depois de construído.
    /// </summary>
    public sealed class Tileset
    {
        public const int MaxTiles = 64;

        private readonly TileInfo[] _tiles;
        private readonly ulong[][] _compat;
        private readonly Dictionary<string, int> _index;

        public Tileset(IReadOnlyList<TileInfo> tiles, ulong[][] compat)
        {
            if (tiles == null) throw new ArgumentNullException(nameof(tiles));
            if (tiles.Count == 0 || tiles.Count > MaxTiles)
                throw new ArgumentException($"O tileset precisa ter de 1 a {MaxTiles} módulos.");
            if (compat == null || compat.Length != Direction.Count)
                throw new ArgumentException("compat precisa ter 4 direções.");

            Count = tiles.Count;
            _tiles = new TileInfo[Count];
            _index = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < Count; i++)
            {
                _tiles[i] = tiles[i];
                if (_index.ContainsKey(tiles[i].Name)) throw new ArgumentException($"Módulo duplicado: {tiles[i].Name}");
                _index[tiles[i].Name] = i;
            }

            ulong all = AllMask(Count);
            _compat = new ulong[Direction.Count][];
            for (int d = 0; d < Direction.Count; d++)
            {
                if (compat[d] == null || compat[d].Length != Count)
                    throw new ArgumentException("compat[d] precisa ter um bitset por módulo.");
                _compat[d] = (ulong[])compat[d].Clone();
                for (int a = 0; a < Count; a++)
                    if ((_compat[d][a] & ~all) != 0) throw new ArgumentException("Bit fora do tileset em compat.");
            }

            // Consistência: b pode ficar na direção d de a ⇔ a pode ficar na direção oposta de b.
            for (int d = 0; d < Direction.Count; d++)
            for (int a = 0; a < Count; a++)
            for (int b = 0; b < Count; b++)
            {
                bool ab = ((_compat[d][a] >> b) & 1UL) != 0;
                bool ba = ((_compat[Direction.Opposite(d)][b] >> a) & 1UL) != 0;
                if (ab != ba)
                    throw new ArgumentException(
                        $"Adjacência inconsistente entre {_tiles[a].Name} e {_tiles[b].Name} na direção {d}.");
            }

            for (int i = 0; i < Count; i++)
                if (_tiles[i].Weight > 0) PositiveWeightMask |= 1UL << i;
        }

        public int Count { get; }

        /// <summary>Módulos com peso &gt; 0: os únicos que podem surgir em células livres.</summary>
        public ulong PositiveWeightMask { get; }

        public TileInfo this[int id] => _tiles[id];

        public ulong Compat(int direction, int tile) => _compat[direction][tile];

        public bool Allows(int a, int direction, int b) => ((_compat[direction][a] >> b) & 1UL) != 0;

        public int IndexOf(string name) =>
            _index.TryGetValue(name, out int id) ? id : throw new KeyNotFoundException($"Módulo inexistente: {name}");

        public bool TryIndexOf(string name, out int id) => _index.TryGetValue(name, out id);

        public static ulong AllMask(int count) => count >= 64 ? ulong.MaxValue : (1UL << count) - 1UL;
    }

    /// <summary>Monta um Tileset em código (testes e carregadores).</summary>
    public sealed class TilesetBuilder
    {
        private readonly List<TileInfo> _tiles = new List<TileInfo>();
        private readonly List<(int a, int b, int dir)> _rules = new List<(int, int, int)>();

        public int AddTile(TileInfo tile)
        {
            _tiles.Add(tile);
            return _tiles.Count - 1;
        }

        public int AddTile(string name, double weight, string category = "", bool navigable = true, double baseHeight = 0)
            => AddTile(new TileInfo(name, category, navigable, baseHeight, weight));

        /// <summary>Permite b na direção dir de a (e, por simetria, a na direção oposta de b).</summary>
        public TilesetBuilder Allow(int a, int dir, int b)
        {
            _rules.Add((a, b, dir));
            return this;
        }

        /// <summary>Permite a e b vizinhos em qualquer direção.</summary>
        public TilesetBuilder AllowAllDirections(int a, int b)
        {
            for (int d = 0; d < Direction.Count; d++) Allow(a, d, b);
            return this;
        }

        public Tileset Build()
        {
            int n = _tiles.Count;
            var compat = new ulong[Direction.Count][];
            for (int d = 0; d < Direction.Count; d++) compat[d] = new ulong[n];
            foreach (var (a, b, dir) in _rules)
            {
                if (a < 0 || a >= n || b < 0 || b >= n) throw new ArgumentOutOfRangeException(nameof(_rules));
                compat[dir][a] |= 1UL << b;
                compat[Direction.Opposite(dir)][b] |= 1UL << a;
            }
            return new Tileset(_tiles, compat);
        }
    }
}
