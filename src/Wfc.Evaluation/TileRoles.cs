using System;
using Wfc.Core.Tiles;

namespace Wfc.Evaluation
{
    /// <summary>
    /// Papel de cada módulo na avaliação, lido do tileset pelos nomes e categorias (SPEC 1).
    /// </summary>
    public sealed class TileRoles
    {
        /// <summary>Categorias da variedade no percurso (SPEC 4). border não conta.</summary>
        public static readonly string[] QualityCategories = { "plain", "relief", "water", "shore", "road" };

        public TileRoles(Tileset tileset, string river = "river", string lake = "lake", string mountain = "mountain", string border = "border")
        {
            Tileset = tileset ?? throw new ArgumentNullException(nameof(tileset));
            int n = tileset.Count;
            Navigable = new bool[n];
            IsRiver = new bool[n];
            IsLake = new bool[n];
            IsMountain = new bool[n];
            IsBorder = new bool[n];
            Category = new int[n];
            MoveCost = new int[n];
            IsRoad = new bool[n];
            for (int t = 0; t < n; t++)
            {
                var info = tileset[t];
                Navigable[t] = info.Navigable;
                MoveCost[t] = info.MoveCost;
                IsRoad[t] = info.Category == "road";
                IsRiver[t] = info.Name == river;
                IsLake[t] = info.Name == lake;
                IsMountain[t] = info.Name == mountain;
                IsBorder[t] = info.Name == border;
                Category[t] = Array.IndexOf(QualityCategories, info.Category);
            }
            if (Array.IndexOf(IsRiver, true) < 0 || Array.IndexOf(IsLake, true) < 0 ||
                Array.IndexOf(IsMountain, true) < 0 || Array.IndexOf(IsBorder, true) < 0)
                throw new ArgumentException("O tileset precisa ter os módulos river, lake, mountain e border.");
        }

        public Tileset Tileset { get; }
        public bool[] Navigable { get; }
        /// <summary>Custo de atravessar cada módulo no A* (1 = uniforme).</summary>
        public int[] MoveCost { get; }
        /// <summary>Módulos de estrada (categoria road: path e bridge) (D-045).</summary>
        public bool[] IsRoad { get; }
        public bool[] IsRiver { get; }
        public bool[] IsLake { get; }
        public bool[] IsMountain { get; }
        public bool[] IsBorder { get; }
        /// <summary>Índice em QualityCategories, ou −1 (border).</summary>
        public int[] Category { get; }
    }
}
