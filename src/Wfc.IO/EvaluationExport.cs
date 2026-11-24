using System.Collections.Generic;
using Wfc.Core.Layout;
using Wfc.Evaluation;

namespace Wfc.IO
{
    /// <summary>Copia uma avaliação para o documento de mapa (caminho, células em violação, métricas e violações).</summary>
    public static class EvaluationExport
    {
        public static void Apply(MapDocument doc, MapEvaluation e)
        {
            doc.Path = e.Path == null ? null : new List<GridPoint>(e.Path);
            doc.ViolationCells.Clear();
            if (e.ConnCells.Count > 0) doc.ViolationCells["conn"] = new List<GridPoint>(e.ConnCells);
            if (e.RiverCells.Count > 0) doc.ViolationCells["river"] = new List<GridPoint>(e.RiverCells);
            if (e.MountainCells.Count > 0) doc.ViolationCells["mountain"] = new List<GridPoint>(e.MountainCells);
            if (e.RoadCells.Count > 0) doc.ViolationCells["road"] = new List<GridPoint>(e.RoadCells);

            var v = doc.Metadata.Violations;
            v.Clear();
            v["V_wfc"] = e.VWfc;
            v["V_conn"] = e.VConn;
            v["V_river"] = e.VRiver;
            v["riverBadEndpoints"] = e.RiverBadEndpoints;
            v["riverEndpointGap"] = e.RiverEndpointGap;
            v["V_mountain"] = e.VMountain;
            v["V_presence"] = e.VPresence;
            v["V_road"] = e.VRoad;
            v["roadOffRoute"] = e.RoadOffRoute;
            v["roadOrphans"] = e.RoadOrphans;
            if (e.WfcFailed) return; // sem valores normalizados nem métricas: soma infinita (D-036)
            v["N_conn"] = e.NConn;
            v["N_river"] = e.NRiver;
            v["N_mountain"] = e.NMountain;
            v["N_presence"] = e.NPresence;
            v["N_road"] = e.NRoad;
            v["sum"] = e.ViolationSum;

            var m = doc.Metadata.Metrics;
            m.Clear();
            m["feasible"] = e.Feasible ? 1 : 0;
            m["connected"] = e.HasPath ? 1 : 0;
            if (!e.WfcFailed)
            {
                m["longestValidRiver"] = e.LongestValidRiver;
                m["longestRiverLine"] = e.LongestRiverLine;
                m["largestMountain"] = e.LargestMountain;
            }
            if (e.HasPath)
            {
                m["pathLength"] = e.PathLength;
                m["anchorDistance"] = e.AnchorDistance;
                m["Q_sinuosity"] = e.QSinuosity;
                m["Q_reach"] = e.QReach;
                m["Q_variety"] = e.QVariety;
            }
            if (e.Feasible) m["quality"] = e.Quality;
        }
    }
}
