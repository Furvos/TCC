using System;
using System.Collections.Generic;
using Wfc.Core.Layout;

namespace Wfc.Evaluation
{
    /// <summary>
    /// Divisores da normalização das violações (SPEC 3.1). Cada violação bruta é dividida pelo seu divisor, sem
    /// teto (Teto da normalização, D-036). Os valores reais vêm da calibração (configs/normalization.json); o padrão 1
    /// deixa a escala bruta.
    /// </summary>
    public sealed class ViolationNormalization
    {
        public double Conn { get; set; } = 1;
        public double River { get; set; } = 1;
        public double Mountain { get; set; } = 1;
        public double Presence { get; set; } = 1;
        /// <summary>Divisor de V_road (D-045). Só usado quando a estrada é exigida.</summary>
        public double Road { get; set; } = 1;

        /// <summary>
        /// Limitar cada violação normalizada a 1, como na versão original da SPEC 3.1 (D-012). Desligado desde a
        /// D-036: com o teto, a busca perdia a gradação quando uma violação passava do divisor (piloto 9, 64×64).
        /// Mantido só para reproduzir pilotos antigos.
        /// </summary>
        public bool Cap { get; set; }

        public static ViolationNormalization Identity => new ViolationNormalization();
    }

    /// <summary>
    /// Exigência de presença de estruturas (Factível por ausência, D-031). Sem ela, um mapa sem rios e sem
    /// montanhas seria factível por vacuidade. 0 desliga a exigência correspondente.
    /// </summary>
    public sealed class PresenceRequirement
    {
        /// <summary>Comprimento mínimo (células longe de borda e lago) do maior rio em linha. Padrão: metade da largura interna.</summary>
        public int RiverMinLength { get; set; }
        /// <summary>Tamanho mínimo (células) da maior cadeia de montanhas. Padrão: 8.</summary>
        public int MountainMinSize { get; set; } = 8;
        /// <summary>
        /// Exige estrada ligando spawn e objetivo (Estrada ligando spawn e objetivo, D-045): liga a violação V_road.
        /// Desligada por padrão (v1).
        /// </summary>
        public bool Road { get; set; }
        /// <summary>
        /// Se V_road cobra também as estradas órfãs (parte b). Padrão true (D-045); false = só a parte (a),
        /// estrada ligando spawn e objetivo, com tiles de estrada soltos tolerados (Estrada afrouxada, D-046).
        /// </summary>
        public bool RoadOrphans { get; set; } = true;

        public static PresenceRequirement None => new PresenceRequirement { RiverMinLength = 0, MountainMinSize = 0 };

        public static PresenceRequirement Default(int interiorWidth) =>
            new PresenceRequirement { RiverMinLength = interiorWidth / 2, MountainMinSize = 8 };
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
        /// <summary>
        /// V_presence (D-031): células que faltam ao maior rio válido para chegar ao mínimo, mais células que faltam
        /// à maior cadeia de montanhas.
        /// </summary>
        public int VPresence { get; internal set; }
        /// <summary>
        /// V_road (D-045) = RoadOffRoute + RoadOrphans; 0 quando a estrada não é exigida.
        /// </summary>
        public int VRoad { get; internal set; }
        /// <summary>
        /// Menor número de células fora da estrada num percurso spawn→objetivo (BFS 0-1: entrar em estrada custa 0,
        /// em outra célula custa 1; as âncoras não contam). Com caminho navegável, só por células navegáveis;
        /// sem caminho, atravessar obstáculos também é permitido (como em V_conn), para manter a gradação.
        /// </summary>
        public int RoadOffRoute { get; internal set; }
        /// <summary>Células de estrada fora da estrada principal (componentes de estrada que não tocam esse percurso).</summary>
        public int RoadOrphans { get; internal set; }

        /// <summary>
        /// Comprimento do maior rio válido: linha de foz a foz (as duas pontas em lago ou borda), contando só as
        /// células que não encostam em borda nem lago (D-032, D-033).
        /// </summary>
        public int LongestValidRiver { get; internal set; }
        /// <summary>
        /// Comprimento do maior rio em forma de linha, com ou sem pontas soltas (mesma contagem de células).
        /// É a medida da presença (D-033): permite ao GA crescer o rio aos poucos; V_river cobra as pontas.
        /// </summary>
        public int LongestRiverLine { get; internal set; }
        /// <summary>Maior componente de montanha (vizinhança de 4).</summary>
        public int LargestMountain { get; internal set; }

        /// <summary>Partes de V_river: extremidades inválidas, componentes sem forma de linha, blocos 2×2.</summary>
        public int RiverBadEndpoints { get; internal set; }
        /// <summary>
        /// Parte (a) de V_river (D-034): soma, sobre as pontas soltas, das células que faltam para cada uma encostar
        /// num lago ou na borda (distância em vizinhança de 4 até a foz mais próxima, menos 1). Mínimo 1 por ponta.
        /// </summary>
        public int RiverEndpointGap { get; internal set; }
        /// <summary>Componentes de rio em anel ou com bifurcação (sem contar os que têm bloco 2×2) (D-033).</summary>
        public int RiverNotLine { get; internal set; }
        public int RiverBlocks2x2 { get; internal set; }

        // ---- Normalizadas (cada uma em [0, 1]) ----
        public double NConn { get; internal set; }
        public double NRiver { get; internal set; }
        public double NMountain { get; internal set; }
        public double NPresence { get; internal set; }
        public double NRoad { get; internal set; }

        /// <summary>
        /// Σ violações normalizadas (pesos iguais), ≥ 0 e sem teto (D-036). Fitness da população infactível = −ViolationSum.
        /// Se o WFC falhou, +∞: o mapa fica atrás de qualquer outro (D-014, ajustada pela D-036).
        /// </summary>
        public double ViolationSum => WfcFailed ? double.PositiveInfinity : NConn + NRiver + NMountain + NPresence + NRoad;

        /// <summary>Factível ⇔ todas as violações brutas são zero.</summary>
        public bool Feasible => !WfcFailed && VConn == 0 && VRiver == 0 && VMountain == 0 && VPresence == 0 && VRoad == 0;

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
        /// <summary>Células do percurso fora da estrada e estradas órfãs (D-045).</summary>
        public List<GridPoint> RoadCells { get; } = new List<GridPoint>();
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
        private readonly bool[] _inBlock;
        private readonly int[] _outletDist;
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
            _inBlock = new bool[_n];
            _outletDist = new int[_n];
            Presence = PresenceRequirement.Default(width - 2);
            _astar = new AStar(width, height, _nb);
        }

        public ViolationNormalization Normalization { get; set; } = ViolationNormalization.Identity;

        /// <summary>Exigência de presença (D-031). Padrão: rio ≥ metade da largura interna (supõe borda de 1), montanha ≥ 8.</summary>
        public PresenceRequirement Presence { get; set; }

        public int Width => _w;
        public int Height => _h;

        /// <summary>
        /// Avalia um mapa. tiles = null quando o WFC falhou (V_wfc = 1): os valores brutos ficam em −1, os
        /// normalizados em 1 e a soma em +∞ (D-014, ajustada pela D-036).
        /// </summary>
        public MapEvaluation Evaluate(int[]? tiles, GridPoint spawn, GridPoint goal)
        {
            var e = new MapEvaluation { AnchorDistance = spawn.ManhattanTo(goal) };
            if (tiles == null)
            {
                e.WfcFailed = true;
                e.VConn = e.VRiver = e.VMountain = e.VPresence = -1;
                e.NConn = e.NRiver = e.NMountain = e.NPresence = 1;
                if (Presence.Road) { e.VRoad = -1; e.NRoad = 1; }
                return e;
            }
            if (tiles.Length != _n) throw new ArgumentException("Grade com tamanho diferente do avaliador.", nameof(tiles));

            int s = spawn.Y * _w + spawn.X, g = goal.Y * _w + goal.X;
            Connectivity(tiles, s, g, e);
            ConnViolation(tiles, s, g, e);
            Rivers(tiles, e);
            Mountains(tiles, e);
            // Presença medida pelo maior rio em linha (D-033); factível exige V_river = 0, então nesse caso
            // o maior rio em linha é também um rio válido de foz a foz.
            e.VPresence = System.Math.Max(0, Presence.RiverMinLength - e.LongestRiverLine)
                        + System.Math.Max(0, Presence.MountainMinSize - e.LargestMountain);

            e.NConn = Normalize(e.VConn, Normalization.Conn, Normalization.Cap);
            e.NPresence = Normalize(e.VPresence, Normalization.Presence, Normalization.Cap);
            e.NRiver = Normalize(e.VRiver, Normalization.River, Normalization.Cap);
            e.NMountain = Normalize(e.VMountain, Normalization.Mountain, Normalization.Cap);
            if (Presence.Road)
            {
                Roads(tiles, s, g, e);
                e.NRoad = Normalize(e.VRoad, Normalization.Road, Normalization.Cap);
            }

            if (e.HasPath) QualityScores(tiles, e);
            return e;
        }

        private static double Normalize(int raw, double divisor, bool cap)
        {
            if (raw <= 0) return 0;
            double d = divisor > 0 ? divisor : 1;
            return cap ? System.Math.Min(1.0, raw / d) : raw / d;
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

            var path = _astar.FindPath(tiles, nav, s, g, _roles.MoveCost);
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

        // ------------------------------------------------------------------ estrada (D-045)

        /// <summary>
        /// V_road = (a) menor número de células fora da estrada num percurso spawn→objetivo + (b) células de estrada
        /// em componentes (vizinhança de 4) que não tocam esse percurso. Ver MapEvaluation.RoadOffRoute.
        /// Usa _dist/_parent/_deque (já livres depois de V_conn).
        /// </summary>
        private void Roads(int[] tiles, int s, int g, MapEvaluation e)
        {
            bool[] nav = _roles.Navigable, border = _roles.IsBorder, road = _roles.IsRoad;
            bool onlyNavigable = e.HasPath;
            for (int c = 0; c < _n; c++)
            {
                _dist[c] = int.MaxValue;
                _parent[c] = -1;
            }
            int cap = _deque.Length, head = _n, tail = _n;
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
                    if (nb < 0) continue;
                    int t = tiles[nb];
                    if (border[t] || (onlyNavigable && !nav[t])) continue;
                    int w = nb == g || road[t] ? 0 : 1;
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
                throw new InvalidOperationException("Objetivo inalcançável no cálculo de V_road.");
            e.RoadOffRoute = _dist[g];

            // Componentes de estrada que tocam o percurso: marcados por BFS a partir das células de estrada dele.
            int stamp = NextStamp();
            int qh = 0, qt = 0;
            for (int c = g; c >= 0; c = _parent[c])
            {
                if (road[tiles[c]])
                {
                    if (_mark[c] != stamp) { _mark[c] = stamp; _queue[qt++] = c; }
                }
                else if (c != s && c != g) e.RoadCells.Add(P(c));
            }
            while (qh < qt)
            {
                int c = _queue[qh++];
                for (int d = 0; d < 4; d++)
                {
                    int nb = _nb[c * 4 + d];
                    if (nb < 0 || _mark[nb] == stamp || !road[tiles[nb]]) continue;
                    _mark[nb] = stamp;
                    _queue[qt++] = nb;
                }
            }
            int orphans = 0;
            for (int c = 0; c < _n; c++)
                if (road[tiles[c]] && _mark[c] != stamp) { orphans++; e.RoadCells.Add(P(c)); }
            e.RoadOrphans = orphans;
            e.VRoad = e.RoadOffRoute + (Presence.RoadOrphans ? orphans : 0);
        }

        // ------------------------------------------------------------------ rios

        /// <summary>
        /// V_river (D-011, estendida pelas D-033 e D-034) = (a) para cada extremidade que não encosta em lake nem
        /// border, as células que faltam para encostar (distância até a foz mais próxima − 1; D-034)
        /// + (b) componentes que não têm forma de linha (anel ou bifurcação), exceto os já cobrados em (c)
        /// + (c) blocos 2×2 só de river. Vizinhança de 4.
        /// Extremidade = célula river com no máximo 1 vizinha river (célula isolada = 1 extremidade).
        /// Linha = componente sem célula com 3+ vizinhas river e com ao menos uma extremidade (sem anel).
        /// Comprimento de um rio (presença) = células do componente que não encostam em border nem lake.
        /// </summary>
        private void Rivers(int[] tiles, MapEvaluation e)
        {
            bool[] river = _roles.IsRiver, lake = _roles.IsLake, border = _roles.IsBorder;
            int stamp = NextStamp();
            Array.Clear(_flag, 0, _n); // células já reportadas
            Array.Clear(_inBlock, 0, _n);
            int badEnds = 0, gap = 0, notLine = 0, blocks = 0, longestValid = 0, longestLine = 0;
            OutletDistances(tiles);

            // (c) blocos 2×2 primeiro, para saber quais componentes contêm bloco.
            for (int y = 0; y + 1 < _h; y++)
            for (int x = 0; x + 1 < _w; x++)
            {
                int c = y * _w + x;
                if (river[tiles[c]] && river[tiles[c + 1]] && river[tiles[c + _w]] && river[tiles[c + _w + 1]])
                {
                    blocks++;
                    foreach (int b in new[] { c, c + 1, c + _w, c + _w + 1 })
                    {
                        _inBlock[b] = true;
                        Report(b, e.RiverCells);
                    }
                }
            }

            for (int start = 0; start < _n; start++)
            {
                if (!river[tiles[start]] || _mark[start] == stamp) continue;

                int head = 0, tail = 0;
                _mark[start] = stamp;
                _queue[tail++] = start;
                int endpoints = 0, componentBadEnds = 0, length = 0;
                bool hasBlock = false, branches = false;
                while (head < tail)
                {
                    int c = _queue[head++];
                    if (_inBlock[c]) hasBlock = true;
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
                    if (!outlet) length++;             // corpo do rio: longe de borda e lago
                    if (riverNeighbors >= 3) branches = true;
                    if (riverNeighbors <= 1)
                    {
                        endpoints++;
                        if (!outlet)
                        {
                            componentBadEnds++;
                            gap += System.Math.Max(1, _outletDist[c] - 1);
                            Report(c, e.RiverCells);
                        }
                    }
                }
                badEnds += componentBadEnds;

                bool isLine = !branches && endpoints > 0 && !hasBlock;
                if (!isLine && !hasBlock)
                {
                    notLine++;
                    for (int i = 0; i < tail; i++) Report(_queue[i], e.RiverCells);
                }

                if (isLine)
                {
                    if (length > longestLine) longestLine = length;
                    if (componentBadEnds == 0 && length > longestValid) longestValid = length;
                }
            }

            e.LongestValidRiver = longestValid;
            e.LongestRiverLine = longestLine;
            e.RiverBadEndpoints = badEnds;
            e.RiverEndpointGap = gap;
            e.RiverNotLine = notLine;
            e.RiverBlocks2x2 = blocks;
            e.VRiver = gap + notLine + blocks;
        }

        /// <summary>BFS de múltiplas fontes: distância (vizinhança de 4, por qualquer célula) até o lake ou border mais próximo.</summary>
        private void OutletDistances(int[] tiles)
        {
            bool[] lake = _roles.IsLake, border = _roles.IsBorder;
            int head = 0, tail = 0;
            for (int c = 0; c < _n; c++)
            {
                if (lake[tiles[c]] || border[tiles[c]])
                {
                    _outletDist[c] = 0;
                    _queue[tail++] = c;
                }
                else
                {
                    _outletDist[c] = int.MaxValue;
                }
            }
            while (head < tail)
            {
                int c = _queue[head++];
                int nd = _outletDist[c] + 1;
                for (int d = 0; d < 4; d++)
                {
                    int nb = _nb[c * 4 + d];
                    if (nb < 0 || _outletDist[nb] <= nd) continue;
                    _outletDist[nb] = nd;
                    _queue[tail++] = nb;
                }
            }
            // Grade sem lago nem borda (só em testes): toda ponta custa 1.
            for (int c = 0; c < _n; c++) if (_outletDist[c] == int.MaxValue) _outletDist[c] = 2;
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
            int small = 0, largest = 0;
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
                if (tail > largest) largest = tail;
                if (tail < minSize)
                {
                    small++;
                    for (int i = 0; i < tail; i++) e.MountainCells.Add(P(_queue[i]));
                }
            }
            e.VMountain = small;
            e.LargestMountain = largest;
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
