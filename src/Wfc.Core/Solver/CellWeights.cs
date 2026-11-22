using System;
using Wfc.Core.Numerics;
using Wfc.Core.Tiles;

namespace Wfc.Core.Solver
{
    /// <summary>
    /// Hook de peso por célula. O solver usa estes pesos só para escolher a célula (entropia)
    /// e o módulo a colapsar, sempre entre os módulos que ainda estão no domínio da célula.
    /// Por construção, um módulo removido pela propagação nunca volta por causa do peso.
    /// </summary>
    public abstract class CellWeights
    {
        /// <summary>Peso do módulo na célula. Deve ser ≥ 0 e finito.</summary>
        public abstract double Weight(int cell, int tile);

        /// <summary>w·ln(w) para o cálculo da entropia; 0 quando w = 0. Pode ser sobrescrito com cache.</summary>
        public virtual double WeightLogWeight(int cell, int tile)
        {
            double w = Weight(cell, tile);
            return w > 0 ? w * DetMath.Log(w) : 0.0;
        }
    }

    /// <summary>Pesos-base do tileset, iguais em todas as células (WFC tradicional, G1 e G2).</summary>
    public sealed class BaseWeights : CellWeights
    {
        private readonly double[] _w;
        private readonly double[] _wlw;

        public BaseWeights(Tileset tileset)
        {
            _w = new double[tileset.Count];
            _wlw = new double[tileset.Count];
            for (int t = 0; t < tileset.Count; t++)
            {
                _w[t] = tileset[t].Weight;
                _wlw[t] = _w[t] > 0 ? _w[t] * DetMath.Log(_w[t]) : 0.0;
            }
        }

        public override double Weight(int cell, int tile) => _w[tile];
        public override double WeightLogWeight(int cell, int tile) => _wlw[tile];
    }

    /// <summary>
    /// Pesos com boost por célula (cromossomo de Bailly &amp; Levieux, 2022): na célula c,
    /// o peso do módulo boostedTile[c] é multiplicado por um fator fixo. boostedTile[c] &lt; 0 = sem boost.
    /// Módulos com peso-base 0 continuam com peso 0.
    /// </summary>
    public sealed class BoostedWeights : CellWeights
    {
        private readonly double[] _w;
        private readonly double[] _wlw;
        private readonly double[] _wBoost;
        private readonly double[] _wlwBoost;
        private readonly int[] _boostedTile;

        public BoostedWeights(Tileset tileset, int[] boostedTile, double factor)
        {
            if (boostedTile == null) throw new ArgumentNullException(nameof(boostedTile));
            if (!(factor > 0) || double.IsInfinity(factor)) throw new ArgumentOutOfRangeException(nameof(factor));
            int n = tileset.Count;
            _w = new double[n];
            _wlw = new double[n];
            _wBoost = new double[n];
            _wlwBoost = new double[n];
            for (int t = 0; t < n; t++)
            {
                double w = tileset[t].Weight;
                _w[t] = w;
                _wlw[t] = w > 0 ? w * DetMath.Log(w) : 0.0;
                double wb = w * factor;
                _wBoost[t] = wb;
                _wlwBoost[t] = wb > 0 ? wb * DetMath.Log(wb) : 0.0;
            }
            _boostedTile = boostedTile;
            Factor = factor;
        }

        public double Factor { get; }

        public override double Weight(int cell, int tile) =>
            _boostedTile[cell] == tile ? _wBoost[tile] : _w[tile];

        public override double WeightLogWeight(int cell, int tile) =>
            _boostedTile[cell] == tile ? _wlwBoost[tile] : _wlw[tile];
    }
}
