using System;
using System.Collections.Generic;
using Wfc.Core.Layout;

namespace Wfc.Evaluation
{
    /// <summary>
    /// Divisores da normalização das violações (SPEC 3.1). Cada violação bruta é dividida pelo seu divisor
    /// e limitada a 1. Os valores reais vêm do lote de calibração (Fase 3); o padrão 1 deixa a escala bruta.
    /// </summary>
    public sealed class ViolationNormalization
    {
        public double Conn { get; set; } = 1;
        public double River { get; set; } = 1;
        public double Mountain { get; set; } = 1;

        public static ViolationNormalization Identity => new ViolationNormalization();
    }

    /// <summary>Resultado da avaliação de um mapa (SPEC 3 e 4).</summary>
    public sealed class MapEvaluation
    {
        // ---- Violações brutas (SPEC 3) ----
        public bool WfcFailed { get; internal set; }
        public int VWfc => WfcFailed ? 1 : 0;
        public int VConn { get; internal set; }
        public int VRiver { get; internal set; }
        public int VMountain { get; internal set; }

        /// <summary>Partes de V_river: extremidades inválidas, laços fechados, blocos 2×2.</summary>
        public int RiverBadEndpoints { get; internal set; }
        public int RiverClosedLoops { get; internal set; }
        public int RiverBlocks2x2 { get; internal set; }

        // ---- Normalizadas (cada uma em [0, 1]) ----
        public double NConn { get; internal set; }
        public double NRiver { get; internal set; }
        public double NMountain { get; internal set; }

        /// <summary>Σ violações normalizadas (pesos iguais), entre 0 e 3. Fitness da população infactível = −ViolationSum.</summary>
        public double ViolationSum => NConn + NRiver + NMountain;

        /// <summary>Factível ⇔ todas as violações brutas são zero.</summary>
        public bool Feasible => !WfcFailed && VConn == 0 && VRiver == 0 && VMountain == 0;

        // ---- Conectividade ----
        public bool HasPath { get; internal set; }
        /// <summary>Menor caminho spawn→objetivo em passos (A*); −1 sem caminho.</summary>
        public int PathLength { get; internal set; } = -1;
        /// <summary>Distância de Manhattan entre as âncoras.</summary>
        public int AnchorDistance { get; internal set; }
        public List<GridPoint>? Path { get; internal set; }
        public int ReachableNavigable { get; internal set; }
        public int TotalNavigable { get; internal set; }

        // ---- Qualidade (SPEC 4): definida quando há caminho; usada só nos factíveis ----
        public double QSinuosity { get; internal set; } = double.NaN;
        public double QReach { get; internal set; } = double.NaN;
        public double QVariety { get; internal set; } = double.NaN;
        /// <summary>Média das três notas; NaN se o mapa não é factível (a qualidade só vale para factíveis).</summary>
        public double Quality => Feasible ? (QSinuosity + QReach + QVariety) / 3.0 : double.NaN;

        // ---- Células em violação, por tipo (para o viewer) ----
        public List<GridPoint> ConnCells { get; } = new List<GridPoint>();
        public List<GridPoint> RiverCells { get; } = new List<GridPoint>();
        public List<GridPoint> MountainCells { get; } = new List<GridPoint>();
    }

    /// <summary>
    /// Avalia mapas de um tamanho fixo. Reaproveita buffers entre chamadas; não é thread-safe.
    /// Vizinhança de 4 em tudo, exceto na variedade no percurso (vizinhança de 8, SPEC 4).
    /// </summary>
    public sealed class MapEvaluator
    {
        private static readonly int[] Dx = { 0, 1, 0, -1 };
        private static readonly int[] Dy = { -1, 0, 1, 0 };

        private readonly TileRoles _roles;
        private readonly int _w, _h, _n;
        private readonly int[] _nb; // célula·4 + d → vizinha ou −1

        private readonly int[] _dist;
        private readonly int[] _parent;
        private readonly int[] _deque;
        private readonly int[] _queue;
        private readonly int[] _mark;
        private readonly bool[] _flag;
        private int _stamp;
        private readonly AStar _astar;

        public MapEvaluator(TileRoles roles, int width, int height)
        {
            _roles = roles ?? throw new ArgumentNullException(nameof(roles));
            _w = width;
            _h = height;
            _n = width * height;
            _nb = new int[_n * 4];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            for (int d = 0; d < 4; d++)
            {
                int nx = x + Dx[d], ny = y + Dy[d];
                _nb[(y * width + x) * 4 + d] = nx >= 0 && ny >= 0 && nx < width && ny < height ? ny * width + nx : -1;
            }
            _dist = new int[_n];
            _parent = new int[_n];
            _deque = new int[_n * 4 + 4];
            _queue = new int[_n];
            _mark = new int[_n];
            _flag = new bool[_n];
            _astar = new AStar(width, height, _nb);
        }

        public ViolationNormalization Normalization { get; set; } = ViolationNormalization.Identity;

        public int Width => _w;
        public int Height => _h;

        /// <summary>
        /// Avalia um mapa. tiles = null quando o WFC falhou (V_wfc = 1): as demais violações recebem o
        /// pior valor normalizado (1) e os valores brutos ficam em −1 (D-014).
        /// </summary>
        public MapEvaluation Evaluate(int[]? tiles, GridPoint spawn, GridPoint goal)
        {
            var e = new MapEvaluation { AnchorDistance = spawn.ManhattanTo(goal) };
            if (tiles == null)
            {
                e.WfcFailed = true;
                e.VConn = e.VRiver = e.VMountain = -1;
                e.NConn = e.NRiver = e.NMountain = 1;
                return e;
            }
            if (tiles.Length != _n) throw new ArgumentException("Grade com tamanho diferente do avaliador.", nameof(tiles));

            int s = spawn.Y * _w + spawn.X, g = goal.Y * _w + goal.X;
            Connectivity(tiles, s, g, e);
            ConnViolation(tiles, s, g, e);
            Rivers(tiles, e);
            Mountains(tiles, e);

            e.NConn = Normalize(e.VConn, Normalization.Conn);
            e.NRiver = Normalize(e.VRiver, Normalization.River);
            e.NMountain = Normalize(e.VMountain, Normalization.Mountain);

            if (e.HasPath) QualityScores(tiles, e);
            return e;
        }

        private static double Normalize(int raw, double divisor)
        {
            if (raw <= 0) return 0;
            double d = divisor > 0 ? divisor : 1;
            return System.Math.Min(1.0, raw / d);
        }

        private GridPoint P(int c) => new GridPoint(c % _w, c / _w);

        // ------------------------------------------------------------------ conectividade

        /// <summary>BFS (alcance a partir do spawn) e A* (menor caminho spawn→objetivo) sobre células navegáveis.</summary>
        private void Connectivity(int[] tiles, int s, int g, MapEvaluation e)
        {
            bool[] nav = _roles.Navigable;
            int total = 0;
            for (int c = 0; c < _n; c++) if (nav[tiles[c]]) total++;
            e.TotalNavigable = total;

            // BFS de alcance.
            int stamp = NextStamp();
            int head = 0, tail = 0, reach = 0;
            if (nav[tiles[s]])
            {
                _mark[s] = stamp;
                _queue[tail++] = s;
            }
            while (head < tail)
            {
                int c = _queue[head++];
                reach++;
                for (int d = 0; d < 4; d++)
                {
                    int nb = _nb[c * 4 + d];
                    if (nb < 0 || _mark[nb] == stamp || !nav[tiles[nb]]) continue;
                    _mark[nb] = stamp;
                    _queue[tail++] = nb;
                }
            }
            e.ReachableNavigable = reach;

            bool reachable = _mark[g] == stamp;
            if (!reachable) return;

            var path = _astar.FindPath(tiles, nav, s, g);
            if (path == null) throw new InvalidOperationException("BFS e A* discordam sobre a existência do caminho.");
            e.HasPath = true;
            e.PathLength = path.Count - 1;
            e.Path = new List<GridPoint>(path.Count);
            foreach (int c in path) e.Path.Add(P(c));
        }

        /// <summary>
        /// V_conn: menor número de células não navegáveis que um caminho spawn→objetivo atravessaria
        /// (BFS 0-1: entrar em célula não navegável custa 1). border é intransponível (D-027).
        /// </summary>
        private void ConnViolation(int[] tiles, int s, int g, MapEvaluation e)
        {
            if (e.HasPath)
            {
                e.VConn = 0;
                return;
            }
            bool[] nav = _roles.Navigable, border = _roles.IsBorder;
            for (int c = 0; c < _n; c++)
            {
                _dist[c] = int.MaxValue;
                _parent[c] = -1;
            }
            int cap = _deque.Length, head = _n, tail = _n; // deque circular
            _dist[s] = 0;
            _deque[tail++] = s;
            while (head != tail)
            {
                int c = _deque[head];
                head = head + 1 == cap ? 0 : head + 1;
                if (c == g) break;
                int dc = _dist[c];
                for (int d = 0; d < 4; d++)
                {
                    int nb = _nb[c * 4 + d];
                    if (nb < 0 || border[tiles[nb]]) continue;
                    int w = nav[tiles[nb]] ? 0 : 1;
                    if (dc + w >= _dist[nb]) continue;
                    _dist[nb] = dc + w;
                    _parent[nb] = c;
                    if (w == 0)
                    {
                        head = head == 0 ? cap - 1 : head - 1;
                        _deque[head] = nb;
                    }
                    else
                    {
                        _deque[tail] = nb;
                        tail = tail + 1 == cap ? 0 : tail + 1;
                    }
                }
            }

            if (_dist[g] == int.MaxValue)
                throw new InvalidOperationException("Objetivo inalcançável mesmo atravessando obstáculos (âncora cercada por borda?).");
            e.VConn = _dist[g];
            for (int c = g; c >= 0; c = _parent[c])
                if (!nav[tiles[c]]) e.ConnCells.Add(P(c));
            e.ConnCells.Reverse();
        }

        // ------------------------------------------------------------------ rios

        /// <summary>
        /// V_river = (a) extremidades que não encostam em lake nem border + (b) componentes sem extremidade
        /// e sem contato com lake/border (laços) + (c) blocos 2×2 só de river. Vizinhança de 4.
        /// Extremidade = célula river com no máximo 1 vizinha river (célula isolada = 1 extremidade).
        /// </summary>
        private void Rivers(int[] tiles, MapEvaluation e)
        {
            bool[] river = _roles.IsRiver, lake = _roles.IsLake, border = _roles.IsBorder;
            int stamp = NextStamp();
            Array.Clear(_flag, 0, _n); // células já reportadas
            int badEnds = 0, loops = 0, blocks = 0;

            for (int start = 0; start < _n; start++)
            {
                if (!river[tiles[start]] || _mark[start] == stamp) continue;

                // Componente por BFS.
                int head = 0, tail = 0;
                _mark[start] = stamp;
                _queue[tail++] = start;
                int endpoints = 0;
                bool touchesOutlet = false;
                while (head < tail)
                {
                    int c = _queue[head++];
                    int riverNeighbors = 0;
                    bool outlet = false;
                    for (int d = 0; d < 4; d++)
                    {
                        int nb = _nb[c * 4 + d];
                        if (nb < 0) continue;
                        int t = tiles[nb];
                        if (river[t])
                        {
                            riverNeighbors++;
                            if (_mark[nb] != stamp)
                            {
                                _mark[nb] = stamp;
                                _queue[tail++] = nb;
                            }
                        }
                        else if (lake[t] || border[t])
                        {
                            outlet = true;
                        }
                    }
                    if (outlet) touchesOutlet = true;
                    if (riverNeighbors <= 1)
                    {
                        endpoints++;
                        if (!outlet)
                        {
                            badEnds++;
                            Report(c, e.RiverCells);
                        }
                    }
                }

                if (endpoints == 0 && !touchesOutlet)
                {
                    loops++;
                    for (int i = 0; i < tail; i++) Report(_queue[i], e.RiverCells);
                }
            }

            for (int y = 0; y + 1 < _h; y++)
            for (int x = 0; x + 1 < _w; x++)
            {
                int c = y * _w + x;
                if (river[tiles[c]] && river[tiles[c + 1]] && river[tiles[c + _w]] && river[tiles[c + _w + 1]])
                {
                    blocks++;
                    Report(c, e.RiverCells);
                    Report(c + 1, e.RiverCells);
                    Report(c + _w, e.RiverCells);
                    Report(c + _w + 1, e.RiverCells);
                }
            }

            e.RiverBadEndpoints = badEnds;
            e.RiverClosedLoops = loops;
            e.RiverBlocks2x2 = blocks;
            e.VRiver = badEnds + loops + blocks;
        }

        private void Report(int c, List<GridPoint> list)
        {
            if (_flag[c]) return;
            _flag[c] = true;
            list.Add(P(c));
        }

        // ------------------------------------------------------------------ montanhas

        /// <summary>V_mountain = número de componentes de mountain (vizinhança de 4) com menos de 4 células.</summary>
        private void Mountains(int[] tiles, MapEvaluation e, int minSize = 4)
        {
            bool[] mountain = _roles.IsMountain;
            int stamp = NextStamp();
            int small = 0;
            for (int start = 0; start < _n; start++)
            {
                if (!mountain[tiles[start]] || _mark[start] == stamp) continue;
                int head = 0, tail = 0;
                _mark[start] = stamp;
                _queue[tail++] = start;
                while (head < tail)
                {
                    int c = _queue[head++];
                    for (int d = 0; d < 4; d++)
                    {
                        int nb = _nb[c * 4 + d];
                        if (nb < 0 || _mark[nb] == stamp || !mountain[tiles[nb]]) continue;
                        _mark[nb] = stamp;
                        _queue[tail++] = nb;
                    }
                }
                if (tail < minSize)
                {
                    small++;
                    for (int i = 0; i < tail; i++) e.MountainCells.Add(P(_queue[i]));
                }
            }
            e.VMountain = small;
        }

        // ------------------------------------------------------------------ qualidade

        /// <summary>SPEC 4. Calculada sempre que há caminho; MapEvaluation.Quality só a expõe para factíveis.</summary>
        private void QualityScores(int[] tiles, MapEvaluation e)
        {
            int d = e.AnchorDistance;
            e.QSinuosity = d > 0 ? Clamp01((double)e.PathLength / d - 1.0) : 0.0;
            e.QReach = e.TotalNavigable > 0 ? (double)e.ReachableNavigable / e.TotalNavigable : 0.0;

            int[] category = _roles.Category;
            int seen = 0; // bitset das categorias
            foreach (var p in e.Path!)
            {
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = p.X + dx, y = p.Y + dy;
                    if (x < 0 || y < 0 || x >= _w || y >= _h) continue;
                    int cat = category[tiles[y * _w + x]];
                    if (cat >= 0) seen |= 1 << cat;
                }
            }
            int count = 0;
            for (int b = seen; b != 0; b &= b - 1) count++;
            e.QVariety = (double)count / TileRoles.QualityCategories.Length;
        }

        private static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

        private int NextStamp()
        {
            if (++_stamp == int.MaxValue)
            {
                Array.Clear(_mark, 0, _n);
                _stamp = 1;
            }
            return _stamp;
        }
    }
}
