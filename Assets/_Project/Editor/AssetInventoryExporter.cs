#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class AssetInventoryExporter
{
    [MenuItem("KitchenEmpire/Export Asset Inventory (Selected Folders)")]
    public static void ExportSelectedFolders()
    {
        var selected = Selection.objects
            .Select(AssetDatabase.GetAssetPath)
            .Where(p => AssetDatabase.IsValidFolder(p))
            .ToArray();

        if (selected.Length == 0)
        {
            EditorUtility.DisplayDialog("Asset Inventory Exporter",
                "Select one or more folders in the Project window (e.g., POLYGON_Shops, POLYGON_City_Characters) and try again.",
                "OK");
            return;
        }

        var guids = AssetDatabase.FindAssets("", selected);
        var paths = guids.Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(p => p)
            .ToArray();

        var outPath = "Assets/_Project/asset_inventory_export.txt";
        Directory.CreateDirectory("Assets/_Project");
        File.WriteAllLines(outPath, paths);

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Asset Inventory Exporter",
            $"Exported {paths.Length} asset paths to:\n{outPath}",
            "OK");

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<TextAsset>(outPath);
    }
}
#endif