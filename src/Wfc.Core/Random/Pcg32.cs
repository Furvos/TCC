namespace Wfc.Core.Random
{
    /// <summary>
    /// PCG32 (O'Neill, 2014): gerador pseudoaleatório determinístico e portável.
    /// Usa só aritmética inteira, então a mesma seed produz a mesma sequência em qualquer plataforma.
    /// Implementação idêntica a pcg32_srandom_r / pcg32_random_r da referência em C.
    /// </summary>
    public struct Pcg32
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private ulong _inc;

        public Pcg32(ulong seed, ulong stream)
        {
            _state = 0UL;
            _inc = (stream << 1) | 1UL;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        public uint NextUInt()
        {
            ulong old = _state;
            _state = unchecked(old * Multiplier + _inc);
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorShifted >> rot) | (xorShifted << ((-rot) & 31));
        }

        /// <summary>Inteiro uniforme em [0, bound), sem viés (rejeição).</summary>
        public int NextInt(int bound)
        {
            if (bound <= 0) throw new System.ArgumentOutOfRangeException(nameof(bound));
            uint b = (uint)bound;
            uint threshold = unchecked((uint)(-(int)b)) % b;
            while (true)
            {
                uint r = NextUInt();
                if (r >= threshold) return (int)(r % b);
            }
        }

        /// <summary>Double uniforme em [0, 1) com 53 bits de precisão.</summary>
        public double NextDouble()
        {
            ulong a = NextUInt() >> 5; // 27 bits
            ulong b = NextUInt() >> 6; // 26 bits
            return ((a << 26) | b) * (1.0 / 9007199254740992.0);
        }
    }

    /// <summary>
    /// Identificadores de fluxo (stream) do PCG32. Cada uso da seed-base tem o seu fluxo,
    /// para que as âncoras e o WFC não consumam a mesma sequência.
    /// </summary>
    public static class SeedStreams
    {
        public const ulong Anchors = 0xA11C0125UL;
        public const ulong Wfc = 0x5746C0DEUL;
        public const ulong Genetic = 0x6E6E7E71UL;
    }
}
