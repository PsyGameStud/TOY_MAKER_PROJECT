using Toys.Model;
using UnityEngine;

namespace Toys.View
{
    /// <summary>Чем рисовать игрушку: материалы и детали по их id.</summary>
    public interface IToyPalette
    {
        LeatherDefinition GetLeather(string id);
        ThreadDefinition GetThread(string id);
        /// <summary>null — торец не окрашен.</summary>
        DyeDefinition GetDye(string id);
        AccessoryDefinition GetAccessory(string id);

        Material HoleMaterial { get; }
        /// <summary>Некрашеный торец кожи.</summary>
        Material RawEdgeMaterial { get; }
        /// <summary>Торец, окрашенный участками: цвет и блеск берёт из текстур.</summary>
        Material PaintedEdgeMaterial { get; }
        GameObject StampPrefab { get; }
    }
}
