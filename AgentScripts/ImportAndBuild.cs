// AgentScripts/ImportAndBuild.cs
// Imports TMP Essential Resources then builds the AI panel.
// Run via: unity command script run --file AgentScripts/ImportAndBuild.cs --entry ImportAndBuild.All
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using TMPro;

public static class ImportAndBuild
{
    // Path to TMP Essential Resources inside the package cache
    const string TMP_PKG = "Library/PackageCache/com.unity.ugui@38c58105e446/Package Resources/TMP Essential Resources.unitypackage";

    public static int All()
    {
        // ── Step 1: Import TMP Essential Resources if font not yet present ──
        string[] existing = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (existing.Length == 0)
        {
            string pkgPath = Path.GetFullPath(TMP_PKG);
            if (!File.Exists(pkgPath))
                throw new Exception("[ImportAndBuild] TMP Essential Resources package not found at: " + pkgPath);

            Debug.Log("[ImportAndBuild] Importing TMP Essential Resources from: " + pkgPath);
            // interactive=false → import all without showing a dialog
            AssetDatabase.ImportPackage(pkgPath, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ImportAndBuild] TMP Essential Resources imported.");
        }
        else
        {
            Debug.Log("[ImportAndBuild] TMP fonts already present, skipping import.");
        }

        // ── Step 2: Build the AI panel ──
        return BuildAIPanel.All();
    }
}
