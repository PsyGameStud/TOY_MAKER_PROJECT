using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Toys.View
{
    /// <summary>
    /// Краска на торце одной части. Край каждой половины поделён на участки, у каждого свой цвет;
    /// свежая краска темнее и блестит, потом высыхает.
    /// </summary>
    public sealed class EdgePaint : IDisposable
    {
        /// <summary>Участков на краю одной половины.</summary>
        public const int SIDE = 96;
        /// <summary>Участков у части: сначала лицо, потом спинка.</summary>
        public const int COUNT = SIDE * 2;

        private const float SOAK_SPEED = 16f;
        private const float DRY_TIME = 3.5f;
        private const float WET_GLOSS = 0.96f;
        private const float WET_SHADE = 0.72f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int GlossMap = Shader.PropertyToID("_MetallicGlossMap");

        private struct Cell
        {
            public Color Color, TargetColor;
            public Vector2 Gloss, TargetGloss;
            public float Amount, TargetAmount;
            public float Wet, Delay;
            public bool Active;
        }

        private readonly Cell[] _cells = new Cell[COUNT];
        private readonly Color32[] _colors = new Color32[COUNT];
        private readonly Color32[] _glosses = new Color32[COUNT];
        private readonly Texture2D _colorMap;
        private readonly Texture2D _glossMap;
        private bool _active = true;

        public Material Material { get; }

        /// <param name="template">Материал, который берёт цвет и блеск из текстур.</param>
        public EdgePaint(Material template)
        {
            _colorMap = CreateMap("Edge Color", false);
            _glossMap = CreateMap("Edge Gloss", true);
            Material = new Material(template);
            Material.SetTexture(BaseMap, _colorMap);
            Material.SetTexture(GlossMap, _glossMap);
        }

        /// <summary>Сухой цвет без перехода.</summary>
        /// <param name="dyed">false — это цвет некрашеной кожи.</param>
        public void Set(int index, Material dye, bool dyed)
        {
            ref Cell cell = ref _cells[index];
            Target(ref cell, dye);
            cell.Amount = cell.TargetAmount = dyed ? 1f : 0f;
            cell.Color = cell.TargetColor;
            cell.Gloss = cell.TargetGloss;
            cell.Wet = cell.Delay = 0f;
            cell.Active = _active = true;
        }

        /// <summary>Мазок: цвет впитывается за доли секунды, блеск сохнет дольше.</summary>
        /// <param name="delay">Через сколько секунд краска дотечёт до участка.</param>
        public void Brush(int index, Material dye, float delay = 0f)
        {
            ref Cell cell = ref _cells[index];
            Target(ref cell, dye);
            cell.TargetAmount = 1f;
            cell.Delay = delay;
            if (delay <= 0f)
                cell.Wet = 1f;
            cell.Active = _active = true;
        }

        /// <summary>Сколько краски у места края: 0 — сухая кожа, 1 — окрашено.</summary>
        /// <param name="at">Место в участках от начала края.</param>
        public float GetAmount(int side, float at)
        {
            at -= 0.5f;
            int cell = Mathf.FloorToInt(at);
            float a = _cells[side * SIDE + (cell + SIDE) % SIDE].Amount, b = _cells[side * SIDE + (cell + 1) % SIDE].Amount;
            return Mathf.Lerp(a, b, at - cell);
        }

        /// <returns>Краска ещё меняется.</returns>
        public bool Tick(float deltaTime)
        {
            if (!_active)
                return false;

            _active = false;
            float soak = 1f - Mathf.Exp(-SOAK_SPEED * deltaTime);
            for (int i = 0; i < COUNT; i++)
            {
                ref Cell cell = ref _cells[i];
                if (!cell.Active)
                    continue;

                if (cell.Delay > 0f)
                {
                    cell.Delay -= deltaTime;
                    if (cell.Delay <= 0f)
                        cell.Wet = 1f;
                }
                else
                {
                    cell.Color = Color.Lerp(cell.Color, cell.TargetColor, soak);
                    cell.Gloss = Vector2.Lerp(cell.Gloss, cell.TargetGloss, soak);
                    cell.Amount = Mathf.Lerp(cell.Amount, cell.TargetAmount, soak);
                    cell.Wet = Mathf.Max(0f, cell.Wet - deltaTime / DRY_TIME);
                    if (cell.Wet <= 0f)
                    {
                        cell.Color = cell.TargetColor;
                        cell.Gloss = cell.TargetGloss;
                        cell.Amount = cell.TargetAmount;
                        cell.Active = false;
                    }
                }

                float wet = Mathf.SmoothStep(0f, 1f, cell.Wet);
                Color color = cell.Color * Mathf.Lerp(1f, WET_SHADE, wet);
                color.a = 1f;
                _colors[i] = color;
                _glosses[i] = new Color(cell.Gloss.x, 0f, 0f, Mathf.Lerp(cell.Gloss.y, WET_GLOSS, wet));
                _active |= cell.Active;
            }

            Upload(_colorMap, _colors);
            Upload(_glossMap, _glosses);
            return true;
        }

        public void Dispose()
        {
            Object.Destroy(Material);
            Object.Destroy(_colorMap);
            Object.Destroy(_glossMap);
        }

        private static void Target(ref Cell cell, Material dye)
        {
            cell.TargetColor = dye.GetColor(BaseColor);
            cell.TargetGloss = new Vector2(dye.GetFloat(Metallic), dye.GetFloat(Smoothness));
        }

        // Строка на половину, вдоль края текстура замкнута.
        private static Texture2D CreateMap(string name, bool linear) => new(SIDE, 2, TextureFormat.RGBA32, false, linear)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp,
        };

        private static void Upload(Texture2D map, Color32[] pixels)
        {
            map.SetPixels32(pixels);
            map.Apply(false);
        }
    }
}
