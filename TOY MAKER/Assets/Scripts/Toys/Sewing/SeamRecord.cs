using System;
using UnityEngine;

namespace Toys.Sewing
{
    /// <summary>Как сшит шов. Хранится вместе с игрушкой: неровности остаются видны навсегда.</summary>
    [Serializable]
    public sealed class SeamRecord
    {
        /// <summary>Смещение каждого стежка, -1..1.</summary>
        public float[] Offsets = Array.Empty<float>();
        public float Evenness = 1f;
        public float Overtight;

        public bool IsSewn => Offsets.Length > 0;

        /// <summary>Качество шва 0..1: ровность, немного портится от перетяжки.</summary>
        public float Quality => Mathf.Clamp01(Evenness - Overtight * 0.35f);
    }
}
