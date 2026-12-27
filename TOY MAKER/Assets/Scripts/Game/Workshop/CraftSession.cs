using System;
using System.Collections.Generic;
using Game.Clients;
using Toys.Model;

namespace Game.Workshop
{
    /// <summary>Работа над одной игрушкой: что шьём, что уже сделано и какие материалы доступны.</summary>
    public sealed class CraftSession
    {
        private readonly HashSet<string> _tools = new();

        /// <param name="isAvailable">Что есть у игрока; null — только начальные материалы.</param>
        /// <param name="state">Начатая игрушка; null — новая.</param>
        public CraftSession(ToyBlueprint blueprint, WorkshopCatalog catalog, Func<SupplyDefinition, bool> isAvailable = null, ToyState state = null)
        {
            Blueprint = blueprint;
            Leathers = Available(catalog.Leathers, isAvailable);
            Threads = Available(catalog.Threads, isAvailable);
            Dyes = Available(catalog.Dyes, isAvailable);
            Accessories = Available(catalog.Accessories, isAvailable);
            foreach (ToolDefinition tool in Available(catalog.Tools, isAvailable))
                _tools.Add(tool.Id);
            State = state ?? new ToyState { Blueprint = blueprint.Id, Thread = Threads[0].Id };
        }

        public ToyBlueprint Blueprint { get; }
        public ToyState State { get; }
        /// <summary>Заказ, который выполняем; null — игрушка для себя.</summary>
        public VisitDefinition Order { get; set; }

        public IReadOnlyList<LeatherDefinition> Leathers { get; }
        public IReadOnlyList<ThreadDefinition> Threads { get; }
        public IReadOnlyList<DyeDefinition> Dyes { get; }
        public IReadOnlyList<AccessoryDefinition> Accessories { get; }

        public bool HasTool(string id) => _tools.Contains(id);

        private static List<T> Available<T>(IReadOnlyList<T> all, Func<SupplyDefinition, bool> isAvailable) where T : SupplyDefinition
        {
            var result = new List<T>();
            foreach (T item in all)
            {
                if (isAvailable == null ? item.Starter : isAvailable(item))
                    result.Add(item);
            }

            return result;
        }
    }
}
