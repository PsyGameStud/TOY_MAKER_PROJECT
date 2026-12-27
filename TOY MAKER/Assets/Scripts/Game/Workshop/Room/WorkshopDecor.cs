using System.Collections.Generic;
using Core.DI.Dependency;
using Game.Progress;
using Toys.Model;
using UnityEngine;

namespace Game.Workshop.Room
{
    /// <summary>Купленные украшения на своих местах.</summary>
    public class WorkshopDecor : MonoBehaviour
    {
        [Inject] private GameProgress _progress;
        [Inject] private WorkshopCatalog _catalog;

        private readonly HashSet<string> _placed = new();

        /// <summary>Показать купленное и следить за новыми покупками.</summary>
        public void Show()
        {
            _progress.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_progress != null)
                _progress.Changed -= Refresh;
        }

        private void Refresh()
        {
            foreach (DecorDefinition decor in _catalog.Decor)
            {
                if (_progress.Owns(decor) && _placed.Add(decor.Id))
                    Instantiate(decor.Prefab, decor.Position, Quaternion.Euler(decor.Rotation), transform);
            }
        }
    }
}
