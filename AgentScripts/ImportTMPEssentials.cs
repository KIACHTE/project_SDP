// AgentScripts/ImportTMPEssentials.cs
// Imports TMP Essential Resources and returns the default font asset path.
using TMPro;
using TMPro.EditorUtilities;
using UnityEditor;
using UnityEngine;

TMP_PackageUtilities.ImportProjectResourcesMenu();
AssetDatabase.Refresh();

// Give the import a moment to register
System.Threading.Thread.Sleep(500);
AssetDatabase.Refresh();

// Now find the font
TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
if (fonts.Length > 0)
{
    string path = AssetDatabase.GetAssetPath(fonts[0]);
    return "Imported. Font at: " + path;
}
return "Import triggered. Fonts not yet in memory — run FindFonts next turn.";
