using Core.DI.Dependency;
using Core.Foundation.Tweening;
using Core.Services.Audio;
using Core.Services.Configurations.Audio;
using Toys.View;
using UnityEngine;

namespace Game.Workshop
{
    public enum BenchTool
    {
        None,
        Knife,
        Punch,
        Needle,
        Brush,
        Stamp,
    }

    /// <summary>
    /// Стол мастерской: камера, инструменты в руке, подсветка места работы, нить от последнего стежка к игле, звуки.
    /// Правила этапов здесь не живут — этапы пользуются столом.
    /// </summary>
    public class Workbench : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [Tooltip("Ракурсы: сверху на стол, на деталь в руках, на фигуру.")]
        [SerializeField] private Transform _tableView;
        [SerializeField] private Transform _handView;
        [SerializeField] private Transform _figureView;
        [Tooltip("Готовая игрушка, пока о ней говорят: снизу место под реплику.")]
        [SerializeField] private Transform _showView;
        [Tooltip("Между заказами: стол и полки целиком.")]
        [SerializeField] private Transform _roomView;
        [SerializeField] private Transform _shelfView;

        [Header("Anchors")]
        [Tooltip("Центр коврика — начало координат стола.")]
        [SerializeField] private Transform _table;
        [SerializeField] private Transform _hand;

        [Header("Tools: начало координат — рабочая точка")]
        [SerializeField] private Transform _knife;
        [SerializeField] private Transform _punch;
        [SerializeField] private Transform _needle;
        [SerializeField] private Transform _brush;
        [SerializeField] private Transform _stamp;

        [Header("Guides")]
        [Tooltip("Кольцо, отмечающее, куда вести или бить.")]
        [SerializeField] private Transform _marker;
        [SerializeField] private Material _threadFallback;
        [SerializeField] private Material _paper;
        [SerializeField] private Material _paperInvalid;
        [SerializeField] private Material _chalk;

        [Inject] private AudioService _audio;
        [Inject] private WorkshopCatalog _catalog;

        private readonly MeshBuffer _threadBuffer = new(1);
        private readonly Vector3[] _threadPath = new Vector3[14];
        private Mesh _threadMesh;
        private MeshRenderer _threadRenderer;
        private Transform _viewTarget;
        private bool _markerShown;

        public Camera Camera => _camera;
        public Transform Table => _table;
        public Transform Hand => _hand;
        public WorkshopCatalog Catalog => _catalog;
        public Material Paper => _paper;
        public Material PaperInvalid => _paperInvalid;
        public Material Chalk => _chalk;

        private void Awake()
        {
            _threadMesh = new Mesh { name = "Working Thread" };
            var thread = new GameObject("Working Thread");
            thread.transform.SetParent(transform, false);
            thread.AddComponent<MeshFilter>().sharedMesh = _threadMesh;
            _threadRenderer = thread.AddComponent<MeshRenderer>();
            _threadRenderer.sharedMaterial = _threadFallback;
            HideThread();
            Hold(BenchTool.None);
            _marker.gameObject.SetActive(false);
            LookAtTable(immediate: true);
        }

        private void OnDestroy()
        {
            if (_threadMesh != null)
                Destroy(_threadMesh);
        }

        private void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-5f * Time.deltaTime);
            _camera.transform.SetPositionAndRotation(
                Vector3.Lerp(_camera.transform.position, _viewTarget.position, k),
                Quaternion.Slerp(_camera.transform.rotation, _viewTarget.rotation, k));

            if (_markerShown)
                _marker.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 6f));
        }

        // --------------------------------------------------------------------
        #region Camera

        public void LookAtTable(bool immediate = false) => Look(_tableView, immediate);
        public void LookAtHand(bool immediate = false) => Look(_handView, immediate);
        public void LookAtFigure(bool immediate = false) => Look(_figureView, immediate);
        public void LookAtFinished(bool immediate = false) => Look(_showView, immediate);
        public void LookAtRoom(bool immediate = false) => Look(_roomView, immediate);
        public void LookAtShelf(bool immediate = false) => Look(_shelfView, immediate);

        private void Look(Transform view, bool immediate)
        {
            _viewTarget = view;
            if (immediate)
                _camera.transform.SetPositionAndRotation(view.position, view.rotation);
        }

        public Vector2 ToScreen(Vector3 world) => _camera.WorldToScreenPoint(world);

        /// <summary>Сколько пикселей занимает отрезок этой длины у точки world.</summary>
        public float PixelsAt(Vector3 world, float size)
        {
            Vector3 right = _camera.transform.right * size;
            return Vector2.Distance(ToScreen(world), ToScreen(world + right));
        }

        /// <summary>Точка под курсором на плоскости, проходящей через point.</summary>
        public Vector3 OnPlane(Vector2 screen, Vector3 point, Vector3 normal)
        {
            Ray ray = _camera.ScreenPointToRay(screen);
            return new Plane(normal, point).Raycast(ray, out float distance) ? ray.GetPoint(distance) : point;
        }

        /// <summary>Точка под курсором на столе, в координатах стола (XZ).</summary>
        public Vector2 OnTable(Vector2 screen)
        {
            Vector3 local = _table.InverseTransformPoint(OnPlane(screen, _table.position, _table.up));
            return new Vector2(local.x, local.z);
        }

        public Vector3 TablePoint(Vector2 table, float height = 0f) => _table.TransformPoint(table.x, height, table.y);

        #endregion

        // --------------------------------------------------------------------
        #region Tools

        /// <summary>Взять инструмент в руку; остальные убираются.</summary>
        public void Hold(BenchTool tool)
        {
            foreach (BenchTool item in new[] { BenchTool.Knife, BenchTool.Punch, BenchTool.Needle, BenchTool.Brush, BenchTool.Stamp })
                GetTool(item).gameObject.SetActive(item == tool);
        }

        public Transform GetTool(BenchTool tool) => tool switch
        {
            BenchTool.Knife => _knife,
            BenchTool.Punch => _punch,
            BenchTool.Needle => _needle,
            BenchTool.Brush => _brush,
            BenchTool.Stamp => _stamp,
            _ => null,
        };

        public void PlaceTool(BenchTool tool, Vector3 position, Quaternion rotation) =>
            GetTool(tool).SetPositionAndRotation(position, rotation);

        public void ShowMarker(Vector3 position, Vector3 normal)
        {
            _markerShown = true;
            _marker.gameObject.SetActive(true);
            _marker.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, normal));
        }

        public void HideMarker()
        {
            _markerShown = false;
            _marker.gameObject.SetActive(false);
        }

        /// <summary>Нить от последнего стежка к ушку иглы; slack — насколько провисает.</summary>
        public void ShowThread(Vector3 from, Vector3 to, Material material, float slack)
        {
            _threadRenderer.enabled = true;
            _threadRenderer.sharedMaterial = material;
            for (int i = 0; i < _threadPath.Length; i++)
            {
                float t = i / (_threadPath.Length - 1f);
                _threadPath[i] = Vector3.Lerp(from, to, t) + Vector3.down * (4f * t * (1f - t) * slack);
            }

            _threadBuffer.Clear();
            _threadBuffer.AddTube(0, _threadPath, _threadPath.Length, PartView.THREAD_RADIUS);
            _threadBuffer.Apply(_threadMesh);
        }

        public void HideThread() => _threadRenderer.enabled = false;

        #endregion

        // --------------------------------------------------------------------
        #region Sound

        public void Play(SfxId id, float volume = 1f, float pitch = 1f) => _audio.PlaySfx(id, volume, pitch);

        public SfxLoop CreateLoop(SfxId id) => new(_audio, id);

        #endregion

        /// <summary>Плавно перенести предмет.</summary>
        public static Tween Move(Transform item, Vector3 position, Quaternion rotation, float scale, float duration)
        {
            Vector3 fromPosition = item.position, fromScale = item.localScale;
            Quaternion fromRotation = item.rotation;
            return Tweens.Float(0f, 1f, duration, t =>
                {
                    item.SetPositionAndRotation(
                        Vector3.Lerp(fromPosition, position, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.4f),
                        Quaternion.Slerp(fromRotation, rotation, t));
                    item.localScale = Vector3.Lerp(fromScale, Vector3.one * scale, t);
                })
                .SetEase(Ease.InOutQuad)
                .SetLink(item);
        }
    }
}
