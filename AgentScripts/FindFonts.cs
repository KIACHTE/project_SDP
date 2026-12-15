// AgentScripts/FindFonts.cs
using TMPro;
using UnityEditor;
using System.Text;

TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
var sb = new StringBuilder();
foreach (var f in fonts)
{
    string path = AssetDatabase.GetAssetPath(f);
    sb.Append(f.name).Append(" :: ").Append(path).Append("\n");
}
return sb.Length > 0 ? sb.ToString() : "NONE LOADED";
