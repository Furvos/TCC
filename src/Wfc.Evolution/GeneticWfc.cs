using System;
using System.Collections.Generic;
using System.Linq;
using Wfc.Core.Layout;
using Wfc.Core.Random;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;
using Wfc.Evaluation;

namespace Wfc.Evolution
{
    /// <summary>
    /// Parâmetros do Genetic-WFC. Padrões de Bailly &amp; Levieux (2022), exceto os que o artigo não publica
    /// (tamanho do torneio e fator de boost), registrados em DECISIONS.
    /// </summary>
    public sealed class GaParameters
    {
        public int PopMin { get; set; } = 50;
        public int PopMax { get; set; } = 60;
        public double CrossoverProbability { get; set; } = 0.75;
        public double MutationProbability { get; set; } = 0.04;
        public int TournamentSize { get; set; } = 2;
        public double BoostFactor { get; set; } = 1000;
        public WfcOptions Wfc { get; set; } = new WfcOptions();
    }

    /// <summary>Indivíduo: cromossomo (um módulo a impulsionar por célula), mapa gerado e avaliação.</summary>
    public sealed class Individual
    {
        internal Individual(int[] genes, int[]? tiles, MapEvaluation evaluation, double fitness, long birth)
        {
            Genes = genes;
            Tiles = tiles;
            Evaluation = evaluation;
            Fitness = fitness;
            Birth = birth;
        }

        /// <summary>Já re-encodado: igual ao mapa gerado quando o WFC teve sucesso.</summary>
        public int[] Genes { get; }
        public int[]? Tiles { get; }
        public MapEvaluation Evaluation { get; }
        /// <summary>Maior é melhor.</summary>
        public double Fitness { get; }
        /// <summary>Número da geração de WFC que criou este indivíduo (1 = a primeira).</summary>
        public long Birth { get; }
    }

    /// <summary>Operadores genéticos sobre cromossomos de grade (W×H genes).</summary>
    public static class GeneticOperators
    {
        /// <summary>
        /// Crossover 2D de um ponto: sorteia corte horizontal ou vertical (50% cada) e a posição do corte;
        /// o filho recebe a parte "antes do corte" do primeiro pai e o resto do segundo.
        /// </summary>
        public static int[] Crossover2D(int[] first, int[] second, int width, int height, ref Pcg32 rng)
        {
            var child = new int[first.Length];
            bool horizontal = rng.NextInt(2) == 0;
            if (horizontal)
            {
                int cut = 1 + rng.NextInt(height - 1); // linhas [0, cut) do primeiro
                for (int y = 0; y < height; y++)
                    Array.Copy(y < cut ? first : second, y * width, child, y * width, width);
            }
            else
            {
                int cut = 1 + rng.NextInt(width - 1); // colunas [0, cut) do primeiro
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int c = y * width + x;
                    child[c] = x < cut ? first[c] : second[c];
                }
            }
            return child;
        }

        /// <summary>Mutação uniforme: cada gene livre vira um módulo sorteado, com probabilidade p.</summary>
        public static void Mutate(int[] genes, double p, int[] alphabet, int[] fixedTiles, ref Pcg32 rng)
        {
            for (int c = 0; c < genes.Length; c++)
            {
                if (fixedTiles[c] >= 0) continue;
                if (rng.NextDouble() < p) genes[c] = alphabet[rng.NextInt(alphabet.Length)];
            }
        }

        public static int[] RandomGenes(int[] alphabet, int[] fixedTiles, ref Pcg32 rng)
        {
            var g = new int[fixedTiles.Length];
            for (int c = 0; c < g.Length; c++)
                g[c] = fixedTiles[c] >= 0 ? fixedTiles[c] : alphabet[rng.NextInt(alphabet.Length)];
            return g;
        }
    }

    /// <summary>
    /// Genetic-WFC com uma população (Algoritmo 1 de Bailly &amp; Levieux, 2022): por época, torneio escolhe PopMin
    /// pais; pares sequenciais geram PopMin filhos (crossover com p_cross, senão cópia do primeiro pai; depois
    /// mutação); cada filho é gerado pelo WFC com boost, avaliado e re-encodado; entram também os
    /// PopMax − PopMin melhores da população anterior (reinserção elitista).
    /// A seed do WFC é a mesma para todos os indivíduos (mapeamento genótipo → fenótipo determinístico).
    /// É a base reutilizada pelo FI-2Pop (Fase 5); a função de fitness é injetada.
    /// </summary>
    public sealed class GeneticWfc
    {
        private readonly Tileset _tileset;
        private readonly MapLayout _layout;
        private readonly WfcSolver _solver;
        private readonly MapEvaluator _evaluator;
        private readonly Func<MapEvaluation, double> _fitness;
        private readonly int[] _alphabet;
        private Pcg32 _rng;

        public GeneticWfc(Tileset tileset, TileRoles roles, MapLayout layout, ulong wfcSeed, ulong gaSeed,
                          GaParameters parameters, Func<MapEvaluation, double> fitness, ViolationNormalization? normalization = null,
                          PresenceRequirement? presence = null)
        {
            _tileset = tileset;
            _layout = layout;
            Parameters = parameters;
            WfcSeed = wfcSeed;
            _fitness = fitness;
            _solver = new WfcSolver(tileset, layout.Width, layout.Height);
            _evaluator = new MapEvaluator(roles, layout.Width, layout.Height);
            if (normalization != null) _evaluator.Normalization = normalization;
            if (presence != null) _evaluator.Presence = presence;
            _alphabet = Enumerable.Range(0, tileset.Count).Where(t => tileset[t].Weight > 0).ToArray();
            _rng = new Pcg32(gaSeed, SeedStreams.Genetic);
            if (parameters.PopMin < 2 || parameters.PopMax < parameters.PopMin)
                throw new ArgumentException("Requer 2 ≤ PopMin ≤ PopMax.");
        }

        public GaParameters Parameters { get; }
        public ulong WfcSeed { get; }
        public List<Individual> Population { get; private set; } = new List<Individual>();
        public int Epoch { get; private set; }
        /// <summary>Gerações de WFC consumidas (a unidade do orçamento).</summary>
        public long Generations { get; private set; }
        /// <summary>Primeiro indivíduo factível encontrado (custo computacional, D-026), ou null.</summary>
        public Individual? FirstFeasible { get; private set; }
        /// <summary>
        /// Guarda a população ordenada por fitness (estável: em empate, quem chegou antes), como o Truncate do FI-2Pop.
        /// Com isso o GA1 sorteia os mesmos pais que o G3 e os dois são idênticos até o primeiro factível.
        /// </summary>
        public bool SortPopulation { get; set; }
        /// <summary>Contadores do WFC somados em todas as gerações (contradições, backtracks, recomeços, falhas).</summary>
        public long Contradictions, Backtracks, Restarts, WfcFailures;

        private List<Individual> Ord(List<Individual> xs) => SortPopulation
            ? xs.Select((x, i) => (x, i)).OrderByDescending(t => t.x.Fitness).ThenBy(t => t.i).Select(t => t.x).ToList()
            : xs;

        public Individual Best => Population.OrderByDescending(i => i.Fitness).First();

        /// <summary>Gera o mapa de um cromossomo, avalia e re-encoda. Conta uma geração de WFC.</summary>
        public Individual Express(int[] genes)
        {
            var weights = new BoostedWeights(_tileset, genes, Parameters.BoostFactor);
            var r = _solver.Run(WfcSeed, _layout.FixedTiles, weights, Parameters.Wfc);
            Generations++;
            Contradictions += r.Contradictions; Backtracks += r.Backtracks; Restarts += r.Restarts; if (r.Tiles == null) WfcFailures++;
            var e = _evaluator.Evaluate(r.Tiles, _layout.Spawn, _layout.Goal);
            int[] reencoded = r.Tiles != null ? (int[])r.Tiles.Clone() : genes;
            var ind = new Individual(reencoded, r.Tiles, e, _fitness(e), Generations);
            if (e.Feasible && FirstFeasible == null) FirstFeasible = ind;
            return ind;
        }

        /// <summary>População inicial: PopMax cromossomos aleatórios.</summary>
        public void Initialize()
        {
            Population = new List<Individual>(Parameters.PopMax);
            for (int i = 0; i < Parameters.PopMax; i++)
                Population.Add(Express(GeneticOperators.RandomGenes(_alphabet, _layout.FixedTiles, ref _rng)));
            Population = Ord(Population);
            Epoch = 0;
        }

        /// <summary>Uma época do Algoritmo 1.</summary>
        public void Step()
        {
            var p = Parameters;
            var parents = new List<Individual>(p.PopMin);
            for (int i = 0; i < p.PopMin; i++) parents.Add(Tournament(Population, p.TournamentSize, ref _rng));

            var next = new List<Individual>(p.PopMax);
            for (int i = 0; i < parents.Count; i++)
            {
                int j = i % 2 == 0 ? i + 1 : i - 1; // pares (0,1), (2,3)…
                if (j >= parents.Count) continue;
                int[] child = _rng.NextDouble() < p.CrossoverProbability
                    ? GeneticOperators.Crossover2D(parents[i].Genes, parents[j].Genes, _layout.Width, _layout.Height, ref _rng)
                    : (int[])parents[i].Genes.Clone();
                GeneticOperators.Mutate(child, p.MutationProbability, _alphabet, _layout.FixedTiles, ref _rng);
                next.Add(Express(child));
            }

            next.AddRange(Population.OrderByDescending(x => x.Fitness).Take(p.PopMax - p.PopMin));
            Population = Ord(next);
            Epoch++;
        }

        /// <summary>Torneio: k sorteados com reposição; vence o de maior fitness (empate: o primeiro sorteado).</summary>
        public static Individual Tournament(IReadOnlyList<Individual> pop, int k, ref Pcg32 rng)
        {
            Individual best = pop[rng.NextInt(pop.Count)];
            for (int i = 1; i < k; i++)
            {
                var c = pop[rng.NextInt(pop.Count)];
                if (c.Fitness > best.Fitness) best = c;
            }
            return best;
        }
    }
}
