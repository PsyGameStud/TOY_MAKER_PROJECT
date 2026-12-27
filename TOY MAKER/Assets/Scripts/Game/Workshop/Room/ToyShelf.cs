using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Core.DI.Dependency;
using Game.Progress;
using Toys.Model;
using Toys.View;
using UnityEngine;

namespace Game.Workshop.Room
{
    /// <summary>
    /// Полка готовых игрушек. Пока на неё не смотрят, какая-нибудь из них меняет позу; игра этого не объясняет.
    /// </summary>
    public class ToyShelf : MonoBehaviour
    {
        private const float MOVE_CHANCE = 0.6f;

        [Tooltip("Места по порядку; +Z места смотрит в комнату.")]
        [SerializeField] private Transform[] _slots;
        [SerializeField] private float _scale = 0.36f;

        [Inject] private GameProgress _progress;
        [Inject] private WorkshopCatalog _catalog;

        private readonly Dictionary<ToyState, ToyView> _toys = new();

        /// <summary>Расставить игрушки по сохранению: недостающие — собрать, лишние — убрать.</summary>
        public async UniTask Refresh()
        {
            foreach (ToyState gone in new List<ToyState>(_toys.Keys))
            {
                if (_progress.Data.Shelf.Contains(gone))
                    continue;
                Destroy(_toys[gone].gameObject);
                _toys.Remove(gone);
            }

            // Список мог измениться, пока ждали кадр, поэтому идём по номерам.
            for (int i = 0; i < _progress.Data.Shelf.Count && i < _slots.Length; i++)
            {
                ToyState state = _progress.Data.Shelf[i];
                ToyBlueprint blueprint = _catalog.GetBlueprint(state.Blueprint);
                if (blueprint == null)
                    continue;

                bool isNew = !_toys.TryGetValue(state, out ToyView toy);
                if (isNew)
                {
                    toy = ToyView.Create(_slots[i], blueprint, state, _catalog);
                    toy.transform.localScale = Vector3.one * _scale;
                    _toys.Add(state, toy);
                }

                if (isNew || toy.transform.parent != _slots[i])
                {
                    toy.transform.SetParent(_slots[i], false);
                    Pose(toy, 0f, 0f, 0f);
                }

                if (isNew)
                    await UniTask.Yield(this.GetCancellationTokenOnDestroy());
            }
        }

        /// <summary>Игрок отвернулся.</summary>
        public void LookAway()
        {
            if (_toys.Count == 0 || Random.value > MOVE_CHANCE)
                return;

            var toys = new List<ToyView>(_toys.Values);
            float side = Random.value < 0.5f ? -1f : 1f;
            Pose(toys[Random.Range(0, toys.Count)], side * Random.Range(18f, 55f), side * Random.Range(0f, 9f), side * Random.Range(0f, 0.14f));
        }

        public bool Raycast(Ray ray, out ToyState toy)
        {
            Physics.SyncTransforms();
            toy = null;
            float best = float.MaxValue;
            foreach ((ToyState state, ToyView view) in _toys)
            {
                if (!view.Raycast(ray, out _, out RaycastHit hit) || hit.distance >= best)
                    continue;
                best = hit.distance;
                toy = state;
            }

            return toy != null;
        }

        public Transform GetView(ToyState toy) => _toys.TryGetValue(toy, out ToyView view) ? view.transform : null;

        private void Pose(ToyView toy, float yaw, float lean, float shift) => toy.transform.SetLocalPositionAndRotation(
            new Vector3(shift, toy.Blueprint.GroundOffset * _scale, 0f), Quaternion.Euler(0f, yaw, lean));
    }
}
