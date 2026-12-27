using System.Collections.Generic;
using Core.Services.Configurations.Audio;
using Toys.Model;
using Toys.View;
using UnityEngine;

namespace Game.Workshop.Stages
{
    /// <summary>Отделка: окрасить торцы, посадить глаза и украшения, поставить клеймо. Порядок любой, закончить — кнопкой.</summary>
    public sealed class FinishStage : CraftStage
    {
        private const int EDGES = 0, ACCESSORIES = 1, STAMP = 2;
        private const int MAX_ACCESSORIES = 16;
        private const float STAMP_TIME = 0.16f;

        private static readonly string[] TabKeys = { "finish.edges", "finish.accessories", "finish.stamp" };

        private ToyView _toy;
        private float _yaw = 180f;
        private int _tab = ACCESSORIES;
        private DyeDefinition _dye;
        private AccessoryDefinition _accessory;
        private GameObject _preview;
        private AccessoryState _moved;
        private float _stamping = -1f;
        private string _stampPart;
        private Vector3 _stampPosition;
        private Quaternion _stampRotation;
        private float _brushSound;

        public override string Id => "finish";
        public override IReadOnlyList<string> Tabs => TabKeys;
        public override int Tab => _tab;

        public override IReadOnlyList<SupplyDefinition> Choices => _tab switch
        {
            EDGES => Session.Dyes,
            ACCESSORIES => Session.Accessories,
            _ => base.Choices,
        };

        public override SupplyDefinition Choice => _tab switch
        {
            EDGES => _dye,
            ACCESSORIES => _accessory,
            _ => null,
        };

        public override bool CanFinish => _toy != null && !IsDone;

        /// <summary>Игрушка на столе.</summary>
        public ToyView Toy => _toy;

        protected override void Enter()
        {
            Bench.LookAtFigure();
            _toy = ToyView.Create(Bench.Table, Session.Blueprint, Session.State, Bench.Catalog);
            _toy.transform.localPosition = new Vector3(0f, Session.Blueprint.GroundOffset, 0f);
            _toy.transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            Physics.SyncTransforms();
            _dye = Session.Dyes.Count > 0 ? Session.Dyes[0] : null;
            _accessory = Session.Accessories.Count > 0 ? Session.Accessories[0] : null;
            SelectTab(ACCESSORIES);
        }

        protected override void Exit()
        {
            Bench.Hold(BenchTool.None);
            ClearPreview();
            if (_toy != null)
                Object.Destroy(_toy.gameObject);
        }

        public override void SelectTab(int index)
        {
            _tab = index;
            ClearPreview();
            Bench.Hold(_tab switch
            {
                EDGES => BenchTool.Brush,
                STAMP => BenchTool.Stamp,
                _ => BenchTool.None,
            });
            SetHint("hint." + TabKeys[index]);
            NotifyChanged();
        }

        public override void Choose(SupplyDefinition supply)
        {
            if (supply is DyeDefinition dye)
                _dye = dye;
            if (supply is AccessoryDefinition accessory)
                _accessory = accessory;
            ClearPreview();
            NotifyChanged();
        }

        public override void Finish()
        {
            if (CanFinish)
                Complete();
        }

        public override void Tick(in PointerState pointer, float deltaTime)
        {
            if (IsDone)
                return;

            if (pointer.Orbit)
            {
                _yaw -= pointer.Delta.x * 0.4f;
                _toy.transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);
                Physics.SyncTransforms();
            }

            bool hit = _toy.Raycast(Bench.Camera.ScreenPointToRay(pointer.Position), out string part, out RaycastHit surface) && !pointer.OverUi;
            switch (_tab)
            {
                case EDGES:
                    Paint(pointer, hit, part, surface, deltaTime);
                    break;
                case ACCESSORIES:
                    Decorate(pointer, hit, part, surface);
                    break;
                case STAMP:
                    Stamp(pointer, hit, part, surface, deltaTime);
                    break;
            }
        }

        private Vector3 HandPoint(in PointerState pointer, bool hit, RaycastHit surface) => hit
            ? surface.point
            : Bench.OnPlane(pointer.Position, _toy.transform.position + Vector3.up - Bench.Camera.transform.forward * 1.2f, -Bench.Camera.transform.forward);

        // Кисть красит торец той части, по которой ведут.
        private void Paint(in PointerState pointer, bool hit, string part, RaycastHit surface, float deltaTime)
        {
            Vector3 toCamera = -Bench.Camera.transform.forward;
            Vector3 lean = (toCamera + new Vector3(0.5f, 0.6f, 0f)).normalized;
            Bench.PlaceTool(BenchTool.Brush, HandPoint(pointer, hit, surface) + (pointer.Pressed ? Vector3.zero : toCamera * 0.2f), Quaternion.LookRotation(lean, Vector3.up));
            _brushSound -= deltaTime;

            if (!pointer.Pressed || !hit || _dye == null)
                return;

            PartState state = Session.State.GetPart(part);
            if (state.EdgeDye == _dye.Id)
                return;

            state.EdgeDye = _dye.Id;
            _toy.RefreshMaterials(part);
            NotifyChanged();
            if (_brushSound <= 0f)
            {
                Bench.Play(SfxId.Craft_Dye);
                _brushSound = 0.12f;
            }
        }

        private void Decorate(in PointerState pointer, bool hit, string part, RaycastHit surface)
        {
            if (pointer.Down && hit && _moved == null)
            {
                AccessoryState existing = _toy.FindAccessory(surface.point, 0.16f);
                if (existing != null)
                {
                    // Уже пришитую деталь можно снять и переставить.
                    _moved = existing;
                    Choose(Bench.Catalog.GetAccessory(existing.Id));
                    _toy.RemoveAccessory(existing);
                    NotifyChanged();
                    Bench.Play(SfxId.Craft_Unpick, 0.7f);
                    return;
                }
            }

            if (_accessory == null)
                return;

            if (_preview == null)
                _preview = Object.Instantiate(_accessory.Prefab);

            Quaternion rotation = hit ? _toy.SurfaceRotation(surface.normal) : Quaternion.LookRotation(-Bench.Camera.transform.forward, Vector3.up);
            Vector3 hover = hit ? surface.normal * 0.05f : Vector3.zero;
            _preview.transform.SetPositionAndRotation(HandPoint(pointer, hit, surface) + hover, rotation);
            _preview.SetActive(!pointer.OverUi);

            bool place = _moved != null ? pointer.Up : pointer.Down;
            if (!place)
                return;

            _moved = null;
            if (!hit)
                return;
            if (Session.State.Accessories.Count >= MAX_ACCESSORIES)
            {
                Bench.Play(SfxId.UI_Error);
                return;
            }

            _toy.AddAccessory(_accessory.Id, part, surface.point, rotation);
            Bench.Play(SfxId.Craft_Accessory);
            SaveProgress();
            NotifyChanged();
        }

        private void Stamp(in PointerState pointer, bool hit, string part, RaycastHit surface, float deltaTime)
        {
            if (_stamping >= 0f)
            {
                _stamping += deltaTime;
                float lift = Mathf.Max(0f, 1f - _stamping / STAMP_TIME * 1.5f);
                Bench.PlaceTool(BenchTool.Stamp, _stampPosition + _stampRotation * Vector3.forward * (lift * 0.45f), _stampRotation);
                if (_stamping < STAMP_TIME)
                    return;

                _stamping = -1f;
                _toy.PlaceStamp(_stampPart, _stampPosition, _stampRotation);
                Bench.Play(SfxId.Craft_Stamp);
                SaveProgress();
                NotifyChanged();
                return;
            }

            Quaternion rotation = hit ? _toy.SurfaceRotation(surface.normal) : Quaternion.LookRotation(-Bench.Camera.transform.forward, Vector3.up);
            Bench.PlaceTool(BenchTool.Stamp, HandPoint(pointer, hit, surface) + rotation * Vector3.forward * 0.45f, rotation);
            if (!pointer.Down || !hit)
                return;

            _stampPart = part;
            _stampPosition = surface.point;
            _stampRotation = rotation;
            _stamping = 0f;
        }

        private void ClearPreview()
        {
            if (_preview != null)
                Object.Destroy(_preview);
            _preview = null;
            _moved = null;
        }

        public override bool Guide(in PointerState current, out PointerState next)
        {
            next = default;
            return false;
        }
    }
}
