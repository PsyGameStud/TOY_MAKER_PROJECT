using System.Collections.Generic;
using System.Text;
using Core.Services.Localization;
using Toys.Model;

namespace Game.Clients
{
    /// <summary>Заказ словами: список условий для карточки и подсказки у стола.</summary>
    public static class OrderText
    {
        private const string DONE = "<color=#8FCB6B>+</color>  ";
        private const string OPEN = "<color=#E0913A>–</color>  ";

        public static string Describe(OrderCondition condition, LocalizationService texts)
        {
            string supply = condition.Supply != null ? texts.Get(condition.Supply.NameKey) : string.Empty;
            return condition.Type switch
            {
                OrderConditionType.Leather when string.IsNullOrEmpty(condition.Pattern) => texts.Get("order.leather_all", supply),
                OrderConditionType.Leather => texts.Get("order.leather", texts.Get("part." + condition.Pattern), supply),
                OrderConditionType.Thread => texts.Get("order.thread", supply),
                OrderConditionType.Accessory when condition.Count > 1 => texts.Get("order.accessories", supply, condition.Count),
                OrderConditionType.Accessory => texts.Get("order.accessory", supply),
                OrderConditionType.EdgeDye => texts.Get("order.dye", supply),
                _ => texts.Get("order.neat"),
            };
        }

        /// <summary>Условия списком; если дана игрушка — с отметками, что уже выполнено.</summary>
        public static string List(VisitDefinition visit, LocalizationService texts, ToyState toy = null, ToyBlueprint blueprint = null)
        {
            var text = new StringBuilder();
            foreach (OrderCondition condition in visit.Conditions)
            {
                if (text.Length > 0)
                    text.Append('\n');
                text.Append(toy != null && OrderJudge.IsMet(condition, toy, blueprint) ? DONE : OPEN);
                text.Append(Describe(condition, texts));
            }

            return text.ToString();
        }

        /// <summary>«Синяя» без раздела непонятна: «кожа «Синяя»».</summary>
        public static string NameOf(IGoods goods, LocalizationService texts) => texts.Get("goods." + goods.Kind, texts.Get(goods.NameKey));

        /// <summary>Чего из заказа нет в мастерской.</summary>
        public static List<SupplyDefinition> Missing(VisitDefinition visit, System.Func<IGoods, bool> owns)
        {
            var missing = new List<SupplyDefinition>();
            foreach (OrderCondition condition in visit.Conditions)
            {
                if (condition.Supply != null && !owns(condition.Supply) && !missing.Contains(condition.Supply))
                    missing.Add(condition.Supply);
            }

            return missing;
        }
    }
}
