using System.Collections.Generic;
using UnityEngine;

namespace TccViewer
{
    /// <summary>Sobreposições de análise: caminho spawn→objetivo, marcadores e células em violação (requisito 4).</summary>
    public sealed class Overlays
    {
        public GameObject PathRoot, MarkersRoot, ViolationsRoot, LabelRoot;

        private static Material _unlit;

        public static readonly Dictionary<string, Color> ViolationColors = new Dictionary<string, Color>
        {
            { "river", new Color(0.95f, 0.15f, 0.15f) },
            { "mountain", new Color(1f, 0.1f, 0.85f) },
            { "conn", new Color(1f, 0.55f, 0f) },
            { "road", new Color(0f, 0.9f, 0.9f) },
        };

        public static string ViolationLabel(string key)
        {
            switch (key)
            {
                case "river": return "rio (ponta solta, anel, bloco 2×2)";
                case "mountain": return "montanha < 4 células";
                case "conn": return "obstáculo no percurso";
                case "road": return "fora da estrada / estrada solta";
                default: return key;
            }
        }

        public static Material Unlit(Color c)
        {
            if (_unlit == null)
            {
                Shader s = Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
                _unlit = new Material(s);
            }
            var m = new Material(_unlit) { color = c };
            return m;
        }

        public static Overlays Build(MapView v, Transform parent)
        {
            var o = new Overlays();
            float cs = v.CellSize;

            // caminho
            o.PathRoot = new GameObject("Caminho");
            o.PathRoot.transform.SetParent(parent, false);
            if (v.Map.Path.Count > 1)
            {
                var lr = o.PathRoot.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = v.Map.Path.Count;
                var pts = new Vector3[v.Map.Path.Count];
                for (int i = 0; i < pts.Length; i++) pts[i] = v.CellCenter(v.Map.Path[i].X, v.Map.Path[i].Y, 0.15f * cs);
                lr.SetPositions(pts);
                lr.widthMultiplier = 0.18f * cs;
                lr.numCornerVertices = 2;
                lr.sharedMaterial = Unlit(Color.white);
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // marcadores
            o.MarkersRoot = new GameObject("Marcadores");
            o.MarkersRoot.transform.SetParent(parent, false);
            Marker(v, v.Map.Spawn, new Color(1f, 0.85f, 0f), PrimitiveType.Cylinder, "Spawn", o.MarkersRoot.transform);
            Marker(v, v.Map.Goal, new Color(0.95f, 0.2f, 0.2f), PrimitiveType.Sphere, "Objetivo", o.MarkersRoot.transform);

            // violações
            o.ViolationsRoot = new GameObject("Violações");
            o.ViolationsRoot.transform.SetParent(parent, false);
            foreach (var kv in v.Map.ViolationCells)
            {
                Color c = ViolationColors.TryGetValue(kv.Key, out var cc) ? cc : Color.magenta;
                Material mat = Unlit(c);
                foreach (var cell in kv.Value)
                {
                    if (!v.InBounds(cell.X, cell.Y)) continue;
                    var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.Destroy(q.GetComponent<Collider>());
                    q.name = $"{kv.Key} {cell}";
                    q.transform.SetParent(o.ViolationsRoot.transform, false);
                    q.transform.position = v.CellCenter(cell.X, cell.Y, 0.08f * cs);
                    q.transform.localScale = new Vector3(0.7f * cs, 0.06f * cs, 0.7f * cs);
                    q.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
            return o;
        }

        private static void Marker(MapView v, Cell c, Color color, PrimitiveType shape, string name, Transform parent)
        {
            if (!v.InBounds(c.X, c.Y)) return;
            float cs = v.CellSize;
            var go = GameObject.CreatePrimitive(shape);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = v.CellCenter(c.X, c.Y, 0.35f * cs);
            go.transform.localScale = new Vector3(0.6f, shape == PrimitiveType.Cylinder ? 0.35f : 0.6f, 0.6f) * cs;
            go.GetComponent<Renderer>().sharedMaterial = Unlit(color);
            // haste alta para achar o marcador de longe
            var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(pole.GetComponent<Collider>());
            pole.name = name + " (haste)";
            pole.transform.SetParent(parent, false);
            pole.transform.position = v.CellCenter(c.X, c.Y, 2.2f * cs);
            pole.transform.localScale = new Vector3(0.08f, 2f, 0.08f) * cs;
            pole.GetComponent<Renderer>().sharedMaterial = Unlit(color);
        }

        /// <summary>Rótulo 3D acima do mapa (visão de comparação).</summary>
        public static GameObject Label(MapView v, string text, Transform parent)
        {
            var go = new GameObject("Rótulo " + text);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = f;
            go.GetComponent<MeshRenderer>().sharedMaterial = f.material;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.12f * v.CellSize * Mathf.Max(1f, v.W / 34f);
            tm.anchor = TextAnchor.LowerCenter;
            tm.color = Color.white;
            go.transform.position = v.Origin + new Vector3(v.W * v.CellSize * 0.5f, 4f * v.CellSize, (v.H + 1.5f) * v.CellSize);
            go.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            return go;
        }

        public void SetVisible(bool path, bool markers, bool violations)
        {
            if (PathRoot) PathRoot.SetActive(path);
            if (MarkersRoot) MarkersRoot.SetActive(markers);
            if (ViolationsRoot) ViolationsRoot.SetActive(violations);
        }
    }
}
