using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Wfc.Core.Layout;
using Wfc.Core.Random;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;
using Wfc.Evaluation;
using Wfc.IO;

namespace Wfc.Experiments
{
    /// <summary>Config de um experimento da Fase 3 em diante (um grupo, vários tamanhos e seeds-base).</summary>
    public sealed class ExperimentConfig
    {
        public string Name { get; set; } = "";
        /// <summary>G1 (WFC, 1 geração por seed), G2 (WFC best-of-N, N = BudgetGenerations) ou G3 (FI-2Pop-WFC).</summary>
        public string Group { get; set; } = "G1";
        public string Tileset { get; set; } = "configs/tileset.json";
        public string Normalization { get; set; } = "configs/normalization.json";
        public int[] Sizes { get; set; } = { 32, 64 };
        public ulong SeedStart { get; set; }
        public int SeedCount { get; set; } = 30;
        /// <summary>Orçamento em gerações de WFC por execução (G2: N). Pode variar por tamanho: chave = tamanho.</summary>
        public Dictionary<string, long> BudgetGenerations { get; set; } = new Dictionary<string, long>();
        /// <summary>Execuções em paralelo (o orçamento é em gerações, então o paralelismo não altera os resultados, só o tempo de parede).</summary>
        public int Parallelism { get; set; } = 1;
        public bool SaveMaps { get; set; } = true;
        /// <summary>G2: registra a melhor soma até o momento a cada este número de gerações (0 = não registra).</summary>
        public long CurveEvery { get; set; } = 5000;
        public SolverConfig Solver { get; set; } = new SolverConfig();
        public AnchorConfig Anchors { get; set; } = new AnchorConfig();
        /// <summary>G3: parâmetros do GA (padrões do artigo, D-030) e opções do FI-2Pop.</summary>
        public Wfc.Evolution.GaParameters Ga { get; set; } = new Wfc.Evolution.GaParameters();
        public Wfc.Evolution.Fi2PopOptions Fi2Pop { get; set; } = new Wfc.Evolution.Fi2PopOptions();
        /// <summary>G3: grava a dinâmica populacional a cada este número de épocas.</summary>
        public int DynamicsEvery { get; set; } = 20;
        /// <summary>Exige estrada ligando spawn e objetivo (V_road, D-045). Padrão false (v1).</summary>
        public bool RequireRoad { get; set; }
        /// <summary>V_road cobra estradas órfãs (D-045). false = só a ligação spawn→objetivo (D-046).</summary>
        public bool RoadOrphans { get; set; } = true;
        /// <summary>G3: grava o melhor indivíduo ao atingir cada uma destas gerações (figuras de evolução). Não altera a busca.</summary>
        public long[] SnapshotsAt { get; set; } = Array.Empty<long>();

        public PresenceRequirement Presence(int size)
        {
            var p = PresenceRequirement.Default(size);
            p.Road = RequireRoad;
            p.RoadOrphans = RoadOrphans;
            return p;
        }

        public static ExperimentConfig Load(string path) =>
            JsonSerializer.Deserialize<ExperimentConfig>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip })
            ?? throw new InvalidDataException("Config vazia.");

        public long Budget(int size) =>
            BudgetGenerations.TryGetValue(size.ToString(CultureInfo.InvariantCulture), out long b) ? b : 1;
    }

    /// <summary>Divisores congelados por tamanho (configs/normalization.json, SPEC 3.1).</summary>
    public static class NormalizationFile
    {
        public static ViolationNormalization Load(string path, int size)
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
            var d = doc.RootElement.GetProperty("divisors").GetProperty(size.ToString(CultureInfo.InvariantCulture));
            return new ViolationNormalization
            {
                Conn = d.GetProperty("conn").GetDouble(),
                River = d.GetProperty("river").GetDouble(),
                Mountain = d.GetProperty("mountain").GetDouble(),
                Presence = d.GetProperty("presence").GetDouble(),
                Road = d.TryGetProperty("road", out var r) ? r.GetDouble() : 1,
            };
        }
    }

    /// <summary>Resultado de uma execução (um tamanho, uma seed-base) de G1 ou G2.</summary>
    public sealed class RunResult
    {
        public string Group = "";
        public int Size;
        public ulong SeedBase;
        public long Generations;
        public double WallSeconds;
        public double MeanWfcMs;
        public double MeanEvalMs;
        public int FeasibleCount;
        /// <summary>Geração (1 = a primeira) do primeiro mapa factível; −1 se nenhum (custo computacional, D-026).</summary>
        public long FirstFeasibleAt = -1;
        /// <summary>Mapa entregue: G1 = o único; G2 = melhor factível por qualidade, senão menor soma de violações (D-029).</summary>
        public int[]? Tiles;
        public ulong ResultWfcSeed;
        public long ResultIndex;
        public MapEvaluation Eval = null!;
        public double TileEntropy = double.NaN;
        public int Contradictions, Backtracks, Restarts;
        public MapLayout Layout = null!;
        /// <summary>(gerações, melhor soma normalizada até aqui, factíveis até aqui).</summary>
        public List<(long gen, double bestSum, int feasible)> Curve = new List<(long, double, int)>();
        /// <summary>G3: melhor indivíduo em gerações escolhidas (SnapshotsAt).</summary>
        public List<(long Generation, int[]? Tiles, MapEvaluation Eval)> Snapshots = new List<(long, int[]?, MapEvaluation)>();
        /// <summary>G3: dinâmica populacional por época.</summary>
        public List<Wfc.Evolution.Fi2PopEpochLog> Dynamics = new List<Wfc.Evolution.Fi2PopEpochLog>();
    }

    public static class Baselines
    {
        public const ulong G2Stream = 0x62E57B2DUL;

        /// <summary>Seed do WFC da i-ésima geração do G2. A geração 0 usa a própria seed-base (= o mapa do G1).</summary>
        public static ulong G2Seed(ulong seedBase, long index)
        {
            if (index == 0) return seedBase;
            var rng = new Pcg32(seedBase, G2Stream ^ (ulong)index);
            ulong hi = rng.NextUInt(), lo = rng.NextUInt();
            return ((hi << 32) | lo) & ((1UL << 53) - 1); // cabe em JSON sem perda
        }

        public static RunResult RunOne(string group, Tileset tileset, TileRoles roles, int size, ulong seedBase, long budget,
                                       ViolationNormalization norm, ExperimentConfig config)
        {
            var anchors = AnchorSampler.Sample(seedBase, size, size,
                new AnchorOptions { OppositeHalves = config.Anchors.OppositeHalves, MinDistance = config.Anchors.MinDistance });
            var layout = MapLayout.Create(size, size, anchors, tileset.IndexOf("border"), tileset.IndexOf("grass"));
            var solver = new WfcSolver(tileset, layout.Width, layout.Height);
            var evaluator = new MapEvaluator(roles, layout.Width, layout.Height) { Normalization = norm, Presence = config.Presence(size) };
            var wfcOptions = new WfcOptions { MaxBacktracksPerAttempt = config.Solver.MaxBacktracksPerAttempt, MaxRestarts = config.Solver.MaxRestarts, NeighborAffinity = config.Solver.NeighborAffinity };

            if (group == "G3") return RunFi2Pop(tileset, roles, layout, size, seedBase, budget, norm, config);
            if (group == "GA1") return RunGa1(tileset, roles, layout, size, seedBase, budget, norm, config);
            long n = group == "G1" ? 1 : budget;
            var run = new RunResult { Group = group, Size = size, SeedBase = seedBase, Layout = layout };
            var wall = Stopwatch.StartNew();
            var evalWatch = new Stopwatch();
            double wfcMs = 0;
            MapEvaluation? best = null;
            for (long i = 0; i < n; i++)
            {
                ulong wfcSeed = G2Seed(seedBase, i);
                var r = solver.Run(wfcSeed, layout.FixedTiles, null, wfcOptions);
                wfcMs += r.ElapsedMs;
                run.Contradictions += r.Contradictions;
                run.Backtracks += r.Backtracks;
                run.Restarts += r.Restarts;
                evalWatch.Start();
                var e = evaluator.Evaluate(r.Tiles, layout.Spawn, layout.Goal);
                evalWatch.Stop();
                if (e.Feasible)
                {
                    run.FeasibleCount++;
                    if (run.FirstFeasibleAt < 0) run.FirstFeasibleAt = i + 1;
                }
                if (best == null || Better(e, best))
                {
                    best = e;
                    run.Tiles = r.Tiles == null ? null : (int[])r.Tiles.Clone();
                    run.ResultWfcSeed = wfcSeed;
                    run.ResultIndex = i + 1;
                }
                if (config.CurveEvery > 0 && n > 1 && ((i + 1) % config.CurveEvery == 0 || i == 0 || i + 1 == n))
                    run.Curve.Add((i + 1, best.Feasible ? 0.0 : best.ViolationSum, run.FeasibleCount));
            }
            wall.Stop();
            run.Generations = n;
            run.WallSeconds = wall.Elapsed.TotalSeconds;
            run.MeanWfcMs = wfcMs / n;
            run.MeanEvalMs = evalWatch.Elapsed.TotalMilliseconds / n;
            run.Eval = best!;
            if (run.Tiles != null) run.TileEntropy = SetMetrics.TileEntropy(run.Tiles, layout.Width, layout.Height, tileset.Count);
            return run;
        }

        /// <summary>
        /// GA1: Genetic-WFC com UMA população (controle das duas populações do G3). Mesmo cromossomo, operadores, seeds e
        /// orçamento do G3; fitness = qualidade se factível, senão −soma das violações normalizadas (factível sempre à
        /// frente). Mapa entregue: o de maior fitness (mesmo critério do G2 e do G3).
        /// </summary>
        private static RunResult RunGa1(Tileset tileset, TileRoles roles, MapLayout layout, int size, ulong seedBase, long budget,
                                        ViolationNormalization norm, ExperimentConfig config)
        {
            var p = config.Ga;
            p.Wfc = new WfcOptions { MaxBacktracksPerAttempt = config.Solver.MaxBacktracksPerAttempt, MaxRestarts = config.Solver.MaxRestarts, NeighborAffinity = config.Solver.NeighborAffinity };
            long feasibleCount = 0;
            Func<MapEvaluation, double> fitness = e =>
            {
                if (e.Feasible) { feasibleCount++; return e.Quality; }
                return -e.ViolationSum;
            };
            var ga = new Wfc.Evolution.GeneticWfc(tileset, roles, layout, seedBase, seedBase, p, fitness, norm, config.Presence(size)) { SortPopulation = true };
            var run = new RunResult { Group = "GA1", Size = size, SeedBase = seedBase, Layout = layout };
            var wall = Stopwatch.StartNew();
            ga.Initialize();
            void Point()
            {
                var b = ga.Best;
                run.Curve.Add((ga.Generations, b.Evaluation.Feasible ? 0.0 : b.Evaluation.ViolationSum, (int)Math.Min(int.MaxValue, feasibleCount)));
            }
            Point();
            long nextCurve = config.CurveEvery;
            while (ga.Generations + p.PopMin <= budget)
            {
                ga.Step();
                if (config.CurveEvery > 0 && ga.Generations >= nextCurve) { Point(); nextCurve += config.CurveEvery; }
            }
            Point();
            wall.Stop();
            var best = ga.Best;
            run.Generations = ga.Generations;
            run.WallSeconds = wall.Elapsed.TotalSeconds;
            run.MeanWfcMs = double.NaN;
            run.MeanEvalMs = double.NaN;
            run.FeasibleCount = (int)Math.Min(int.MaxValue, feasibleCount);
            run.FirstFeasibleAt = ga.FirstFeasible?.Birth ?? -1;
            run.Contradictions = (int)ga.Contradictions; run.Backtracks = (int)ga.Backtracks; run.Restarts = (int)ga.Restarts;
            if (ga.WfcFailures > 0) Console.Error.WriteLine($"GA1 seed {seedBase}: {ga.WfcFailures} falhas do WFC");
            run.Tiles = best.Tiles;
            run.ResultWfcSeed = seedBase;
            run.ResultIndex = best.Birth;
            run.Eval = best.Evaluation;
            if (run.Tiles != null) run.TileEntropy = SetMetrics.TileEntropy(run.Tiles, layout.Width, layout.Height, tileset.Count);
            return run;
        }

        /// <summary>G3: FI-2Pop-WFC com seed do WFC = seed do GA = seed-base.</summary>
        private static RunResult RunFi2Pop(Tileset tileset, TileRoles roles, MapLayout layout, int size, ulong seedBase, long budget,
                                           ViolationNormalization norm, ExperimentConfig config)
        {
            var p = config.Ga;
            p.Wfc = new WfcOptions { MaxBacktracksPerAttempt = config.Solver.MaxBacktracksPerAttempt, MaxRestarts = config.Solver.MaxRestarts, NeighborAffinity = config.Solver.NeighborAffinity };
            var fi = new Wfc.Evolution.Fi2PopWfc(tileset, roles, layout, seedBase, seedBase, p, norm, config.Presence(size), config.Fi2Pop);
            var run = new RunResult { Group = "G3", Size = size, SeedBase = seedBase, Layout = layout };
            var wall = Stopwatch.StartNew();
            fi.Initialize();
            void Point()
            {
                var b = fi.Best;
                run.Curve.Add((fi.Generations, b.Evaluation.Feasible ? 0.0 : b.Evaluation.ViolationSum, fi.Feasible.Count));
            }
            Point();
            run.Dynamics.Add(fi.Log[0]);
            long nextCurve = config.CurveEvery;
            var snaps = config.SnapshotsAt.OrderBy(x => x).ToList();
            int snapIdx = 0;
            void Snap()
            {
                while (snapIdx < snaps.Count && fi.Generations >= snaps[snapIdx])
                {
                    var b = fi.Best;
                    run.Snapshots.Add((fi.Generations, b.Tiles == null ? null : (int[])b.Tiles.Clone(), b.Evaluation));
                    snapIdx++;
                }
            }
            Snap();
            while (fi.Generations + p.PopMin <= budget)
            {
                fi.Step();
                Snap();
                if (fi.Epoch % Math.Max(1, config.DynamicsEvery) == 0) run.Dynamics.Add(fi.Log[fi.Log.Count - 1]);
                if (config.CurveEvery > 0 && fi.Generations >= nextCurve)
                {
                    Point();
                    nextCurve += config.CurveEvery;
                }
            }
            Point();
            if (run.Dynamics[run.Dynamics.Count - 1] != fi.Log[fi.Log.Count - 1]) run.Dynamics.Add(fi.Log[fi.Log.Count - 1]);
            wall.Stop();

            var best = fi.Best;
            run.Generations = fi.Generations;
            run.WallSeconds = wall.Elapsed.TotalSeconds;
            run.MeanWfcMs = double.NaN;
            run.MeanEvalMs = double.NaN;
            run.FeasibleCount = (int)Math.Min(int.MaxValue, fi.FeasibleGenerated);
            run.FirstFeasibleAt = fi.FirstFeasible?.Birth ?? -1;
            run.Tiles = best.Tiles;
            run.ResultWfcSeed = seedBase;
            run.ResultIndex = best.Birth;
            run.Eval = best.Evaluation;
            if (run.Tiles != null) run.TileEntropy = SetMetrics.TileEntropy(run.Tiles, layout.Width, layout.Height, tileset.Count);
            return run;
        }

        /// <summary>Critério do G2: factível vence infactível; entre factíveis, maior qualidade; entre infactíveis, menor soma normalizada. Empate: o mais antigo.</summary>
        public static bool Better(MapEvaluation a, MapEvaluation b)
        {
            if (a.Feasible != b.Feasible) return a.Feasible;
            return a.Feasible ? a.Quality > b.Quality : a.ViolationSum < b.ViolationSum;
        }

        public static int Run(string root, string configPath)
        {
            var config = ExperimentConfig.Load(configPath);
            if (config.Group != "G1" && config.Group != "G2" && config.Group != "G3" && config.Group != "GA1") throw new InvalidDataException($"Grupo não suportado: {config.Group}");
            var tileset = TilesetLoader.LoadFile(Path.Combine(root, config.Tileset), out string tilesetName);
            var roles = new TileRoles(tileset);
            string outDir = Path.Combine(root, "results", config.Name);
            Directory.CreateDirectory(outDir);
            string commit = Git.Commit(root);
            string normPath = Path.Combine(root, config.Normalization);

            var jobs = new List<(int size, ulong seed)>();
            foreach (int size in config.Sizes)
                for (int i = 0; i < config.SeedCount; i++) jobs.Add((size, config.SeedStart + (ulong)i));

            var results = new ConcurrentBag<RunResult>();
            int done = 0;
            var total = Stopwatch.StartNew();
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, config.Parallelism) }, job =>
            {
                var norm = NormalizationFile.Load(normPath, job.size);
                var r = RunOne(config.Group, tileset, roles, job.size, job.seed, config.Budget(job.size), norm, config);
                results.Add(r);
                int k = System.Threading.Interlocked.Increment(ref done);
                Console.WriteLine($"[{k}/{jobs.Count}] {config.Group} {job.size}x{job.size} seed {job.seed}: " +
                                  $"{(r.Eval.Feasible ? "factível" : "infactível")}, factíveis {r.FeasibleCount}/{r.Generations}, " +
                                  $"soma {r.Eval.ViolationSum:F3}, {r.WallSeconds:F1} s");
            });
            total.Stop();

            var ordered = results.OrderBy(r => r.Size).ThenBy(r => r.SeedBase).ToList();
            WriteCsv(Path.Combine(outDir, "runs.csv"), ordered);
            if (ordered.Any(r => r.Curve.Count > 0))
            {
                var cs = new StringBuilder("group,size,seedBase,generations,bestViolationSum,feasibleSoFar\n");
                foreach (var r in ordered)
                    foreach (var (gen, sum, feas) in r.Curve)
                        cs.Append(r.Group).Append(',').Append(r.Size).Append(',').Append(r.SeedBase).Append(',').Append(gen).Append(',')
                          .Append(sum.ToString("R", CultureInfo.InvariantCulture)).Append(',').Append(feas).AppendLine();
                File.WriteAllText(Path.Combine(outDir, "curve.csv"), cs.ToString());
            }
            if (ordered.Any(r => r.Dynamics.Count > 0))
            {
                string F(double v) => double.IsNaN(v) ? "" : v.ToString("R", CultureInfo.InvariantCulture);
                var ds = new StringBuilder("size,seedBase,epoch,generations,feasibleSize,infeasibleSize,feasibleBest,feasibleMean,infeasibleBest,infeasibleMean," +
                                           "childrenFromFeasible,childrenFromInfeasible,migrationsFeasibleToInfeasible,migrationsInfeasibleToFeasible\n");
                foreach (var r in ordered)
                    foreach (var d in r.Dynamics)
                        ds.Append(r.Size).Append(',').Append(r.SeedBase).Append(',').Append(d.Epoch).Append(',').Append(d.Generations).Append(',')
                          .Append(d.FeasibleSize).Append(',').Append(d.InfeasibleSize).Append(',').Append(F(d.FeasibleBest)).Append(',')
                          .Append(F(d.FeasibleMean)).Append(',').Append(F(d.InfeasibleBest)).Append(',').Append(F(d.InfeasibleMean)).Append(',')
                          .Append(d.ChildrenFromFeasible).Append(',').Append(d.ChildrenFromInfeasible).Append(',')
                          .Append(d.MigrationsFeasibleToInfeasible).Append(',').Append(d.MigrationsInfeasibleToFeasible).AppendLine();
                File.WriteAllText(Path.Combine(outDir, "dynamics.csv"), ds.ToString());
            }
            if (config.SaveMaps)
            {
                foreach (var r in ordered)
                {
                    var doc = MapDocumentFactory.FromTiles(tileset, r.Layout, r.Tiles,
                        new MapMetadata { Group = r.Group, SeedBase = r.SeedBase, WfcSeed = r.ResultWfcSeed, Config = config.Name, Tileset = tilesetName, Commit = commit },
                        new GeneratorInfo { Success = r.Tiles != null, FailureReason = r.Tiles != null ? "None" : "BacktrackLimit" });
                    EvaluationExport.Apply(doc, r.Eval);
                    MapDocumentJson.WriteFile(Path.Combine(outDir, "maps", $"{r.Group.ToLowerInvariant()}_{r.Size}x{r.Size}_seed{r.SeedBase}.json"), doc);
                    foreach (var (gen, tiles, ev) in r.Snapshots)
                    {
                        var sd = MapDocumentFactory.FromTiles(tileset, r.Layout, tiles,
                            new MapMetadata { Group = r.Group, SeedBase = r.SeedBase, WfcSeed = r.ResultWfcSeed, Config = config.Name, Tileset = tilesetName, Commit = commit },
                            new GeneratorInfo { Success = tiles != null, FailureReason = tiles != null ? "None" : "BacktrackLimit" });
                        EvaluationExport.Apply(sd, ev);
                        MapDocumentJson.WriteFile(Path.Combine(outDir, "maps", "snapshots", $"{r.Group.ToLowerInvariant()}_{r.Size}x{r.Size}_seed{r.SeedBase}_gen{gen:D6}.json"), sd);
                    }
                }
            }

            var perSize = config.Sizes.Select(size => Summarize(size, ordered.Where(r => r.Size == size).ToList())).ToList();
            var report = new
            {
                config = config.Name,
                configFile = Path.GetRelativePath(root, configPath).Replace('\\', '/'),
                group = config.Group,
                tileset = tilesetName,
                normalizationFile = config.Normalization,
                commit,
                environment = Env.Describe(),
                parallelism = config.Parallelism,
                seeds = new { start = config.SeedStart, count = config.SeedCount },
                budgetGenerations = config.Group == "G1" ? null : config.BudgetGenerations,
                ga = config.Group == "G3" ? config.Ga : null,
                fi2pop = config.Group == "G3" ? config.Fi2Pop : null,
                totalWallSeconds = total.Elapsed.TotalSeconds,
                results = perSize,
            };
            File.WriteAllText(Path.Combine(outDir, "summary.json"), JsonSerializer.Serialize(report,
                new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals }));
            Console.WriteLine($"Saída: {outDir} ({total.Elapsed.TotalMinutes:F1} min)");
            return 0;
        }

        private static object Summarize(int size, List<RunResult> runs)
        {
            int n = runs.Count;
            var maps = runs.Where(r => r.Tiles != null).Select(r => r.Tiles!).ToList();
            int w = size + 2;
            var feasible = runs.Where(r => r.Eval.Feasible).ToList();
            object D(IEnumerable<double> xs)
            {
                var l = xs.Where(v => !double.IsNaN(v)).ToList();
                if (l.Count == 0) return new { n = 0 };
                var st = Stats.Of(l);
                return new { n = l.Count, mean = st.Mean, sd = st.Sd, median = st.Median, p95 = st.P95, min = st.Min, max = st.Max };
            }
            return new
            {
                size,
                runs = n,
                connectivityRate = runs.Count(r => r.Eval.HasPath) / (double)n,
                feasibleRate = feasible.Count / (double)n,
                runsWithAnyFeasibleGeneration = runs.Count(r => r.FeasibleCount > 0),
                feasibleGenerationRate = runs.Sum(r => (double)r.FeasibleCount) / runs.Sum(r => (double)r.Generations),
                firstFeasibleAt = D(runs.Where(r => r.FirstFeasibleAt > 0).Select(r => (double)r.FirstFeasibleAt)),
                violationSum = D(runs.Select(r => r.Eval.ViolationSum)),
                raw = new
                {
                    conn = D(runs.Select(r => (double)r.Eval.VConn)),
                    river = D(runs.Select(r => (double)r.Eval.VRiver)),
                    mountain = D(runs.Select(r => (double)r.Eval.VMountain)),
                    presence = D(runs.Select(r => (double)r.Eval.VPresence)),
                },
                quality = D(feasible.Select(r => r.Eval.Quality)),
                tileEntropyBits = D(runs.Select(r => r.TileEntropy)),
                structuralVariance = new
                {
                    meanPairwiseHamming = SetMetrics.MeanPairwiseHamming(maps, w, w),
                    meanPairwisePatternJs = SetMetrics.MeanPairwisePatternDivergence(maps, w, w),
                },
                backtracking = new
                {
                    contradictions = runs.Sum(r => (long)r.Contradictions),
                    backtracks = runs.Sum(r => (long)r.Backtracks),
                    restarts = runs.Sum(r => (long)r.Restarts),
                },
                timeMs = new { wfcPerGeneration = D(runs.Select(r => r.MeanWfcMs)), evalPerGeneration = D(runs.Select(r => r.MeanEvalMs)) },
                wallSecondsPerRun = D(runs.Select(r => r.WallSeconds)),
            };
        }

        private static void WriteCsv(string path, List<RunResult> runs)
        {
            string F(double v) => double.IsNaN(v) ? "" : v.ToString("R", CultureInfo.InvariantCulture);
            var sb = new StringBuilder("group,size,seedBase,generations,wallSeconds,meanWfcMs,meanEvalMs,feasibleCount,firstFeasibleAt," +
                                       "resultIndex,resultWfcSeed,feasible,connected,V_conn,V_river,V_mountain,V_presence,N_conn,N_river,N_mountain,N_presence," +
                                       "violationSum,longestRiverLine,largestMountain,pathLength,Q_sinuosity,Q_reach,Q_variety,quality,tileEntropyBits," +
                                       "contradictions,backtracks,restarts,V_road,roadOffRoute,roadOrphans,N_road\n");
            foreach (var r in runs)
            {
                var e = r.Eval;
                sb.Append(r.Group).Append(',').Append(r.Size).Append(',').Append(r.SeedBase).Append(',').Append(r.Generations).Append(',')
                  .Append(F(r.WallSeconds)).Append(',').Append(F(r.MeanWfcMs)).Append(',').Append(F(r.MeanEvalMs)).Append(',')
                  .Append(r.FeasibleCount).Append(',').Append(r.FirstFeasibleAt).Append(',').Append(r.ResultIndex).Append(',').Append(r.ResultWfcSeed).Append(',')
                  .Append(e.Feasible ? 1 : 0).Append(',').Append(e.HasPath ? 1 : 0).Append(',')
                  .Append(e.VConn).Append(',').Append(e.VRiver).Append(',').Append(e.VMountain).Append(',').Append(e.VPresence).Append(',')
                  .Append(F(e.NConn)).Append(',').Append(F(e.NRiver)).Append(',').Append(F(e.NMountain)).Append(',').Append(F(e.NPresence)).Append(',')
                  .Append(F(e.ViolationSum)).Append(',').Append(e.LongestRiverLine).Append(',').Append(e.LargestMountain).Append(',')
                  .Append(e.PathLength).Append(',').Append(F(e.QSinuosity)).Append(',').Append(F(e.QReach)).Append(',').Append(F(e.QVariety)).Append(',')
                  .Append(F(e.Quality)).Append(',').Append(F(r.TileEntropy)).Append(',')
                  .Append(r.Contradictions).Append(',').Append(r.Backtracks).Append(',').Append(r.Restarts).Append(',')
                  .Append(e.VRoad).Append(',').Append(e.RoadOffRoute).Append(',').Append(e.RoadOrphans).Append(',').Append(F(e.NRoad)).AppendLine();
            }
            File.WriteAllText(path, sb.ToString());
        }
    }
}
