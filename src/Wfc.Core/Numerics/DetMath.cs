using System;

namespace Wfc.Core.Numerics
{
    /// <summary>
    /// Funções matemáticas determinísticas, feitas só com + − × ÷ em IEEE 754.
    /// System.Math.Log depende da libm da plataforma e pode diferir no último bit entre sistemas,
    /// o que mudaria desempates de entropia e quebraria "mesma seed → mesmo mapa".
    /// </summary>
    public static class DetMath
    {
        private const double Ln2 = 0.693147180559945309417232121458;
        private const double Sqrt2 = 1.41421356237309504880168872421;

        /// <summary>Logaritmo natural para x &gt; 0 finito e normal. Erro relativo ~1e-15.</summary>
        public static double Log(double x)
        {
            if (!(x > 0.0) || double.IsInfinity(x)) throw new ArgumentOutOfRangeException(nameof(x));

            long bits = BitConverter.DoubleToInt64Bits(x);
            int exponent = (int)((bits >> 52) & 0x7FF);
            if (exponent == 0) throw new ArgumentOutOfRangeException(nameof(x), "Subnormal não suportado.");
            exponent -= 1023;

            // Mantissa em [1, 2).
            double m = BitConverter.Int64BitsToDouble((bits & 0x000FFFFFFFFFFFFFL) | 0x3FF0000000000000L);
            if (m > Sqrt2)
            {
                m *= 0.5;
                exponent += 1;
            }

            // log(m) = 2·atanh(s), s = (m − 1)/(m + 1), |s| ≤ 0,1716.
            double s = (m - 1.0) / (m + 1.0);
            double z = s * s;
            double series = 1.0 / 21.0;
            series = series * z + 1.0 / 19.0;
            series = series * z + 1.0 / 17.0;
            series = series * z + 1.0 / 15.0;
            series = series * z + 1.0 / 13.0;
            series = series * z + 1.0 / 11.0;
            series = series * z + 1.0 / 9.0;
            series = series * z + 1.0 / 7.0;
            series = series * z + 1.0 / 5.0;
            series = series * z + 1.0 / 3.0;
            series = series * z + 1.0;

            return exponent * Ln2 + 2.0 * s * series;
        }
    }
}
