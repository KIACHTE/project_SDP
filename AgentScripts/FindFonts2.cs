// AgentScripts/FindFonts2.cs
using TMPro;
using UnityEditor;
using System.Text;

// Try loading from known TMP package paths
var sb = new StringBuilder();

// Try AssetDatabase search
string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
foreach (string guid in guids)
{
    string path = AssetDatabase.GUIDToAssetPath(guid);
    var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
    if (fa != null) sb.Append(fa.name).Append(" :: ").Append(path).Append("\n");
}

if (sb.Length == 0)
{
    // Also try finding TextAssets or anything font-related
    string[] all = AssetDatabase.FindAssets("LiberationSans");
    foreach (string g in all)
        sb.Append("Asset: ").Append(AssetDatabase.GUIDToAssetPath(g)).Append("\n");
}

return sb.Length > 0 ? sb.ToString() : "STILL NONE";
