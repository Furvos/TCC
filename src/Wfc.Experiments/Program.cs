using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Wfc.Core.Layout;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;
using Wfc.IO;

namespace Wfc.Experiments
{
    /// <summary>
    /// Runner da Fase 1.
    ///   bench  &lt;config.json&gt;  benchmark do WFC (G1: uma execução por seed-base)
    ///   sample &lt;config.json&gt;  exporta mapas de exemplo no formato v1 (já avaliados)
    ///   feasibility &lt;config.json&gt;  Fase 2: taxa de factíveis do G1, violações, qualidade, custo da avaliação
    /// Caminhos relativos da config são resolvidos a partir da raiz do repositório (pasta com docs/).
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length < 2)
            {
                Console.Error.WriteLine("Uso: Wfc.Experiments <bench|sample|feasibility|pilot|run> <config.json>");
                return 2;
            }

            string root = RepoRoot.Find();
            string configPath = Path.GetFullPath(args[1]);
            if (args[0] == "pilot") return Pilot.Run(root, configPath);
            if (args[0] == "run") return Baselines.Run(root, configPath);
            var config = Phase1Config.Load(configPath);
            switch (args[0])
            {
                case "bench": return Bench.Run(root, configPath, config);
                case "sample": return Samples.Run(root, configPath, config);
                case "feasibility": return Feasibility.Run(root, configPath, config);
                default:
                    Console.Error.WriteLine($"Comando desconhecido: {args[0]}");
                    return 2;
            }
        }
    }

    public sealed class Phase1Config
    {
        public string Name { get; set; } = "";
        public string Tileset { get; set; } = "configs/tileset.json";
        public int[] Sizes { get; set; } = { 32, 64 };
        public ulong SeedStart { get; set; }
        public int SeedCount { get; set; }
        public int WarmupCount { get; set; }
        public ulong[] Seeds { get; set; } = Array.Empty<ulong>();
        public string OutDir { get; set; } = "";
        public SolverConfig Solver { get; set; } = new SolverConfig();
        public AnchorConfig Anchors { get; set; } = new AnchorConfig();
        /// <summary>Exige estrada ligando spawn e objetivo (V_road, D-045).</summary>
        public bool RequireRoad { get; set; }
        /// <summary>V_road cobra estradas órfãs (D-045). false = só a ligação spawn→objetivo (D-046).</summary>
        public bool RoadOrphans { get; set; } = true;

        public static Phase1Config Load(string path)
        {
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
            return JsonSerializer.Deserialize<Phase1Config>(File.ReadAllText(path), opts)
                   ?? throw new InvalidDataException("Config vazia.");
        }

        public WfcOptions ToWfcOptions() => new WfcOptions
        {
            MaxBacktracksPerAttempt = Solver.MaxBacktracksPerAttempt,
            MaxRestarts = Solver.MaxRestarts,
            NeighborAffinity = Solver.NeighborAffinity,
        };

        public AnchorOptions ToAnchorOptions() => new AnchorOptions
        {
            OppositeHalves = Anchors.OppositeHalves,
            MinDistance = Anchors.MinDistance,
        };
    }

    public sealed class SolverConfig
    {
        public int MaxBacktracksPerAttempt { get; set; } = 1000;
        public int MaxRestarts { get; set; } = 4;
        /// <summary>Afinidade de vizinhança do WFC (D-043). 0 = sem afinidade.</summary>
        public double NeighborAffinity { get; set; } = 0;
    }

    public sealed class AnchorConfig
    {
        public bool OppositeHalves { get; set; } = true;
        public int? MinDistance { get; set; }
    }

    /// <summary>Uma execução G1: âncoras e WFC derivados da mesma seed-base.</summary>
    public static class G1
    {
        public static (MapLayout layout, WfcResult result) Generate(
            Tileset tileset, WfcSolver solver, int size, ulong seedBase, Phase1Config config)
        {
            var anchors = AnchorSampler.Sample(seedBase, size, size, config.ToAnchorOptions());
            var layout = MapLayout.Create(size, size, anchors, tileset.IndexOf("border"), tileset.IndexOf("grass"));
            var result = solver.Run(seedBase, layout.FixedTiles, null, config.ToWfcOptions());
            return (layout, result);
        }
    }

    public static class Bench
    {
        public static int Run(string root, string configPath, Phase1Config config)
        {
            var tileset = TilesetLoader.LoadFile(Path.Combine(root, config.Tileset), out string tilesetName);
            string outDir = Path.Combine(root, "results", config.Name);
            Directory.CreateDirectory(outDir);
            string commit = Git.Commit(root);

            var csv = new StringBuilder();
            csv.AppendLine("size,seedBase,success,failureReason,elapsedMs,contradictions,backtracks,restarts,observations");
            var summaries = new List<object>();

            foreach (int size in config.Sizes)
            {
                var layoutProbe = MapLayout.Create(size, size, new Anchors(new GridPoint(0, 0), new GridPoint(size - 1, size - 1)), 0, 0);
                var solver = new WfcSolver(tileset, layoutProbe.Width, layoutProbe.Height);

                // Aquecimento do JIT com seeds fora do intervalo medido.
                for (int i = 0; i < config.WarmupCount; i++)
                    G1.Generate(tileset, solver, size, config.SeedStart - 1 - (ulong)i, config);

                var times = new List<double>();
                int successes = 0, withBacktracks = 0, withContradictions = 0, withRestarts = 0;
                long sumContr = 0, sumBack = 0, sumRest = 0;
                var failures = new Dictionary<string, int>();
                var tileCounts = new long[tileset.Count];
                long interiorCells = 0;
                var wall = Stopwatch.StartNew();

                for (int i = 0; i < config.SeedCount; i++)
                {
                    ulong seed = config.SeedStart + (ulong)i;
                    var (layout, r) = G1.Generate(tileset, solver, size, seed, config);
                    times.Add(r.ElapsedMs);
                    if (r.Success)
                    {
                        successes++;
                        for (int y = 1; y < layout.Height - 1; y++)
                        for (int x = 1; x < layout.Width - 1; x++)
                        {
                            tileCounts[r.Tiles![y * layout.Width + x]]++;
                            interiorCells++;
                        }
                    }
                    else
                    {
                        failures.TryGetValue(r.FailureReason.ToString(), out int f);
                        failures[r.FailureReason.ToString()] = f + 1;
                    }
                    if (r.Backtracks > 0) withBacktracks++;
                    if (r.Contradictions > 0) withContradictions++;
                    if (r.Restarts > 0) withRestarts++;
                    sumContr += r.Contradictions;
                    sumBack += r.Backtracks;
                    sumRest += r.Restarts;
                    csv.Append(size).Append(',').Append(seed).Append(',').Append(r.Success ? 1 : 0).Append(',')
                       .Append(r.FailureReason).Append(',').Append(r.ElapsedMs.ToString("F4")).Append(',')
                       .Append(r.Contradictions).Append(',').Append(r.Backtracks).Append(',')
                       .Append(r.Restarts).Append(',').Append(r.Observations).AppendLine();
                }
                wall.Stop();

                var st = Stats.Of(times);
                int n = config.SeedCount;
                var freq = new SortedDictionary<string, double>(StringComparer.Ordinal);
                for (int t = 0; t < tileset.Count; t++)
                    freq[tileset[t].Name] = interiorCells == 0 ? 0 : (double)tileCounts[t] / interiorCells;

                var summary = new
                {
                    size,
                    gridWithBorder = $"{size + 2}x{size + 2}",
                    maps = n,
                    timeMs = new { mean = st.Mean, sd = st.Sd, median = st.Median, p95 = st.P95, min = st.Min, max = st.Max },
                    successRate = (double)successes / n,
                    failures,
                    contradictions = new { mean = (double)sumContr / n, mapsWithAny = withContradictions },
                    backtracks = new { mean = (double)sumBack / n, mapsWithAny = withBacktracks },
                    restarts = new { mean = (double)sumRest / n, mapsWithAny = withRestarts },
                    interiorTileFrequency = freq,
                    wallClockSeconds = wall.Elapsed.TotalSeconds,
                };
                summaries.Add(summary);

                Console.WriteLine($"{size}x{size}: n={n} média={st.Mean:F3} ms dp={st.Sd:F3} p95={st.P95:F3} " +
                                  $"mediana={st.Median:F3} sucesso={100.0 * successes / n:F1}% " +
                                  $"contradições(média)={(double)sumContr / n:F2} backtracks(média)={(double)sumBack / n:F2} " +
                                  $"mapas c/ backtrack={withBacktracks} restarts(média)={(double)sumRest / n:F3}");
            }

            File.WriteAllText(Path.Combine(outDir, "runs.csv"), csv.ToString());
            var report = new
            {
                config = config.Name,
                configFile = Path.GetRelativePath(root, configPath).Replace('\\', '/'),
                tileset = tilesetName,
                commit,
                environment = Env.Describe(),
                solver = config.Solver,
                seeds = new { start = config.SeedStart, count = config.SeedCount, warmup = config.WarmupCount },
                results = summaries,
            };
            File.WriteAllText(Path.Combine(outDir, "summary.json"),
                JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            Console.WriteLine($"Saída: {outDir}");
            return 0;
        }
    }

    public static class Samples
    {
        public static int Run(string root, string configPath, Phase1Config config)
        {
            var tileset = TilesetLoader.LoadFile(Path.Combine(root, config.Tileset), out string tilesetName);
            var roles = new Wfc.Evaluation.TileRoles(tileset);
            string outDir = Path.Combine(root, string.IsNullOrEmpty(config.OutDir) ? "samples" : config.OutDir);
            string commit = Git.Commit(root);
            foreach (int size in config.Sizes)
            {
                var solver = new WfcSolver(tileset, size + 2, size + 2);
                foreach (ulong seed in config.Seeds)
                {
                    var (layout, r) = G1.Generate(tileset, solver, size, seed, config);
                    var meta = new MapMetadata
                    {
                        Group = "G1", SeedBase = seed, Config = config.Name, Tileset = tilesetName, Commit = commit,
                    };
                    var doc = MapDocumentFactory.FromResult(tileset, layout, r, meta);
                    var eval = new Wfc.Evaluation.MapEvaluator(roles, layout.Width, layout.Height).Evaluate(r.Tiles, layout.Spawn, layout.Goal);
                    EvaluationExport.Apply(doc, eval);
                    string file = Path.Combine(outDir, $"g1_{size}x{size}_seed{seed}.json");
                    MapDocumentJson.WriteFile(file, doc);
                    Console.WriteLine($"{file}: sucesso={r.Success} factível={eval.Feasible} V_conn={eval.VConn} V_river={eval.VRiver} V_mountain={eval.VMountain}");
                }
            }
            return 0;
        }
    }

    public readonly struct Stats
    {
        public double Mean { get; init; }
        public double Sd { get; init; }
        public double Median { get; init; }
        public double P95 { get; init; }
        public double Min { get; init; }
        public double Max { get; init; }

        /// <summary>Desvio-padrão amostral (n − 1); percentis pelo método nearest-rank.</summary>
        public static Stats Of(IReadOnlyList<double> values)
        {
            var sorted = values.OrderBy(v => v).ToArray();
            int n = sorted.Length;
            double mean = sorted.Average();
            double sd = n > 1 ? Math.Sqrt(sorted.Sum(v => (v - mean) * (v - mean)) / (n - 1)) : 0;
            return new Stats
            {
                Mean = mean, Sd = sd, Median = Percentile(sorted, 50), P95 = Percentile(sorted, 95),
                Min = sorted[0], Max = sorted[n - 1],
            };
        }

        public static double Percentile(double[] sorted, double p)
        {
            int rank = (int)Math.Ceiling(p / 100.0 * sorted.Length);
            return sorted[Math.Clamp(rank, 1, sorted.Length) - 1];
        }
    }

    public static class RepoRoot
    {
        public static string Find()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "docs")) && Directory.Exists(Path.Combine(dir.FullName, "configs")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Raiz do repositório não encontrada (rode de dentro do repositório).");
        }
    }

    public static class Git
    {
        public static string Commit(string root)
        {
            try
            {
                var psi = new ProcessStartInfo("git", "rev-parse HEAD")
                {
                    WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
                };
                using var p = Process.Start(psi)!;
                string output = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit();
                if (p.ExitCode != 0 || output.Length == 0) return "uncommitted";
                var status = new ProcessStartInfo("git", "status --porcelain")
                {
                    WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
                };
                using var s = Process.Start(status)!;
                bool dirty = s.StandardOutput.ReadToEnd().Trim().Length > 0;
                s.WaitForExit();
                return dirty ? output + "-dirty" : output;
            }
            catch
            {
                return "unknown";
            }
        }
    }

    public static class Env
    {
        public static object Describe() => new
        {
            os = RuntimeInformation.OSDescription,
            arch = RuntimeInformation.ProcessArchitecture.ToString(),
            runtime = RuntimeInformation.FrameworkDescription,
            processorCount = Environment.ProcessorCount,
            machine = Environment.MachineName,
        };
    }
}
