using UnityEngine;

namespace Toys.Model
{
    /// <summary>Разделы магазина. Имена входят в сохранения — не переименовывать.</summary>
    public enum GoodsKind
    {
        Blueprint,
        Leather,
        Thread,
        Dye,
        Accessory,
        Tool,
        Decor,
    }

    /// <summary>То, что можно купить один раз и навсегда.</summary>
    public interface IGoods
    {
        GoodsKind Kind { get; }
        string Id { get; }
        string NameKey { get; }
        int Price { get; }
        /// <summary>Есть у игрока с самого начала.</summary>
        bool Starter { get; }
        Color Swatch { get; }
        /// <summary>null — показать цвет.</summary>
        Sprite Icon { get; }
    }

    public static class GoodsExtensions
    {
        /// <summary>Под этим именем покупка лежит в сохранении: id разных разделов могут совпадать.</summary>
        public static string Key(this IGoods goods) => $"{goods.Kind}/{goods.Id}";
    }
}
