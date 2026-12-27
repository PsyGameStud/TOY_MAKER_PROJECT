using System;
using System.Collections.Generic;
using Toys.Model;

namespace Game.Workshop
{
    /// <summary>Работа над одной игрушкой: что шьём, что уже сделано и какие материалы доступны.</summary>
    public sealed class CraftSession
    {
        public CraftSession(ToyBlueprint blueprint, WorkshopCatalog catalog, Func<SupplyDefinition, bool> isAvailable = null)
        {
            Blueprint = blueprint;
            Leathers = Available(catalog.Leathers, isAvailable);
            Threads = Available(catalog.Threads, isAvailable);
            Dyes = Available(catalog.Dyes, isAvailable);
            Accessories = Available(catalog.Accessories, isAvailable);
            State = new ToyState { Blueprint = blueprint.Id, Thread = Threads[0].Id };
        }

        public ToyBlueprint Blueprint { get; }
        public ToyState State { get; }

        public IReadOnlyList<LeatherDefinition> Leathers { get; }
        public IReadOnlyList<ThreadDefinition> Threads { get; }
        public IReadOnlyList<DyeDefinition> Dyes { get; }
        public IReadOnlyList<AccessoryDefinition> Accessories { get; }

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
