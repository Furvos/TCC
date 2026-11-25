using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TccViewer
{
    /// <summary>
    /// Aplicação do visualizador: carrega mapas (schemaVersion 1), monta terreno e overlays,
    /// HUD em IMGUI, comparação G1 × G2 × G3 e exportação de capturas.
    /// Inicializa sozinha ao dar Play em qualquer cena (não precisa configurar nada na cena).
    /// </summary>
    public sealed class ViewerApp : MonoBehaviour
    {
        private const string PrefFolder = "tcc.folder";
        private static readonly string[] GroupOrder = { "G1", "G2", "G3", "GA1", "G4" };

        private BiomeConfig _cfg;
        private Material _terrainMat;
        private CameraRig _rig;
        private Transform _worldRoot;

        private string _folder = "";
        private string _folderField = "";
        private List<string> _files = new List<string>();
        private int _index = -1;
        private DateTime _currentStamp;
        private float _nextPoll;

        private readonly List<(MapView view, Overlays ov)> _shown = new List<(MapView, Overlays)>();
        private MapData _current;
        private string _error = "";
        private string _status = "";
        private double _lastBuildMs;

        private bool _showPath = true, _showMarkers = true, _showViolations = true, _showHud = true;
        private bool _blockMode, _compare;
        private Vector2 _listScroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<ViewerApp>() != null) return;
            new GameObject("TCC Viewer").AddComponent<ViewerApp>();
        }

        private void Awake()
        {
            var asset = Resources.Load<BiomeConfig>("BiomeConfig");
            _cfg = asset != null ? Instantiate(asset) : BiomeConfig.CreateDefault(); // cópia: ajustes em runtime não alteram o asset

            Shader sh = Shader.Find("TccViewer/VertexColorLit");
            if (sh == null)
            {
                _error = "Shader TccViewer/VertexColorLit não encontrado — usando Standard (sem cores por bioma).";
                sh = Shader.Find("Standard");
            }
            _terrainMat = new Material(sh);

            if (FindAnyObjectByType<Light>() == null)
            {
                var l = new GameObject("Sol").AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.1f;
                l.shadows = LightShadows.Soft;
                l.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.68f, 0.82f);
            cam.nearClipPlane = 0.05f;
            _rig = gameObject.AddComponent<CameraRig>();
            _rig.Init(cam);

            _worldRoot = new GameObject("Mundo").transform;

            string def = Path.Combine(Application.streamingAssetsPath, "samples");
            _folder = PlayerPrefs.GetString(PrefFolder, def);
            if (!Directory.Exists(_folder)) _folder = def;
            _folderField = _folder;
            RefreshList();
            if (_files.Count > 0) LoadIndex(0);
            else _error = $"Nenhum mapa .json em {_folder}";
        }

        // ---------- lista de arquivos ----------

        private void RefreshList()
        {
            string cur = _index >= 0 && _index < _files.Count ? _files[_index] : null;
            _files = Directory.Exists(_folder)
                ? Directory.GetFiles(_folder, "*.json", SearchOption.AllDirectories)
                    .Where(f => Path.GetFileName(f).IndexOf("schema", StringComparison.OrdinalIgnoreCase) < 0)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList()
                : new List<string>();
            _index = cur != null ? _files.IndexOf(cur) : -1;
        }

        private void SetFolder(string folder)
        {
            folder = folder.Trim().Trim('"');
            if (!Directory.Exists(folder)) { _error = $"Pasta não encontrada: {folder}"; return; }
            _folder = folder;
            PlayerPrefs.SetString(PrefFolder, folder);
            PlayerPrefs.Save();
            _index = -1;
            RefreshList();
            if (_files.Count > 0) LoadIndex(0); else { Clear(); _error = $"Nenhum mapa .json em {folder}"; }
        }

        private string Rel(string f) => f.StartsWith(_folder) ? f.Substring(_folder.Length).TrimStart('/', '\\') : Path.GetFileName(f);

        // ---------- carga e construção ----------

        private void Clear()
        {
            foreach (Transform c in _worldRoot) Destroy(c.gameObject);
            _shown.Clear();
        }

        private void LoadIndex(int i)
        {
            if (_files.Count == 0) return;
            _index = (i % _files.Count + _files.Count) % _files.Count;
            string f = _files[_index];
            try
            {
                var sw = Stopwatch.StartNew();
                MapData m = MapData.Load(f);
                _current = m;
                _currentStamp = File.GetLastWriteTimeUtc(f);
                _error = "";
                Rebuild(resetCamera: true);
                sw.Stop();
                _lastBuildMs = sw.Elapsed.TotalMilliseconds;
                _status = $"Carregado em {_lastBuildMs:0} ms";
            }
            catch (Exception e)
            {
                Clear();
                _current = null;
                _error = $"{Rel(f)}: {e.Message}";
                Debug.LogWarning(e);
            }
        }

        private void Rebuild(bool resetCamera)
        {
            Clear();
            if (_current == null) return;
            var maps = new List<MapData> { _current };
            if (_compare) maps = CompareSet(_current);

            float x = 0f;
            foreach (MapData m in maps)
            {
                var root = new GameObject($"{m.Group} seed {m.SeedBase}").transform;
                root.SetParent(_worldRoot, false);
                var v = new MapView(m, _cfg, new Vector3(x, 0f, 0f)) { BlockMode = _blockMode };
                TerrainBuilder.Build(v, _terrainMat, root);
                Overlays ov = Overlays.Build(v, root);
                ov.SetVisible(_showPath, _showMarkers, _showViolations);
                if (_compare) Overlays.Label(v, $"{m.Group}  {(m.Feasible ? "factível" : "infactível")}", root);
                _shown.Add((v, ov));
                x += (m.Width + 4) * _cfg.cellSize;
            }
            _rig.SetMap(_shown[0].view);
            if (resetCamera || _rig.CurrentMode == CameraRig.Mode.Fly && !_rig.Ortho) _rig.Overview(WorldBounds());
            else if (_rig.CurrentMode == CameraRig.Mode.Walk) _rig.ToWalk();
        }

        /// <summary>Mesmos seed e tamanho, um mapa por grupo (o atual entra no lugar do seu grupo).</summary>
        private List<MapData> CompareSet(MapData cur)
        {
            var byGroup = new Dictionary<string, MapData> { [cur.Group] = cur };
            foreach (string f in _files)
            {
                if (f == cur.FilePath) continue;
                try
                {
                    // filtro barato pelo nome antes de ler o JSON inteiro
                    if (!Path.GetFileName(f).Contains(cur.SeedBase.ToString())) continue;
                    MapData m = MapData.Load(f);
                    if (m.SeedBase != cur.SeedBase || m.Width != cur.Width || m.Height != cur.Height) continue;
                    if (f.Contains("snapshots")) continue;
                    if (!byGroup.ContainsKey(m.Group)) byGroup[m.Group] = m;
                }
                catch { /* arquivos inválidos são ignorados na comparação */ }
            }
            return byGroup.Values
                .OrderBy(m => { int k = Array.IndexOf(GroupOrder, m.Group); return k < 0 ? 99 : k; })
                .ThenBy(m => m.Group).ToList();
        }

        private Bounds WorldBounds()
        {
            var b = new Bounds(_shown[0].view.Center, Vector3.zero);
            foreach (var (v, _) in _shown)
            {
                b.Encapsulate(v.Origin);
                b.Encapsulate(v.Origin + new Vector3(v.W * v.CellSize, 0f, v.H * v.CellSize));
            }
            return b;
        }

        // ---------- loop ----------

        private void Update()
        {
            if (Time.unscaledTime > _nextPoll)
            {
                _nextPoll = Time.unscaledTime + 2f;
                int before = _files.Count;
                RefreshList();
                if (_index >= 0 && _index < _files.Count && File.GetLastWriteTimeUtc(_files[_index]) != _currentStamp)
                    LoadIndex(_index); // arquivo atual mudou no disco → recarrega
                else if (_index < 0 && _files.Count > 0 && before == 0) LoadIndex(0);
            }

            if (_typing) return;
            if (ViewerInput.Down(KeyCode.PageDown)) LoadIndex(_index + 1);
            if (ViewerInput.Down(KeyCode.PageUp)) LoadIndex(_index - 1);
            if (ViewerInput.Down(KeyCode.R)) { RefreshList(); LoadIndex(Math.Max(_index, 0)); }
            if (ViewerInput.Down(KeyCode.Tab) && _shown.Count > 0) _rig.ToggleMode();
            if (ViewerInput.Down(KeyCode.P)) { _showPath = !_showPath; ApplyOverlays(); }
            if (ViewerInput.Down(KeyCode.M)) { _showMarkers = !_showMarkers; ApplyOverlays(); }
            if (ViewerInput.Down(KeyCode.V)) { _showViolations = !_showViolations; ApplyOverlays(); }
            if (ViewerInput.Down(KeyCode.H)) _showHud = !_showHud;
            if (ViewerInput.Down(KeyCode.B)) { _blockMode = !_blockMode; Rebuild(false); }
            if (ViewerInput.Down(KeyCode.LeftBracket) && !_blockMode) { _cfg.smoothingPasses = Math.Max(0, _cfg.smoothingPasses - 1); Rebuild(false); }
            if (ViewerInput.Down(KeyCode.RightBracket) && !_blockMode) { _cfg.smoothingPasses = Math.Min(12, _cfg.smoothingPasses + 1); Rebuild(false); }
            if (ViewerInput.Down(KeyCode.C)) { _compare = !_compare; Rebuild(true); }
            if (ViewerInput.Down(KeyCode.O) && _shown.Count > 0)
            {
                if (_rig.Ortho) _rig.Overview(WorldBounds());
                else _rig.TopView(WorldBounds(), _rig.Cam.aspect);
            }
            if (ViewerInput.Down(KeyCode.F12)) StartCoroutine(Capture(false));
            if (ViewerInput.Down(KeyCode.K) && _shown.Count > 0) StartCoroutine(Capture(true));
        }

        private void ApplyOverlays()
        {
            foreach (var (_, ov) in _shown) ov.SetVisible(_showPath, _showMarkers, _showViolations);
        }

        // ---------- exportação ----------

        private string ShotDir()
        {
            string d = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Screenshots");
            Directory.CreateDirectory(d);
            return d;
        }

        private string ShotName(string kind)
        {
            string baseName = _current != null ? Path.GetFileNameWithoutExtension(_current.FilePath) : "viewer";
            if (_compare) baseName = $"comparacao_{_current?.SeedBase}_{_current?.Width}";
            return Path.Combine(ShotDir(), $"{baseName}_{kind}_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        }

        /// <summary>
        /// F12: captura da vista atual em 4× a resolução da janela.
        /// K: vista de cima ortográfica padronizada (sem HUD, câmera enquadrando o(s) mapa(s)), 4×, e volta à vista anterior.
        /// </summary>
        private System.Collections.IEnumerator Capture(bool standardTop)
        {
            bool hud = _showHud;
            _showHud = false;
            Vector3 p = _rig.Cam.transform.position;
            Quaternion r = _rig.Cam.transform.rotation;
            bool wasOrtho = _rig.Ortho;
            float os = _rig.Cam.orthographicSize;
            CameraRig.Mode mode = _rig.CurrentMode;
            if (standardTop) _rig.TopView(WorldBounds(), _rig.Cam.aspect);
            yield return new WaitForEndOfFrame();
            string path = ShotName(standardTop ? "topo" : "vista");
            ScreenCapture.CaptureScreenshot(path, 4);
            yield return null;
            yield return null;
            if (standardTop)
            {
                if (mode == CameraRig.Mode.Walk) _rig.ToWalk();
                else
                {
                    _rig.SetOrtho(wasOrtho);
                    _rig.Cam.orthographicSize = os;
                    _rig.Cam.transform.SetPositionAndRotation(p, r);
                }
            }
            _showHud = hud;
            _status = $"Captura salva: {path}";
            Debug.Log(_status);
        }

        // ---------- HUD ----------

        private bool _typing;
        private GUIStyle _box, _red, _small;

        private void OnGUI()
        {
            if (!_showHud) return;
            if (_box == null)
            {
                _box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, richText = true, wordWrap = true, fontSize = 13 };
                _red = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true, fontSize = 13 };
                _red.normal.textColor = new Color(1f, 0.45f, 0.4f);
                _small = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true, wordWrap = true };
            }

            // painel esquerdo: pasta e arquivos
            GUILayout.BeginArea(new Rect(10, 10, 330, Screen.height - 20), GUI.skin.box);
            GUILayout.Label("<b>Pasta de mapas</b>", _small);
            GUI.SetNextControlName("folder");
            _folderField = GUILayout.TextField(_folderField);
            _typing = GUI.GetNameOfFocusedControl() == "folder";
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Abrir pasta")) { SetFolder(_folderField); GUI.FocusControl(null); }
            if (GUILayout.Button("Exemplos")) { _folderField = Path.Combine(Application.streamingAssetsPath, "samples"); SetFolder(_folderField); }
            GUILayout.EndHorizontal();
            GUILayout.Label($"{_files.Count} mapa(s) — PgUp/PgDn alterna", _small);
            _listScroll = GUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < _files.Count; i++)
            {
                string label = Rel(_files[i]);
                if (i == _index) label = $"<b>▶ {label}</b>";
                if (GUILayout.Button(label, _small)) LoadIndex(i);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // painel direito: informações do mapa
            var sb = new StringBuilder();
            if (_current != null)
            {
                MapData m = _current;
                sb.AppendLine($"<b>{Path.GetFileName(m.FilePath)}</b>");
                sb.AppendLine($"Grupo: <b>{m.Group}</b>   Config: {m.Config}");
                sb.AppendLine($"Seed base: {m.SeedBase}   Seed WFC: {m.WfcSeed}");
                sb.AppendLine($"Tamanho: {m.Width}×{m.Height} (interior {m.InteriorSize}×{m.InteriorSize})");
                sb.AppendLine(m.Feasible ? "<color=#7CFC7C><b>FACTÍVEL</b></color>" : "<color=#FF7A6E><b>INFACTÍVEL</b></color>");
                if (!m.GeneratorSuccess) sb.AppendLine("<color=#FF7A6E>WFC falhou (contradição)</color>");
                sb.AppendLine("\n<b>Violações</b>");
                foreach (var kv in m.Violations.OrderBy(k => k.Key))
                    sb.AppendLine($"  {kv.Key}: {Fmt(kv.Value)}");
                sb.AppendLine("\n<b>Métricas</b>");
                foreach (var kv in m.Metrics.Where(k => k.Key != "feasible").OrderBy(k => k.Key))
                    sb.AppendLine($"  {kv.Key}: {Fmt(kv.Value)}");
                if (_compare) sb.AppendLine($"\n<b>Comparação:</b> {string.Join(" × ", _shown.Select(s => s.view.Map.Group))}");
            }
            sb.AppendLine($"\nModo: {(_rig.Ortho ? "topo ortográfico" : _rig.CurrentMode == CameraRig.Mode.Fly ? "voo" : "a pé")}   Terreno: {(_blockMode ? "blocos" : $"contínuo ({_cfg.smoothingPasses} passes)")}");
            if (_status != "") sb.AppendLine(_status);
            float w = 340;
            GUILayout.BeginArea(new Rect(Screen.width - w - 10, 10, w, Screen.height - 20));
            GUILayout.Box(sb.ToString(), _box);
            if (_error != "") GUILayout.Label(_error, _red);
            GUILayout.Box(Help, _box);
            GUILayout.EndArea();
        }

        private static string Fmt(double v) => Math.Abs(v - Math.Round(v)) < 1e-9 ? ((long)Math.Round(v)).ToString("N0", new System.Globalization.CultureInfo("pt-BR")) : v.ToString("0.000", new System.Globalization.CultureInfo("pt-BR"));

        private const string Help =
            "<b>Teclas</b>\n" +
            "Tab voo ↔ a pé · O topo ortográfico\n" +
            "Voo: botão direito olha · WASD · Q/E desce/sobe · Shift rápido · roda velocidade\n" +
            "A pé: mouse olha · WASD · Espaço pula · Esc solta o cursor\n" +
            "P caminho · M marcadores · V violações · H HUD\n" +
            "B blocos/contínuo · [ ] suavização\n" +
            "C comparar G1×G2×G3 (mesmo seed)\n" +
            "F12 captura 4× · K topo padronizado 4× · R recarregar";
    }
}
