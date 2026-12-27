using System;

namespace CustomAttributes
{
    public enum EnumColor
    {
        /// <summary>
        /// Default color of this element in the active editor theme
        /// </summary>
        Default = 0,
        /// <summary>
        /// Default color of this element in the alternative editor theme
        /// </summary>
        Alternative,
        /// <summary>
        /// Fully transparent color
        /// </summary>
        Clear,
        White,
        Black,
        Gray,
        Red,
        Orange,
        Yellow,
        Lime,
        Mint,
        Cyan,
        Blue,
        Green,
        Violet,
        Purple,
        Magenta
    }
    
    public enum FadeMode
    {
        None,
        Right,
        Left,
        Both,
    }
    
    public enum ConditionAggregation
    {
        And,
        Or
    }
    
    public enum FlagsComparison
    {
        AtLeastOneBitMatches,
        AllBitsMatch,
    }
    
    public enum PathType
    {
        [Obsolete]
        AssetFile,
        [Obsolete]
        AssetFolder,
        [Obsolete]
        SystemFile,
        [Obsolete]
        SystemFolder,
        
        OpenAssetFile,
        OpenAssetFolder,
        OpenSystemFile,
        OpenSystemFolder,
        SaveAssetFile,
        SaveAssetFolder,
        SaveSystemFile,
        SaveSystemFolder
    }
    
    public enum InfoBoxType
    {
        None,
        Info,
        Warning,
        Error
    }
}