using System.Collections.Generic;

namespace Wfc.Evaluation
{
    /// <summary>
    /// A* em grade de vizinhança de 4, custo 1 por passo, heurística de Manhattan (admissível e consistente).
    /// Desempate determinístico: menor f, depois menor h, depois ordem de inserção.
    /// </summary>
    internal sealed class AStar
    {
        private readonly int _w;
        private readonly int[] _nb;
        private readonly int[] _g;
        private readonly int[] _parent;
        private readonly int[] _closedStamp;
        private readonly int[] _openStamp;
        private int _stamp;

        // Heap binário de (f, h, seq, célula).
        private long[] _heapKey;
        private int[] _heapCell;
        private int _heapSize;

        public AStar(int width, int height, int[] neighbors)
        {
            _w = width;
            int n = width * height;
            _nb = neighbors;
            _g = new int[n];
            _parent = new int[n];
            _closedStamp = new int[n];
            _openStamp = new int[n];
            _heapKey = new long[n * 4 + 4];
            _heapCell = new int[n * 4 + 4];
        }

        /// <summary>
        /// Caminho de menor custo, do início ao fim (inclusive), ou null se não há caminho.
        /// moveCost[módulo] = custo de entrar numa célula com esse módulo (≥ 1); null = custo 1 em tudo.
        /// A heurística Manhattan continua admissível porque todo custo é ≥ 1.
        /// </summary>
        public List<int>? FindPath(int[] tiles, bool[] navigable, int start, int goal, int[]? moveCost = null)
        {
            if (++_stamp == int.MaxValue)
            {
                System.Array.Clear(_closedStamp, 0, _closedStamp.Length);
                System.Array.Clear(_openStamp, 0, _openStamp.Length);
                _stamp = 1;
            }
            int stamp = _stamp;
            _heapSize = 0;
            int gx = goal % _w, gy = goal / _w;
            int seq = 0;

            _g[start] = 0;
            _parent[start] = -1;
            _openStamp[start] = stamp;
            Push(Key(H(start, gx, gy), H(start, gx, gy), seq++), start);

            while (_heapSize > 0)
            {
                int c = Pop();
                if (_closedStamp[c] == stamp) continue;
                _closedStamp[c] = stamp;
                if (c == goal) return Build(goal);

                for (int d = 0; d < 4; d++)
                {
                    int nb = _nb[c * 4 + d];
                    if (nb < 0 || !navigable[tiles[nb]] || _closedStamp[nb] == stamp) continue;
                    int gc = _g[c] + (moveCost == null ? 1 : moveCost[tiles[nb]]);
                    if (_openStamp[nb] == stamp && _g[nb] <= gc) continue;
                    _openStamp[nb] = stamp;
                    _g[nb] = gc;
                    _parent[nb] = c;
                    int h = H(nb, gx, gy);
                    Push(Key(gc + h, h, seq++), nb);
                }
            }
            return null;
        }

        private int H(int c, int gx, int gy)
        {
            int x = c % _w, y = c / _w;
            return System.Math.Abs(x - gx) + System.Math.Abs(y - gy);
        }

        // f e h cabem em 20 bits cada (grades até ~500×500); seq em 23 bits.
        private static long Key(int f, int h, int seq) => ((long)f << 43) | ((long)h << 23) | (uint)(seq & 0x7FFFFF);

        private List<int> Build(int goal)
        {
            var path = new List<int>();
            for (int c = goal; c >= 0; c = _parent[c]) path.Add(c);
            path.Reverse();
            return path;
        }

        private void Push(long key, int cell)
        {
            if (_heapSize == _heapKey.Length)
            {
                System.Array.Resize(ref _heapKey, _heapKey.Length * 2);
                System.Array.Resize(ref _heapCell, _heapCell.Length * 2);
            }
            int i = _heapSize++;
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (_heapKey[p] <= key) break;
                _heapKey[i] = _heapKey[p];
                _heapCell[i] = _heapCell[p];
                i = p;
            }
            _heapKey[i] = key;
            _heapCell[i] = cell;
        }

        private int Pop()
        {
            int top = _heapCell[0];
            long key = _heapKey[--_heapSize];
            int cell = _heapCell[_heapSize];
            int i = 0;
            while (true)
            {
                int l = 2 * i + 1;
                if (l >= _heapSize) break;
                int r = l + 1;
                int m = r < _heapSize && _heapKey[r] < _heapKey[l] ? r : l;
                if (_heapKey[m] >= key) break;
                _heapKey[i] = _heapKey[m];
                _heapCell[i] = _heapCell[m];
                i = m;
            }
            _heapKey[i] = key;
            _heapCell[i] = cell;
            return top;
        }
    }
}
