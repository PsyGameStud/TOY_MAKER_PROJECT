using System.Collections.Generic;
using System.Linq;
using Toys.Model;
using UnityEngine;

namespace Game.Clients
{
    /// <summary>Что вышло: какие условия выполнены, угадано ли пожелание, сколько заплатят.</summary>
    public readonly struct OrderVerdict
    {
        public readonly bool[] Met;
        /// <summary>Номер угаданного пожелания; -1 — не угадано.</summary>
        public readonly int Wish;
        public readonly float Quality;
        public readonly int Pay;

        public OrderVerdict(bool[] met, int wish, float quality, int pay)
        {
            Met = met;
            Wish = wish;
            Quality = quality;
            Pay = pay;
        }

        public bool AllMet => Met.All(met => met);
        public bool IsRough => Quality < OrderJudge.ROUGH_QUALITY;
    }

    /// <summary>Правила приёма заказа. Провалить его нельзя: за любую игрушку платят не меньше половины.</summary>
    public static class OrderJudge
    {
        public const float ROUGH_QUALITY = 0.55f;
        public const float NEAT_QUALITY = 0.8f;
        private const float BASE_SHARE = 0.5f;
        private const float CONDITIONS_SHARE = 0.3f;
        private const float QUALITY_SHARE = 0.2f;
        private const float WISH_TIP = 0.15f;

        public static OrderVerdict Judge(VisitDefinition visit, ToyState toy, ToyBlueprint blueprint)
        {
            bool[] met = visit.Conditions.Select(condition => IsMet(condition, toy, blueprint)).ToArray();
            int wish = visit.Wishes.FindIndex(condition => IsMet(condition, toy, blueprint));

            float done = met.Length == 0 ? 1f : met.Count(value => value) / (float)met.Length;
            float neat = Mathf.InverseLerp(0.3f, 0.9f, toy.Quality);
            float share = BASE_SHARE + CONDITIONS_SHARE * done + QUALITY_SHARE * neat + (wish >= 0 ? WISH_TIP : 0f);
            return new OrderVerdict(met, wish, toy.Quality, Mathf.RoundToInt(visit.Pay * share));
        }

        public static bool IsMet(OrderCondition condition, ToyState toy, ToyBlueprint blueprint)
        {
            string id = condition.Supply != null ? condition.Supply.Id : null;
            switch (condition.Type)
            {
                case OrderConditionType.Leather:
                    IEnumerable<string> patterns = string.IsNullOrEmpty(condition.Pattern) ? blueprint.GetPatterns() : new List<string> { condition.Pattern };
                    return patterns.All(pattern => toy.Patterns.Any(state => state.Id == pattern && state.Leather == id));
                case OrderConditionType.Thread:
                    return toy.Parts.Any(part => part.Seam.IsSewn && (string.IsNullOrEmpty(part.Thread) ? toy.Thread : part.Thread) == id);
                case OrderConditionType.Accessory:
                    return toy.Accessories.Count(accessory => accessory.Id == id) >= condition.Count;
                case OrderConditionType.EdgeDye:
                    return blueprint.Parts.All(part => toy.Parts.Any(state => state.Id == part.Id && state.EdgeDye == id));
                case OrderConditionType.NeatSeams:
                    return toy.Quality >= NEAT_QUALITY;
                default:
                    return false;
            }
        }
    }
}
