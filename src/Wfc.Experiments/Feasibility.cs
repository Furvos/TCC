using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Wfc.Core.Solver;
using Wfc.Core.Tiles;
using Wfc.Evaluation;
using Wfc.IO;

namespace Wfc.Experiments
{
    /// <summary>
    /// Fase 2: gera mapas G1, avalia cada um e resume factibilidade, violações, qualidade e custo da avaliação.
    /// Violações em escala bruta (sem normalização): a calibração é da Fase 3.
    /// </summary>
    public static class Feasibility
    {
        public static int Run(string root, string configPath, Phase1Config config)
        {
            var tileset = TilesetLoader.LoadFile(Path.Combine(root, config.Tileset), out string tilesetName);
            var roles = new TileRoles(tileset);
            string outDir = Path.Combine(root, "results", config.Name);
            Directory.CreateDirectory(outDir);

            var csv = new StringBuilder();
            csv.AppendLine("size,seedBase,wfcMs,evalMs,feasible,connected,V_conn,V_river,riverBadEndpoints,riverEndpointGap,riverNotLine,riverBlocks2x2,V_mountain,V_presence,longestValidRiver,largestMountain," +
                           "pathLength,anchorDistance,Q_sinuosity,Q_reach,Q_variety,quality,tileEntropyBits,riverCells,mountainCells,V_road,roadOffRoute,roadOrphans");
            var summaries = new List<object>();

            foreach (int size in config.Sizes)
            {
                var solver = new WfcSolver(tileset, size + 2, size + 2);
                var presence = PresenceRequirement.Default(size);
                presence.Road = config.RequireRoad;
                presence.RoadOrphans = config.RoadOrphans;
                var evaluator = new MapEvaluator(roles, size + 2, size + 2) { Presence = presence };
                for (int i = 0; i < config.WarmupCount; i++)
                {
                    var (wl, wr) = G1.Generate(tileset, solver, size, config.SeedStart - 1 - (ulong)i, config);
                    evaluator.Evaluate(wr.Tiles, wl.Spawn, wl.Goal);
                }

                var rows = new List<Row>();
                var setSample = new List<int[]>();
                int riverTile = tileset.IndexOf("river"), mountainTile = tileset.IndexOf("mountain");
                var sw = new Stopwatch();
                for (int i = 0; i < config.SeedCount; i++)
                {
                    ulong seed = config.SeedStart + (ulong)i;
                    var (layout, r) = G1.Generate(tileset, solver, size, seed, config);
                    sw.Restart();
                    var e = evaluator.Evaluate(r.Tiles, layout.Spawn, layout.Goal);
                    sw.Stop();
                    var row = new Row
                    {
                        Seed = seed, WfcMs = r.ElapsedMs, EvalMs = sw.Elapsed.TotalMilliseconds, E = e,
                        Entropy = r.Tiles == null ? double.NaN : SetMetrics.TileEntropy(r.Tiles, layout.Width, layout.Height, tileset.Count),
                        RiverCells = r.Tiles?.Count(t => t == riverTile) ?? 0,
                        MountainCells = r.Tiles?.Count(t => t == mountainTile) ?? 0,
                    };
                    rows.Add(row);
                    if (r.Tiles != null && setSample.Count < 30) setSample.Add(r.Tiles);
                    AppendCsv(csv, size, row);
                }

                int n = rows.Count;
                var feasible = rows.Where(x => x.E.Feasible).ToList();
                object Dist(Func<Row, double> f)
                {
                    var st = Stats.Of(rows.Select(f).ToList());
                    return new { mean = st.Mean, sd = st.Sd, median = st.Median, p95 = st.P95, max = st.Max };
                }
                object? QualityStats(Func<Row, double> f)
                {
                    if (feasible.Count == 0) return null;
                    var st = Stats.Of(feasible.Select(f).ToList());
                    return new { mean = st.Mean, sd = st.Sd, median = st.Median, p95 = st.P95, min = st.Min, max = st.Max };
                }
                var connected = rows.Where(x => x.E.HasPath).ToList();

                var summary = new
                {
                    size,
                    maps = n,
                    feasibleRate = (double)feasible.Count / n,
                    feasibleCount = feasible.Count,
                    connectedRate = (double)connected.Count / n,
                    violationRates = new
                    {
                        conn = rows.Count(x => x.E.VConn > 0) / (double)n,
                        river = rows.Count(x => x.E.VRiver > 0) / (double)n,
                        mountain = rows.Count(x => x.E.VMountain > 0) / (double)n,
                        presence = rows.Count(x => x.E.VPresence > 0) / (double)n,
                        road = rows.Count(x => x.E.VRoad > 0) / (double)n,
                        withoutPresence = rows.Count(x => !x.E.WfcFailed && x.E.VConn == 0 && x.E.VRiver == 0 && x.E.VMountain == 0) / (double)n,
                        wfc = rows.Count(x => x.E.WfcFailed) / (double)n,
                        onlyConn = rows.Count(x => x.E.VConn > 0 && x.E.VRiver == 0 && x.E.VMountain == 0) / (double)n,
                        onlyRiver = rows.Count(x => x.E.VConn == 0 && x.E.VRiver > 0 && x.E.VMountain == 0) / (double)n,
                        onlyMountain = rows.Count(x => x.E.VConn == 0 && x.E.VRiver == 0 && x.E.VMountain > 0) / (double)n,
                    },
                    rawViolations = new
                    {
                        conn = Dist(x => x.E.VConn),
                        river = Dist(x => x.E.VRiver),
                        riverBadEndpoints = Dist(x => x.E.RiverBadEndpoints),
                        riverEndpointGap = Dist(x => x.E.RiverEndpointGap),
                        riverNotLine = Dist(x => x.E.RiverNotLine),
                        longestRiverLine = Dist(x => x.E.LongestRiverLine),
                        riverBlocks2x2 = Dist(x => x.E.RiverBlocks2x2),
                        mountain = Dist(x => x.E.VMountain),
                        presence = Dist(x => x.E.VPresence),
                        road = Dist(x => x.E.VRoad),
                        roadOffRoute = Dist(x => x.E.RoadOffRoute),
                        roadOrphans = Dist(x => x.E.RoadOrphans),
                        longestValidRiver = Dist(x => x.E.LongestValidRiver),
                        largestMountain = Dist(x => x.E.LargestMountain),
                    },
                    qualityOfConnected = connected.Count == 0 ? null : new
                    {
                        sinuosity = Stats.Of(connected.Select(x => x.E.QSinuosity).ToList()).Mean,
                        reach = Stats.Of(connected.Select(x => x.E.QReach).ToList()).Mean,
                        variety = Stats.Of(connected.Select(x => x.E.QVariety).ToList()).Mean,
                        mean = Stats.Of(connected.Select(x => (x.E.QSinuosity + x.E.QReach + x.E.QVariety) / 3).ToList()).Mean,
                    },
                    qualityOfFeasible = QualityStats(x => x.E.Quality),
                    tileEntropyBits = Dist(x => x.Entropy),
                    setMetricsFirst30 = new
                    {
                        maps = setSample.Count,
                        meanPairwiseHamming = SetMetrics.MeanPairwiseHamming(setSample, size + 2, size + 2),
                        meanPairwisePatternJs = SetMetrics.MeanPairwisePatternDivergence(setSample, size + 2, size + 2),
                    },
                    timeMs = new { wfc = Dist(x => x.WfcMs), evaluation = Dist(x => x.EvalMs) },
                };
                summaries.Add(summary);

                Console.WriteLine($"{size}x{size}: n={n} factíveis={100.0 * feasible.Count / n:F2}% conectados={100.0 * connected.Count / n:F2}% " +
                                  $"V_conn>0={100.0 * rows.Count(x => x.E.VConn > 0) / n:F1}% V_river>0={100.0 * rows.Count(x => x.E.VRiver > 0) / n:F1}% " +
                                  $"V_mountain>0={100.0 * rows.Count(x => x.E.VMountain > 0) / n:F1}% " +
                                  $"V_presence>0={100.0 * rows.Count(x => x.E.VPresence > 0) / n:F1}% V_road>0={100.0 * rows.Count(x => x.E.VRoad > 0) / n:F1}% " +
                                  $"avaliação média={rows.Average(x => x.EvalMs):F3} ms (WFC {rows.Average(x => x.WfcMs):F3} ms)");
            }

            File.WriteAllText(Path.Combine(outDir, "maps.csv"), csv.ToString());
            var report = new
            {
                config = config.Name,
                configFile = Path.GetRelativePath(root, configPath).Replace('\\', '/'),
                tileset = tilesetName,
                commit = Git.Commit(root),
                environment = Env.Describe(),
                normalization = "nenhuma (violações brutas)",
                seeds = new { start = config.SeedStart, count = config.SeedCount, warmup = config.WarmupCount },
                results = summaries,
            };
            File.WriteAllText(Path.Combine(outDir, "summary.json"), JsonSerializer.Serialize(report,
                new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals,
                }));
            Console.WriteLine($"Saída: {outDir}");
            return 0;
        }

        private sealed class Row
        {
            public ulong Seed;
            public double WfcMs, EvalMs, Entropy;
            public int RiverCells, MountainCells;
            public MapEvaluation E = null!;
        }

        private static void AppendCsv(StringBuilder csv, int size, Row x)
        {
            var e = x.E;
            string F(double v) => double.IsNaN(v) ? "" : v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            csv.Append(size).Append(',').Append(x.Seed).Append(',').Append(F(x.WfcMs)).Append(',').Append(F(x.EvalMs)).Append(',')
               .Append(e.Feasible ? 1 : 0).Append(',').Append(e.HasPath ? 1 : 0).Append(',')
               .Append(e.VConn).Append(',').Append(e.VRiver).Append(',').Append(e.RiverBadEndpoints).Append(',').Append(e.RiverEndpointGap).Append(',')
               .Append(e.RiverNotLine).Append(',').Append(e.RiverBlocks2x2).Append(',').Append(e.VMountain).Append(',')
               .Append(e.VPresence).Append(',').Append(e.LongestValidRiver).Append(',').Append(e.LargestMountain).Append(',')
               .Append(e.PathLength).Append(',').Append(e.AnchorDistance).Append(',')
               .Append(F(e.QSinuosity)).Append(',').Append(F(e.QReach)).Append(',').Append(F(e.QVariety)).Append(',')
               .Append(F(e.Quality)).Append(',').Append(F(x.Entropy)).Append(',')
               .Append(x.RiverCells).Append(',').Append(x.MountainCells).Append(',')
               .Append(e.VRoad).Append(',').Append(e.RoadOffRoute).Append(',').Append(e.RoadOrphans).AppendLine();
        }
    }
}
