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
    /// <summary>Opções do FI-2Pop além dos parâmetros do GA.</summary>
    public sealed class Fi2PopOptions
    {
        /// <summary>
        /// Desempate na população infactível: soma à fitness ε × (qualidade parcial), quando há caminho.
        /// 0 = sem desempate (fitness = −soma das violações normalizadas).
        /// </summary>
        public double InfeasibleQualityTieBreak { get; set; }

        /// <summary>
        /// Probabilidade de mutação por gene na população factível (variante em teste). Null = a mesma do GA (p_mut).
        /// </summary>
        public double? FeasibleMutationProbability { get; set; }
    }

    /// <summary>Estatísticas de uma época (dinâmica populacional, Fase 5).</summary>
    public sealed class Fi2PopEpochLog
    {
        public int Epoch;
        public long Generations;
        public int FeasibleSize, InfeasibleSize;
        public double FeasibleBest = double.NaN, FeasibleMean = double.NaN;
        public double InfeasibleBest = double.NaN, InfeasibleMean = double.NaN;
        /// <summary>Filhos de pais factíveis que nasceram infactíveis.</summary>
        public int MigrationsFeasibleToInfeasible;
        /// <summary>Filhos de pais infactíveis que nasceram factíveis.</summary>
        public int MigrationsInfeasibleToFeasible;
        public int ChildrenFromFeasible, ChildrenFromInfeasible;
    }

    /// <summary>
    /// FI-2Pop-WFC (G3). Duas populações (Kimbrough et al., 2008) sobre o Genetic-WFC (Bailly &amp; Levieux, 2022):
    /// a factível maximiza a qualidade (SPEC 4) e a infactível minimiza a soma das violações normalizadas (SPEC 3).
    /// Por época, PopMin filhos no total, divididos ao meio quando as duas populações existem (senão, todos da não
    /// vazia). Seleção e reprodução acontecem dentro de cada população; cada filho é gerado pelo WFC, avaliado,
    /// re-encodado e roteado pela factibilidade. Cada população nova = filhos que chegaram + (PopMax − PopMin)
    /// melhores dela mesma, limitada a PopMax (D-039). Mesma seed do WFC para todos os indivíduos.
    /// </summary>
    public sealed class Fi2PopWfc
    {
        private readonly Tileset _tileset;
        private readonly MapLayout _layout;
        private readonly WfcSolver _solver;
        private readonly MapEvaluator _evaluator;
        private readonly int[] _alphabet;
        private readonly Fi2PopOptions _options;
        private Pcg32 _rng;

        public Fi2PopWfc(Tileset tileset, TileRoles roles, MapLayout layout, ulong wfcSeed, ulong gaSeed,
                         GaParameters parameters, ViolationNormalization normalization, PresenceRequirement? presence = null,
                         Fi2PopOptions? options = null)
        {
            if (parameters.PopMin < 2 || parameters.PopMax < parameters.PopMin) throw new ArgumentException("Requer 2 ≤ PopMin ≤ PopMax.");
            _tileset = tileset;
            _layout = layout;
            Parameters = parameters;
            WfcSeed = wfcSeed;
            _options = options ?? new Fi2PopOptions();
            _solver = new WfcSolver(tileset, layout.Width, layout.Height);
            _evaluator = new MapEvaluator(roles, layout.Width, layout.Height) { Normalization = normalization };
            if (presence != null) _evaluator.Presence = presence;
            _alphabet = Enumerable.Range(0, tileset.Count).Where(t => tileset[t].Weight > 0).ToArray();
            _rng = new Pcg32(gaSeed, SeedStreams.Genetic);
        }

        public GaParameters Parameters { get; }
        public ulong WfcSeed { get; }
        public List<Individual> Feasible { get; private set; } = new List<Individual>();
        public List<Individual> Infeasible { get; private set; } = new List<Individual>();
        public int Epoch { get; private set; }
        public long Generations { get; private set; }
        public Individual? FirstFeasible { get; private set; }
        /// <summary>Mapas factíveis gerados ao longo da execução (contando repetições).</summary>
        public long FeasibleGenerated { get; private set; }
        public List<Fi2PopEpochLog> Log { get; } = new List<Fi2PopEpochLog>();

        /// <summary>Melhor resultado: melhor factível por qualidade; sem factível, menor soma de violações (mesmo critério do G2).</summary>
        public Individual Best => Feasible.Count > 0
            ? Feasible.OrderByDescending(i => i.Fitness).First()
            : Infeasible.OrderByDescending(i => i.Fitness).First();

        /// <summary>Fitness de um mapa conforme a população para onde vai.</summary>
        public double FitnessOf(MapEvaluation e)
        {
            if (e.Feasible) return e.Quality;
            if (e.WfcFailed) return double.NegativeInfinity;
            double f = -e.ViolationSum;
            if (_options.InfeasibleQualityTieBreak > 0 && e.HasPath)
                f += _options.InfeasibleQualityTieBreak * (e.QSinuosity + e.QReach + e.QVariety) / 3.0;
            return f;
        }

        public Individual Express(int[] genes)
        {
            var weights = new BoostedWeights(_tileset, genes, Parameters.BoostFactor);
            var r = _solver.Run(WfcSeed, _layout.FixedTiles, weights, Parameters.Wfc);
            Generations++;
            var e = _evaluator.Evaluate(r.Tiles, _layout.Spawn, _layout.Goal);
            int[] reencoded = r.Tiles != null ? (int[])r.Tiles.Clone() : genes;
            var ind = new Individual(reencoded, r.Tiles, e, FitnessOf(e), Generations);
            if (e.Feasible)
            {
                FeasibleGenerated++;
                if (FirstFeasible == null) FirstFeasible = ind;
            }
            return ind;
        }

        /// <summary>PopMax cromossomos aleatórios, roteados pela factibilidade.</summary>
        public void Initialize()
        {
            var all = new List<Individual>(Parameters.PopMax);
            for (int i = 0; i < Parameters.PopMax; i++)
                all.Add(Express(GeneticOperators.RandomGenes(_alphabet, _layout.FixedTiles, ref _rng)));
            Feasible = Truncate(all.Where(x => x.Evaluation.Feasible));
            Infeasible = Truncate(all.Where(x => !x.Evaluation.Feasible));
            Epoch = 0;
            Log.Add(Snapshot(0, 0, 0, 0));
        }

        public void Step()
        {
            var p = Parameters;
            int total = p.PopMin;
            int fromF, fromI;
            if (Feasible.Count > 0 && Infeasible.Count > 0)
            {
                fromF = total / 2;
                fromI = total - fromF;
            }
            else if (Feasible.Count > 0)
            {
                fromF = total;
                fromI = 0;
            }
            else
            {
                fromF = 0;
                fromI = total;
            }

            var toF = new List<Individual>();
            var toI = new List<Individual>();
            int fToI = 0, iToF = 0;
            double pMutF = _options.FeasibleMutationProbability ?? p.MutationProbability;
            foreach (var child in Breed(Feasible, fromF, pMutF))
            {
                if (child.Evaluation.Feasible) toF.Add(child);
                else
                {
                    toI.Add(child);
                    fToI++;
                }
            }
            foreach (var child in Breed(Infeasible, fromI, p.MutationProbability))
            {
                if (child.Evaluation.Feasible)
                {
                    toF.Add(child);
                    iToF++;
                }
                else toI.Add(child);
            }

            int elite = p.PopMax - p.PopMin;
            Feasible = Truncate(toF.Concat(Feasible.OrderByDescending(x => x.Fitness).Take(elite)));
            Infeasible = Truncate(toI.Concat(Infeasible.OrderByDescending(x => x.Fitness).Take(elite)));
            Epoch++;
            Log.Add(Snapshot(fToI, iToF, fromF, fromI));
        }

        /// <summary>k filhos de uma população: torneio, pares sequenciais, crossover com p_cross (senão cópia), mutação.</summary>
        private List<Individual> Breed(List<Individual> pop, int k, double pMut)
        {
            var children = new List<Individual>(k);
            if (k == 0 || pop.Count == 0) return children;
            var parents = new List<Individual>(k);
            for (int i = 0; i < k; i++) parents.Add(GeneticWfc.Tournament(pop, Parameters.TournamentSize, ref _rng));
            for (int i = 0; i < k; i++)
            {
                int j = i % 2 == 0 ? i + 1 : i - 1;
                if (j >= k) j = k >= 2 ? i - 1 : i; // número ímpar de filhos: o último faz par com o anterior
                int[] genes = _rng.NextDouble() < Parameters.CrossoverProbability && j != i
                    ? GeneticOperators.Crossover2D(parents[i].Genes, parents[j].Genes, _layout.Width, _layout.Height, ref _rng)
                    : (int[])parents[i].Genes.Clone();
                GeneticOperators.Mutate(genes, pMut, _alphabet, _layout.FixedTiles, ref _rng);
                children.Add(Express(genes));
            }
            return children;
        }

        /// <summary>Os melhores PopMax (ordem estável: em empate, quem chegou antes).</summary>
        private List<Individual> Truncate(IEnumerable<Individual> xs) =>
            xs.Select((x, idx) => (x, idx)).OrderByDescending(t => t.x.Fitness).ThenBy(t => t.idx)
              .Take(Parameters.PopMax).Select(t => t.x).ToList();

        private Fi2PopEpochLog Snapshot(int fToI, int iToF, int fromF, int fromI)
        {
            var log = new Fi2PopEpochLog
            {
                Epoch = Epoch, Generations = Generations, FeasibleSize = Feasible.Count, InfeasibleSize = Infeasible.Count,
                MigrationsFeasibleToInfeasible = fToI, MigrationsInfeasibleToFeasible = iToF,
                ChildrenFromFeasible = fromF, ChildrenFromInfeasible = fromI,
            };
            if (Feasible.Count > 0)
            {
                log.FeasibleBest = Feasible.Max(x => x.Fitness);
                log.FeasibleMean = Feasible.Average(x => x.Fitness);
            }
            if (Infeasible.Count > 0)
            {
                log.InfeasibleBest = Infeasible.Max(x => x.Fitness);
                log.InfeasibleMean = Infeasible.Where(x => !double.IsInfinity(x.Fitness)).DefaultIfEmpty().Average(x => x?.Fitness ?? double.NaN);
            }
            return log;
        }
    }
}
