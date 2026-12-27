using System.Collections.Generic;
using Core.DI;
using Toys.Model;
using Toys.View;
using UnityEngine;

namespace Game.Workshop
{
    /// <summary>Всё, из чего в мастерской шьют: выкройки, кожа, нити, краски, детали.</summary>
    [CreateAssetMenu(menuName = "Create Config / Workshop Catalog", fileName = "WorkshopCatalog")]
    public class WorkshopCatalog : Config, IToyPalette
    {
        [SerializeField] private List<ToyBlueprint> _blueprints = new();
        [SerializeField] private List<LeatherDefinition> _leathers = new();
        [SerializeField] private List<ThreadDefinition> _threads = new();
        [SerializeField] private List<DyeDefinition> _dyes = new();
        [SerializeField] private List<AccessoryDefinition> _accessories = new();

        [Header("Common")]
        [SerializeField] private Material _holeMaterial;
        [SerializeField] private Material _rawEdgeMaterial;
        [SerializeField] private GameObject _stampPrefab;

        public IReadOnlyList<ToyBlueprint> Blueprints => _blueprints;
        public IReadOnlyList<LeatherDefinition> Leathers => _leathers;
        public IReadOnlyList<ThreadDefinition> Threads => _threads;
        public IReadOnlyList<DyeDefinition> Dyes => _dyes;
        public IReadOnlyList<AccessoryDefinition> Accessories => _accessories;

        public Material HoleMaterial => _holeMaterial;
        public Material RawEdgeMaterial => _rawEdgeMaterial;
        public GameObject StampPrefab => _stampPrefab;

        public ToyBlueprint GetBlueprint(string id) => _blueprints.Find(blueprint => blueprint.Id == id);

        // Материал могли убрать из игры после сохранения — игрушка не должна из-за этого пропасть.
        public LeatherDefinition GetLeather(string id) => _leathers.Find(leather => leather.Id == id) ?? _leathers[0];
        public ThreadDefinition GetThread(string id) => _threads.Find(thread => thread.Id == id) ?? _threads[0];
        public DyeDefinition GetDye(string id) => _dyes.Find(dye => dye.Id == id);
        public AccessoryDefinition GetAccessory(string id) => _accessories.Find(accessory => accessory.Id == id);
    }
}
