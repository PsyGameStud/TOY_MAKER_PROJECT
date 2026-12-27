using System;
using UnityEditor;

/// <summary>
/// Forces MCP for Unity (com.coplaydev.unity-mcp) into stdio transport.
/// In stdio mode the AI client launches the Python server itself (see .mcp.json),
/// and Unity auto-starts its local bridge, so no server has to be run by hand.
/// Uses reflection so the project still compiles if the package is removed.
/// </summary>
[InitializeOnLoad]
internal static class McpForUnityStdioSetup
{
    private const string UseHttpTransportKey = "MCPForUnity.UseHttpTransport";
    private const string CacheTypeName = "MCPForUnity.Editor.Services.EditorConfigurationCache, MCPForUnity.Editor";

    static McpForUnityStdioSetup()
    {
        EditorApplication.delayCall += EnsureStdio;
    }

    private static void EnsureStdio()
    {
        var cacheType = Type.GetType(CacheTypeName);
        if (cacheType == null)
        {
            return; // package not installed
        }

        if (!EditorPrefs.GetBool(UseHttpTransportKey, true))
        {
            return; // already stdio
        }

        EditorPrefs.SetBool(UseHttpTransportKey, false);

        try
        {
            var instance = cacheType.GetProperty("Instance")?.GetValue(null);
            cacheType.GetMethod("SetUseHttpTransport")?.Invoke(instance, new object[] { false });
        }
        catch
        {
            // EditorPrefs is already set; the reload below picks it up.
        }

        UnityEngine.Debug.Log("[MCP for Unity] Transport switched to stdio. Reloading scripts to start the stdio bridge.");
        EditorUtility.RequestScriptReload();
    }
}
