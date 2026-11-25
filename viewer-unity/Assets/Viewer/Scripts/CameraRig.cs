using UnityEngine;

namespace TccViewer
{
    /// <summary>
    /// Navegação (requisito 3): modo voo (câmera livre) e modo a pé (primeira pessoa com gravidade e colisão,
    /// sem entrar em células não navegáveis). Tab alterna. Também a vista de cima ortográfica.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public enum Mode { Fly, Walk }

        public Mode CurrentMode { get; private set; } = Mode.Fly;
        public bool Ortho { get; private set; }
        public float FlySpeed = 8f;
        public float LookSensitivity = 0.12f;
        public float WalkSpeed = 3f;
        public float JumpSpeed = 4.5f;
        public float Gravity = -20f;

        private Camera _cam;
        private CharacterController _cc;
        private Transform _body;
        private float _yaw, _pitch, _vy;
        private MapView _view;

        public Camera Cam => _cam;

        public void Init(Camera cam)
        {
            _cam = cam;
            _body = new GameObject("Jogador").transform;
            _cc = _body.gameObject.AddComponent<CharacterController>();
            _cc.height = 0.9f;
            _cc.radius = 0.2f;
            _cc.center = new Vector3(0, 0.45f, 0);
            _cc.stepOffset = 0.3f;
            _cc.slopeLimit = 50f;
            _body.gameObject.SetActive(false);
        }

        public void SetMap(MapView v) => _view = v;

        /// <summary>Visão geral: de cima e um pouco ao sul, olhando para o centro.</summary>
        public void Overview(Bounds b)
        {
            SetOrtho(false);
            ToFly();
            float size = Mathf.Max(b.size.x, b.size.z);
            Vector3 pos = b.center + new Vector3(0f, size * 0.85f, -size * 0.75f);
            _cam.transform.SetParent(null);
            _cam.transform.position = pos;
            _cam.transform.LookAt(b.center);
            var e = _cam.transform.eulerAngles;
            _pitch = e.x > 180 ? e.x - 360 : e.x;
            _yaw = e.y;
        }

        public void TopView(Bounds b, float aspect)
        {
            ToFly();
            SetOrtho(true);
            _cam.transform.SetParent(null);
            _cam.transform.position = b.center + Vector3.up * 200f;
            _cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float half = Mathf.Max(b.size.z * 0.5f, b.size.x * 0.5f / Mathf.Max(aspect, 0.01f));
            _cam.orthographicSize = half * 1.03f;
        }

        public void SetOrtho(bool on)
        {
            Ortho = on;
            _cam.orthographic = on;
            _cam.farClipPlane = on ? 1000f : 2000f;
        }

        public void ToggleMode()
        {
            if (CurrentMode == Mode.Fly) ToWalk(); else ToFly();
        }

        public void ToWalk()
        {
            if (_view == null) return;
            SetOrtho(false);
            CurrentMode = Mode.Walk;
            _body.gameObject.SetActive(true);
            _cc.enabled = false;
            Cell s = _view.Map.Spawn;
            _body.position = _view.CellCenter(s.X, s.Y, 0.6f * _view.CellSize);
            _cc.enabled = true;
            _vy = 0;
            _cam.transform.SetParent(_body, false);
            _cam.transform.localPosition = new Vector3(0, 0.8f, 0);
            Cell g = _view.Map.Goal;
            Vector3 to = _view.CellCenter(g.X, g.Y) - _body.position; to.y = 0;
            _yaw = to.sqrMagnitude > 0.001f ? Quaternion.LookRotation(to).eulerAngles.y : 0f;
            _pitch = 0;
            _cam.transform.localRotation = Quaternion.Euler(_pitch, 0, 0);
            _body.rotation = Quaternion.Euler(0, _yaw, 0);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void ToFly()
        {
            if (CurrentMode == Mode.Walk)
            {
                Vector3 p = _cam.transform.position;
                Quaternion r = _cam.transform.rotation;
                _cam.transform.SetParent(null);
                _cam.transform.SetPositionAndRotation(p, r);
                _body.gameObject.SetActive(false);
            }
            CurrentMode = Mode.Fly;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (_cam == null) return;
            if (CurrentMode == Mode.Walk && ViewerInput.Down(KeyCode.Escape))
            {
                bool locked = Cursor.lockState == CursorLockMode.Locked;
                Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = locked;
            }
            if (Ortho) { OrthoPan(); return; }
            if (CurrentMode == Mode.Fly) Fly(); else Walk();
        }

        private void Look(bool active)
        {
            if (!active) return;
            Vector2 d = ViewerInput.MouseDelta * LookSensitivity;
            _yaw += d.x;
            _pitch = Mathf.Clamp(_pitch - d.y, -89f, 89f);
        }

        private void Fly()
        {
            Look(ViewerInput.RightMouse);
            _cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0);
            FlySpeed = Mathf.Clamp(FlySpeed * Mathf.Pow(1.15f, ViewerInput.Scroll), 0.5f, 200f);
            float sp = FlySpeed * (ViewerInput.Held(KeyCode.LeftShift) ? 3f : 1f) * Time.unscaledDeltaTime;
            Vector3 m = Vector3.zero;
            if (ViewerInput.Held(KeyCode.W)) m += _cam.transform.forward;
            if (ViewerInput.Held(KeyCode.S)) m -= _cam.transform.forward;
            if (ViewerInput.Held(KeyCode.D)) m += _cam.transform.right;
            if (ViewerInput.Held(KeyCode.A)) m -= _cam.transform.right;
            if (ViewerInput.Held(KeyCode.E)) m += Vector3.up;
            if (ViewerInput.Held(KeyCode.Q)) m -= Vector3.up;
            _cam.transform.position += m * sp;
        }

        private void OrthoPan()
        {
            float sp = _cam.orthographicSize * 1.2f * Time.unscaledDeltaTime;
            Vector3 m = Vector3.zero;
            if (ViewerInput.Held(KeyCode.W)) m += Vector3.forward;
            if (ViewerInput.Held(KeyCode.S)) m += Vector3.back;
            if (ViewerInput.Held(KeyCode.D)) m += Vector3.right;
            if (ViewerInput.Held(KeyCode.A)) m += Vector3.left;
            _cam.transform.position += m * sp;
            _cam.orthographicSize = Mathf.Clamp(_cam.orthographicSize * Mathf.Pow(0.9f, ViewerInput.Scroll), 1f, 500f);
        }

        private void Walk()
        {
            Look(Cursor.lockState == CursorLockMode.Locked);
            _body.rotation = Quaternion.Euler(0, _yaw, 0);
            _cam.transform.localRotation = Quaternion.Euler(_pitch, 0, 0);

            Vector3 wish = Vector3.zero;
            if (ViewerInput.Held(KeyCode.W)) wish += _body.forward;
            if (ViewerInput.Held(KeyCode.S)) wish -= _body.forward;
            if (ViewerInput.Held(KeyCode.D)) wish += _body.right;
            if (ViewerInput.Held(KeyCode.A)) wish -= _body.right;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            Vector3 step = wish * WalkSpeed * (ViewerInput.Held(KeyCode.LeftShift) ? 2f : 1f) * Time.deltaTime;

            // não entra em célula não navegável (água, montanha, borda): bloqueia cada eixo separadamente
            float probe = _cc.radius + 0.05f;
            if (Blocked(_body.position + new Vector3(step.x + Mathf.Sign(step.x) * probe, 0, 0))) step.x = 0;
            if (Blocked(_body.position + new Vector3(0, 0, step.z + Mathf.Sign(step.z) * probe))) step.z = 0;

            if (_cc.isGrounded)
            {
                _vy = -1f;
                if (ViewerInput.Down(KeyCode.Space)) _vy = JumpSpeed;
            }
            _vy += Gravity * Time.deltaTime;
            step.y = _vy * Time.deltaTime;
            _cc.Move(step);

            // caiu do mapa: volta ao spawn
            if (_body.position.y < _view.Origin.y - 50f) ToWalk();
        }

        private bool Blocked(Vector3 p)
        {
            _view.WorldToCell(p, out int x, out int y);
            return !_view.InBounds(x, y) || !_view.Walkable[y, x];
        }
    }
}
