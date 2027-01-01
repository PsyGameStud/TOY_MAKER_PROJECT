using System;
using System.Collections.Generic;
using Toys.Sewing;
using UnityEngine;

namespace Toys.Model
{
    /// <summary>Всё, что игрок сделал с игрушкой. По этим данным она собирается заново — на полке, у клиента, после загрузки.</summary>
    [Serializable]
    public class ToyState
    {
        public string Blueprint;
        public string Thread;
        public List<PatternState> Patterns = new();
        public List<PartState> Parts = new();
        public List<AccessoryState> Accessories = new();
        public StampState Stamp = new();

        public PatternState GetPattern(string id)
        {
            PatternState state = Patterns.Find(pattern => pattern.Id == id);
            if (state == null)
                Patterns.Add(state = new PatternState { Id = id });
            return state;
        }

        public PartState GetPart(string id)
        {
            PartState state = Parts.Find(part => part.Id == id);
            if (state == null)
                Parts.Add(state = new PartState { Id = id });
            return state;
        }

        /// <summary>Качество работы 0..1 — среднее по всем швам.</summary>
        public float Quality
        {
            get
            {
                float sum = 0f;
                int count = 0;
                foreach (PartState part in Parts)
                {
                    if (part.Seam.IsSewn)
                    {
                        sum += part.Seam.Quality;
                        count++;
                    }

                    if (part.Joint.IsSewn)
                    {
                        sum += part.Joint.Quality;
                        count++;
                    }
                }

                return count > 0 ? sum / count : 0f;
            }
        }
    }

    [Serializable]
    public class PatternState
    {
        public string Id;
        public string Leather;
        /// <summary>Насколько мимо разметки пробиты отверстия, -1..1.</summary>
        public float[] Holes = Array.Empty<float>();
    }

    [Serializable]
    public class PartState
    {
        public string Id;
        /// <summary>Краска всего торца; пусто — торец не окрашен или окрашен не целиком.</summary>
        public string EdgeDye;
        /// <summary>Краска по участкам торца, пока он окрашен не целиком; пусто — весь торец одинаковый.</summary>
        public string[] EdgeCells = Array.Empty<string>();
        /// <summary>Своя нить части; пусто — общая нить игрушки.</summary>
        public string Thread;
        /// <summary>Шов крестом.</summary>
        public bool Cross;
        public bool Attached;
        public SeamRecord Seam = new();
        public SeamRecord Joint = new();

        public bool HasEdgeCells => EdgeCells != null && EdgeCells.Length > 0;

        public string GetEdgeDye(int cell) => (HasEdgeCells ? EdgeCells[cell] : EdgeDye) ?? string.Empty;

        /// <summary>Окрасить один участок торца из count.</summary>
        public void DyeEdge(int cell, int count, string dye)
        {
            if (!HasEdgeCells)
            {
                EdgeCells = new string[count];
                Array.Fill(EdgeCells, EdgeDye ?? string.Empty);
                EdgeDye = string.Empty;
            }

            EdgeCells[cell] = dye;
        }

        /// <summary>Торец окрашен целиком.</summary>
        public void DyeWholeEdge(string dye)
        {
            EdgeDye = dye;
            EdgeCells = Array.Empty<string>();
        }
    }

    [Serializable]
    public class AccessoryState
    {
        public string Id;
        public string Part;
        /// <summary>В координатах части.</summary>
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
    }

    [Serializable]
    public class StampState
    {
        /// <summary>Пусто — клейма ещё нет.</summary>
        public string Part;
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;

        public bool IsPlaced => !string.IsNullOrEmpty(Part);
    }
}
