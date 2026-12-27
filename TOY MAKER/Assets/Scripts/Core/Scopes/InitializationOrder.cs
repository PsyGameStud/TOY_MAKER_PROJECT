using System;
using System.Collections.Generic;

namespace Core.DI.Scopes
{
    /// <summary>
    /// Порядок инициализации по графу зависимостей: сервис инициализируется после всех,
    /// кого он получает через [Inject]. При равенстве сохраняется порядок регистрации,
    /// поэтому результат детерминирован.
    ///
    /// Цикл не роняет запуск: он попадает в <c>cycles</c>, а его участники идут в порядке обхода.
    /// </summary>
    internal static class InitializationOrder
    {
        private enum Mark { None, Visiting, Done }

        public static List<object> Sort(
            IReadOnlyList<object> items,
            Func<object, IEnumerable<object>> dependenciesOf,
            out List<IReadOnlyList<object>> cycles)
        {
            var result = new List<object>(items.Count);
            var marks = new Dictionary<object, Mark>(items.Count, ReferenceComparer.Instance);
            var inBatch = new HashSet<object>(items, ReferenceComparer.Instance);
            var path = new List<object>();
            var foundCycles = new List<IReadOnlyList<object>>();

            foreach (object item in items)
                Visit(item);

            cycles = foundCycles;
            return result;

            void Visit(object node)
            {
                marks.TryGetValue(node, out Mark mark);
                if (mark == Mark.Done)
                    return;

                if (mark == Mark.Visiting)
                {
                    int start = path.IndexOf(node);
                    var cycle = path.GetRange(start, path.Count - start);
                    cycle.Add(node);
                    foundCycles.Add(cycle);
                    return;
                }

                marks[node] = Mark.Visiting;
                path.Add(node);

                foreach (object dependency in dependenciesOf(node))
                {
                    if (dependency != null && !ReferenceEquals(dependency, node) && inBatch.Contains(dependency))
                        Visit(dependency);
                }

                path.RemoveAt(path.Count - 1);
                marks[node] = Mark.Done;
                result.Add(node);
            }
        }
    }

    /// <summary>Сравнение по ссылке: сервисы с переопределённым Equals не должны склеиваться.</summary>
    internal sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance = new();

        public new bool Equals(object x, object y) => ReferenceEquals(x, y);
        public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}
