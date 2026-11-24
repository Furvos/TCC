using System;
using System.Diagnostics;
using Wfc.Core.Numerics;
using Wfc.Core.Random;
using Wfc.Core.Tiles;

namespace Wfc.Core.Solver
{
    /// <summary>Limites do backtracking.</summary>
    public sealed class WfcOptions
    {
        /// <summary>Backtracks permitidos numa tentativa antes de recomeçar do zero.</summary>
        public int MaxBacktracksPerAttempt { get; set; } = 1000;

        /// <summary>Recomeços permitidos depois da primeira tentativa. Esgotados, o WFC falha (V_wfc = 1).</summary>
        public int MaxRestarts { get; set; } = 4;

        /// <summary>Amplitude do ruído de desempate somado à entropia (sorteado pelo PRNG por célula).</summary>
        public double TieBreakNoise { get; set; } = 1e-6;

        /// <summary>
        /// Afinidade de vizinhança (D-043): ao sortear o módulo de uma célula, o peso de cada módulo é
        /// multiplicado por (1 + k · vizinhas já colapsadas com esse módulo). 0 = WFC sem afinidade (comportamento original).
        /// Só afeta o sorteio, não a entropia usada para escolher a célula.
        /// </summary>
        public double NeighborAffinity { get; set; } = 0;
    }

    public enum WfcFailureReason
    {
        None = 0,
        /// <summary>As células fixas são incompatíveis entre si: não há solução.</summary>
        InitialContradiction = 1,
        /// <summary>Limite de backtracking e de recomeços esgotado.</summary>
        BacktrackLimit = 2,
        /// <summary>Busca exaustiva sem solução (a pilha de decisões esvaziou).</summary>
        Exhausted = 3,
    }

    /// <summary>Resultado de uma execução do WFC.</summary>
    public sealed class WfcResult
    {
        public bool Success { get; internal set; }
        public WfcFailureReason FailureReason { get; internal set; }
        /// <summary>Módulo por célula (y·W + x). Null se falhou.</summary>
        public int[]? Tiles { get; internal set; }
        public int Width { get; internal set; }
        public int Height { get; internal set; }
        public ulong Seed { get; internal set; }
        /// <summary>Vezes em que a propagação esvaziou o domínio de alguma célula.</summary>
        public int Contradictions { get; internal set; }
        /// <summary>Decisões desfeitas (somadas em todas as tentativas).</summary>
        public int Backtracks { get; internal set; }
        public int Restarts { get; internal set; }
        /// <summary>Colapsos escolhidos pelo solver (inclui os desfeitos).</summary>
        public int Observations { get; internal set; }
        public double ElapsedMs { get; internal set; }
    }

    /// <summary>
    /// WFC Simple Tiled Model: vizinhança de 4, domínios em bitset (≤ 64 módulos), escolha da célula
    /// de menor entropia de Shannon (desempate por ruído do PRNG), propagação AC-3 com fila e
    /// backtracking cronológico com trail. Reaproveita os buffers entre execuções do mesmo tamanho.
    /// Não é thread-safe: use uma instância por thread.
    /// </summary>
    public sealed class WfcSolver
    {
        private readonly Tileset _tileset;
        private readonly int _width;
        private readonly int _height;
        private readonly int _cells;
        private readonly int[] _neighbors;   // célula·4 + direção → vizinha ou −1
        private readonly ulong[][] _compat;  // [direção][módulo]

        private readonly ulong[] _domain;
        private readonly double[] _key;      // entropia + ruído; +∞ colapsada; −∞ sem peso positivo
        private readonly double[] _noise;

        private int[] _trailCell;
        private ulong[] _trailDomain;
        private int _trailLength;

        private int[] _decisionCell;
        private int[] _decisionTile;
        private int[] _decisionMark;
        private int _decisionLength;

        private readonly int[] _queue;
        private readonly bool[] _queued;
        private int _queueHead;
        private int _queueTail;

        private CellWeights _weights = null!;
        private double _affinity;
        private Pcg32 _rng;
        private int _contradictions;

        public WfcSolver(Tileset tileset, int width, int height)
        {
            _tileset = tileset ?? throw new ArgumentNullException(nameof(tileset));
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            _width = width;
            _height = height;
            _cells = width * height;

            _neighbors = new int[_cells * Direction.Count];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            for (int d = 0; d < Direction.Count; d++)
            {
                int nx = x + Direction.Dx[d], ny = y + Direction.Dy[d];
                _neighbors[(y * width + x) * Direction.Count + d] =
                    nx >= 0 && ny >= 0 && nx < width && ny < height ? ny * width + nx : -1;
            }

            _compat = new ulong[Direction.Count][];
            for (int d = 0; d < Direction.Count; d++)
            {
                _compat[d] = new ulong[tileset.Count];
                for (int t = 0; t < tileset.Count; t++) _compat[d][t] = tileset.Compat(d, t);
            }

            _domain = new ulong[_cells];
            _key = new double[_cells];
            _noise = new double[_cells];
            _trailCell = new int[_cells * 4];
            _trailDomain = new ulong[_cells * 4];
            _decisionCell = new int[_cells];
            _decisionTile = new int[_cells];
            _decisionMark = new int[_cells];
            _queue = new int[_cells + 1]; // +1: fila circular cheia não pode parecer vazia
            _queued = new bool[_cells];
        }

        public int Width => _width;
        public int Height => _height;
        public Tileset Tileset => _tileset;

        /// <summary>
        /// Gera um mapa.
        /// </summary>
        /// <param name="seed">Seed do PRNG do WFC (mesma seed + mesmas entradas → mesmo mapa).</param>
        /// <param name="fixedTiles">Módulo pré-fixado por célula, ou −1 para célula livre. Null = tudo livre.</param>
        /// <param name="weights">Pesos por célula. Null = pesos-base do tileset.</param>
        public WfcResult Run(ulong seed, int[]? fixedTiles = null, CellWeights? weights = null, WfcOptions? options = null)
        {
            options ??= new WfcOptions();
            if (fixedTiles != null && fixedTiles.Length != _cells)
                throw new ArgumentException("fixedTiles precisa ter W·H posições.", nameof(fixedTiles));

            var sw = Stopwatch.StartNew();
            _weights = weights ?? new BaseWeights(_tileset);
            _affinity = options.NeighborAffinity;
            if (_affinity < 0 || double.IsNaN(_affinity) || double.IsInfinity(_affinity))
                throw new ArgumentOutOfRangeException(nameof(options), "NeighborAffinity precisa ser finita e ≥ 0.");
            _rng = new Pcg32(seed, SeedStreams.Wfc);
            _contradictions = 0;
            var result = new WfcResult { Width = _width, Height = _height, Seed = seed };
            int backtracks = 0, observations = 0;

            for (int attempt = 0; attempt <= options.MaxRestarts; attempt++)
            {
                result.Restarts = attempt;
                if (!Initialize(fixedTiles, options))
                {
                    // Contradição sem nenhuma decisão tomada: as células fixas não têm solução.
                    result.FailureReason = WfcFailureReason.InitialContradiction;
                    break;
                }

                int attemptBacktracks = 0;
                bool restart = false;
                while (true)
                {
                    int cell = SelectCell();
                    if (cell < 0)
                    {
                        result.Success = true;
                        break;
                    }

                    bool ok;
                    int tile = SelectTile(cell);
                    if (tile < 0)
                    {
                        // Célula sem módulo de peso positivo: trata como contradição.
                        _contradictions++;
                        ok = false;
                    }
                    else
                    {
                        observations++;
                        _decisionCell[_decisionLength] = cell;
                        _decisionTile[_decisionLength] = tile;
                        _decisionMark[_decisionLength] = _trailLength;
                        _decisionLength++;
                        SetDomain(cell, 1UL << tile);
                        Enqueue(cell);
                        ok = Propagate();
                    }

                    if (ok) continue;

                    // Backtracking cronológico: desfaz a última decisão e proíbe o módulo escolhido.
                    while (!ok)
                    {
                        if (_decisionLength == 0)
                        {
                            result.FailureReason = WfcFailureReason.Exhausted;
                            break;
                        }
                        if (attemptBacktracks >= options.MaxBacktracksPerAttempt)
                        {
                            restart = true;
                            break;
                        }

                        attemptBacktracks++;
                        backtracks++;
                        _decisionLength--;
                        int dCell = _decisionCell[_decisionLength];
                        int dTile = _decisionTile[_decisionLength];
                        Undo(_decisionMark[_decisionLength]);

                        ulong banned = _domain[dCell] & ~(1UL << dTile);
                        if (banned == 0)
                        {
                            _contradictions++;
                            continue;
                        }
                        SetDomain(dCell, banned);
                        Enqueue(dCell);
                        ok = Propagate();
                    }

                    if (!ok) break;
                }

                if (result.Success || result.FailureReason == WfcFailureReason.Exhausted) break;
                if (!restart) break;
                if (attempt == options.MaxRestarts) result.FailureReason = WfcFailureReason.BacktrackLimit;
            }

            if (result.Success)
            {
                var tiles = new int[_cells];
                for (int c = 0; c < _cells; c++) tiles[c] = Bits.TrailingZeroCount(_domain[c]);
                result.Tiles = tiles;
                result.FailureReason = WfcFailureReason.None;
            }

            result.Contradictions = _contradictions;
            result.Backtracks = backtracks;
            result.Observations = observations;
            sw.Stop();
            result.ElapsedMs = sw.Elapsed.TotalMilliseconds;
            _weights = null!;
            return result;
        }

        private bool Initialize(int[]? fixedTiles, WfcOptions options)
        {
            _trailLength = 0;
            _decisionLength = 0;
            _queueHead = _queueTail = 0;
            Array.Clear(_queued, 0, _cells);

            // Módulos de peso-base 0 (ex.: border) só existem em células fixas (D-005).
            ulong free = _tileset.PositiveWeightMask;
            for (int c = 0; c < _cells; c++)
            {
                int f = fixedTiles == null ? -1 : fixedTiles[c];
                if (f >= 0)
                {
                    if (f >= _tileset.Count) throw new ArgumentOutOfRangeException(nameof(fixedTiles));
                    _domain[c] = 1UL << f;
                }
                else
                {
                    _domain[c] = free;
                }
                _noise[c] = _rng.NextDouble() * options.TieBreakNoise;
            }

            for (int c = 0; c < _cells; c++) Enqueue(c);
            if (!Propagate()) return false;

            // O trail da propagação inicial não precisa ser desfeito: vale para toda a tentativa.
            _trailLength = 0;
            for (int c = 0; c < _cells; c++) UpdateKey(c);
            return true;
        }

        private int SelectCell()
        {
            int best = -1;
            double bestKey = double.PositiveInfinity;
            double[] key = _key;
            for (int c = 0; c < key.Length; c++)
            {
                if (key[c] < bestKey)
                {
                    bestKey = key[c];
                    best = c;
                }
            }
            return best;
        }

        private int SelectTile(int cell)
        {
            ulong m = _domain[cell];
            double total = 0;
            for (ulong b = m; b != 0; b &= b - 1) { int tb = Bits.TrailingZeroCount(b); total += _weights.Weight(cell, tb) * Affinity(cell, tb); }
            if (!(total > 0)) return -1;

            double r = _rng.NextDouble() * total;
            int last = -1;
            for (ulong b = m; b != 0; b &= b - 1)
            {
                int t = Bits.TrailingZeroCount(b);
                double w = _weights.Weight(cell, t) * Affinity(cell, t);
                if (w <= 0) continue;
                last = t;
                if (r < w) return t;
                r -= w;
            }
            return last; // arredondamento
        }

        private double Affinity(int cell, int tile)
        {
            if (_affinity == 0) return 1.0;
            ulong single = 1UL << tile;
            int same = 0, nbBase = cell * Direction.Count;
            for (int d = 0; d < Direction.Count; d++)
            {
                int nb = _neighbors[nbBase + d];
                if (nb >= 0 && _domain[nb] == single) same++;
            }
            return 1.0 + _affinity * same;
        }

        private bool Propagate()
        {
            while (_queueHead != _queueTail)
            {
                int c = _queue[_queueHead];
                _queueHead = _queueHead + 1 == _queue.Length ? 0 : _queueHead + 1;
                _queued[c] = false;

                ulong dom = _domain[c];
                int nbBase = c * Direction.Count;
                for (int d = 0; d < Direction.Count; d++)
                {
                    int nb = _neighbors[nbBase + d];
                    if (nb < 0) continue;

                    ulong allowed = 0;
                    ulong[] compat = _compat[d];
                    for (ulong b = dom; b != 0; b &= b - 1) allowed |= compat[Bits.TrailingZeroCount(b)];

                    ulong old = _domain[nb];
                    ulong reduced = old & allowed;
                    if (reduced == old) continue;
                    if (reduced == 0)
                    {
                        _contradictions++;
                        ClearQueue();
                        return false;
                    }
                    SetDomain(nb, reduced);
                    Enqueue(nb);
                }
            }
            return true;
        }

        private void SetDomain(int cell, ulong domain)
        {
            if (_trailLength == _trailCell.Length)
            {
                Array.Resize(ref _trailCell, _trailCell.Length * 2);
                Array.Resize(ref _trailDomain, _trailDomain.Length * 2);
            }
            _trailCell[_trailLength] = cell;
            _trailDomain[_trailLength] = _domain[cell];
            _trailLength++;
            _domain[cell] = domain;
            UpdateKey(cell);
        }

        private void Undo(int mark)
        {
            while (_trailLength > mark)
            {
                _trailLength--;
                int c = _trailCell[_trailLength];
                _domain[c] = _trailDomain[_trailLength];
                UpdateKey(c);
            }
        }

        private void UpdateKey(int cell)
        {
            ulong m = _domain[cell];
            if ((m & (m - 1)) == 0)
            {
                _key[cell] = double.PositiveInfinity; // colapsada (ou vazia, durante uma contradição)
                return;
            }

            double sum = 0, sumWLogW = 0;
            for (ulong b = m; b != 0; b &= b - 1)
            {
                int t = Bits.TrailingZeroCount(b);
                double w = _weights.Weight(cell, t);
                if (w <= 0) continue;
                sum += w;
                sumWLogW += _weights.WeightLogWeight(cell, t);
            }

            _key[cell] = sum > 0
                ? DetMath.Log(sum) - sumWLogW / sum + _noise[cell]
                : double.NegativeInfinity; // força a escolha e a contradição imediata
        }

        private void Enqueue(int cell)
        {
            if (_queued[cell]) return;
            _queued[cell] = true;
            _queue[_queueTail] = cell;
            _queueTail = _queueTail + 1 == _queue.Length ? 0 : _queueTail + 1;
        }

        private void ClearQueue()
        {
            while (_queueHead != _queueTail)
            {
                _queued[_queue[_queueHead]] = false;
                _queueHead = _queueHead + 1 == _queue.Length ? 0 : _queueHead + 1;
            }
        }
    }

    /// <summary>Operações de bits (BitOperations não existe em netstandard2.1).</summary>
    public static class Bits
    {
        private static readonly int[] DeBruijn64 =
        {
            0, 1, 48, 2, 57, 49, 28, 3, 61, 58, 50, 42, 38, 29, 17, 4,
            62, 55, 59, 36, 53, 51, 43, 22, 45, 39, 33, 30, 24, 18, 12, 5,
            63, 47, 56, 27, 60, 41, 37, 16, 54, 35, 52, 21, 44, 32, 23, 11,
            46, 26, 40, 15, 34, 20, 31, 10, 25, 14, 19, 9, 13, 8, 7, 6,
        };

        /// <summary>Índice do bit menos significativo ligado. Indefinido para 0 (retorna 0).</summary>
        public static int TrailingZeroCount(ulong v) =>
            DeBruijn64[((v & (ulong)-(long)v) * 0x03F79D71B4CB0A89UL) >> 58];

        public static int PopCount(ulong v)
        {
            v -= (v >> 1) & 0x5555555555555555UL;
            v = (v & 0x3333333333333333UL) + ((v >> 2) & 0x3333333333333333UL);
            v = (v + (v >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
            return (int)((v * 0x0101010101010101UL) >> 56);
        }
    }
}
