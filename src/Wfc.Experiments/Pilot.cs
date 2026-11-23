using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Wfc.Core.Layout;
using Wfc.Evaluation;
using Wfc.Evolution;
using Wfc.IO;

namespace Wfc.Experiments
{
    /// <summary>Config do piloto (Factibilidade zero no G1, D-029).</summary>
    public sealed class PilotConfig
    {
        public string Name { get; set; } = "";
        public string Tileset { get; set; } = "configs/tileset.json";
        public int Size { get; set; } = 32;
        public ulong[] Seeds { get; set; } = Array.Empty<ulong>();
        public long BudgetGenerations { get; set; } = 50_000;
        public bool StopAtFirstFeasible { get; set; }
        public int LogEveryEpochs { get; set; } = 10;
        public GaParameters Ga { get; set; } = new GaParameters();
        /// <summary>
        /// Divisores da normalização (SPEC 3.1). Com eles, fitness = −Σ violações normalizadas (a fitness da
        /// população infactível do FI-2Pop). Sem eles, −Σ violações brutas.
        /// </summary>
        public NormalizationConfig? Normalization { get; set; }
        public AnchorConfig Anchors { get; set; } = new AnchorConfig();

        public static PilotConfig Load(string path) =>
            JsonSerializer.Deserialize<PilotConfig>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip })
            ?? throw new InvalidDataException("Config vazia.");
    }

    public sealed class NormalizationConfig
    {
        public double Conn { get; set; } = 1;
        public double River { get; set; } = 1;
        public double Mountain { get; set; } = 1;
        public double Presence { get; set; } = 1;
        /// <summary>Teto em 1 por violação (só para reproduzir os pilotos anteriores à D-036).</summary>
        public bool Cap { get; set; }
    }

    /// <summary>
    /// Piloto: Genetic-WFC com uma população só (a infactível do FI-2Pop), fitness = −(V_conn + V_river + V_mountain + V_presence)
    /// em escala bruta e pesos iguais (sem calibração ainda). Pergunta: o GA chega a algum mapa factível?
    /// Não é grupo experimental; serve para decidir se a SPEC pode ser congelada.
    /// </summary>
    public static class Pilot
    {
        public static double Fitness(MapEvaluation e) =>
            e.WfcFailed ? -1e9 : -(double)(e.VConn + e.VRiver + e.VMountain + e.VPresence);

        public static int Run(string root, string configPath)
        {
            var config = PilotConfig.Load(configPath);
            var tileset = TilesetLoader.LoadFile(Path.Combine(root, config.Tileset), out string tilesetName);
            var roles = new TileRoles(tileset);
            string outDir = Path.Combine(root, "results", config.Name);
            Directory.CreateDirectory(outDir);
            string commit = Git.Commit(root);

            var curve = new StringBuilder("seedBase,epoch,generations,bestFitness,meanFitness,bestVConn,bestVRiver,bestVMountain,bestVPresence,bestLongestValidRiver,bestLongestRiverLine,bestLargestMountain,feasibleInPop,seconds\n");
            var runs = new List<object>();
            var anchorOpts = new AnchorOptions { OppositeHalves = config.Anchors.OppositeHalves, MinDistance = config.Anchors.MinDistance };

            foreach (ulong seed in config.Seeds)
            {
                var anchors = AnchorSampler.Sample(seed, config.Size, config.Size, anchorOpts);
                var layout = MapLayout.Create(config.Size, config.Size, anchors, tileset.IndexOf("border"), tileset.IndexOf("grass"));
                var norm = config.Normalization == null ? null : new ViolationNormalization
                {
                    Conn = config.Normalization.Conn, River = config.Normalization.River,
                    Mountain = config.Normalization.Mountain, Presence = config.Normalization.Presence,
                    Cap = config.Normalization.Cap,
                };
                Func<MapEvaluation, double> fitness = norm == null ? Fitness : (e => -e.ViolationSum);
                var ga = new GeneticWfc(tileset, roles, layout, wfcSeed: seed, gaSeed: seed, config.Ga, fitness, norm,
                    PresenceRequirement.Default(config.Size));
                var sw = Stopwatch.StartNew();
                ga.Initialize();
                var initialBest = ga.Best;
                Log(curve, seed, ga, sw);

                while (ga.Generations + config.Ga.PopMin <= config.BudgetGenerations)
                {
                    ga.Step();
                    if (ga.Epoch % config.LogEveryEpochs == 0) Log(curve, seed, ga, sw);
                    if (config.StopAtFirstFeasible && ga.FirstFeasible != null) break;
                }
                if (ga.Epoch % config.LogEveryEpochs != 0) Log(curve, seed, ga, sw);
                sw.Stop();

                var best = ga.Best;
                var ff = ga.FirstFeasible;
                runs.Add(new
                {
                    seedBase = seed,
                    epochs = ga.Epoch,
                    generations = ga.Generations,
                    seconds = sw.Elapsed.TotalSeconds,
                    initialBest = new { fitness = initialBest.Fitness, vConn = initialBest.Evaluation.VConn, vRiver = initialBest.Evaluation.VRiver, vMountain = initialBest.Evaluation.VMountain },
                    finalBest = new { fitness = best.Fitness, vConn = best.Evaluation.VConn, vRiver = best.Evaluation.VRiver, vMountain = best.Evaluation.VMountain, vPresence = best.Evaluation.VPresence, longestValidRiver = best.Evaluation.LongestValidRiver, largestMountain = best.Evaluation.LargestMountain, feasible = best.Evaluation.Feasible },
                    firstFeasibleAtGeneration = ff?.Birth,
                    feasibleInFinalPopulation = ga.Population.Count(i => i.Evaluation.Feasible),
                });
                Console.WriteLine($"seed {seed}: {ga.Epoch} épocas, {ga.Generations} gerações, {sw.Elapsed.TotalSeconds:F1} s | " +
                                  $"melhor inicial {initialBest.Fitness:F3} → final {best.Fitness:F3} " +
                                  $"(conn {best.Evaluation.VConn}, rio {best.Evaluation.VRiver}, montanha {best.Evaluation.VMountain}, presença {best.Evaluation.VPresence}; maior rio válido {best.Evaluation.LongestValidRiver}, maior rio em linha {best.Evaluation.LongestRiverLine}, maior cadeia {best.Evaluation.LargestMountain}) | " +
                                  $"primeiro factível: {(ff == null ? "nenhum" : $"geração {ff.Birth}")}");

                // Melhor mapa da run: o próprio mapa avaliado do indivíduo (não regenerado a partir dos genes).
                var doc = MapDocumentFactory.FromTiles(tileset, layout, best.Tiles,
                    new MapMetadata { Group = "pilot", SeedBase = seed, WfcSeed = ga.WfcSeed, Config = config.Name, Tileset = tilesetName, Commit = commit },
                    new GeneratorInfo { Success = best.Tiles != null, FailureReason = best.Tiles != null ? "None" : "BacktrackLimit" });
                EvaluationExport.Apply(doc, best.Evaluation);
                MapDocumentJson.WriteFile(Path.Combine(outDir, $"best_seed{seed}.json"), doc);
            }

            File.WriteAllText(Path.Combine(outDir, "curve.csv"), curve.ToString());
            File.WriteAllText(Path.Combine(outDir, "summary.json"), JsonSerializer.Serialize(new
            {
                config = config.Name,
                configFile = Path.GetRelativePath(root, configPath).Replace('\\', '/'),
                tileset = tilesetName,
                commit,
                environment = Env.Describe(),
                fitness = config.Normalization == null ? "-(V_conn + V_river + V_mountain + V_presence), brutas, pesos iguais"
                                                       : "-(N_conn + N_river + N_mountain + N_presence), normalizadas (SPEC 3.1), pesos iguais",
                normalization = config.Normalization,
                ga = config.Ga,
                budgetGenerations = config.BudgetGenerations,
                runs,
            }, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
            Console.WriteLine($"Saída: {outDir}");
            return 0;
        }

        private static void Log(StringBuilder csv, ulong seed, GeneticWfc ga, Stopwatch sw)
        {
            var best = ga.Best;
            double mean = ga.Population.Average(i => i.Fitness);
            csv.Append(seed).Append(',').Append(ga.Epoch).Append(',').Append(ga.Generations).Append(',')
               .Append(best.Fitness).Append(',').Append(mean.ToString("F3")).Append(',')
               .Append(best.Evaluation.VConn).Append(',').Append(best.Evaluation.VRiver).Append(',').Append(best.Evaluation.VMountain).Append(',')
               .Append(best.Evaluation.VPresence).Append(',').Append(best.Evaluation.LongestValidRiver).Append(',').Append(best.Evaluation.LongestRiverLine).Append(',').Append(best.Evaluation.LargestMountain).Append(',')
               .Append(ga.Population.Count(i => i.Evaluation.Feasible)).Append(',').Append(sw.Elapsed.TotalSeconds.ToString("F2")).AppendLine();
        }
    }
}
