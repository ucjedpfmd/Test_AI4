using UnityEditor;
using UnityEngine;

namespace AIUGUIWorkflow
{
    internal static class AIUGUIWorkflowMenu
    {
        [MenuItem("Tools/AI UGUI Workflow/Build Dark Inventory Example")]
        public static void BuildDarkInventoryExample()
        {
            TextAsset specAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/GeneratedUI/Specs/dark_inventory_spec.json");
            if (specAsset == null)
            {
                Debug.LogError("Missing example spec: Assets/GeneratedUI/Specs/dark_inventory_spec.json");
                return;
            }

            AIUGUIDesignSpec spec = JsonUtility.FromJson<AIUGUIDesignSpec>(specAsset.text);
            AIUGUIAssetGenerator.ApplyImportSettingsForExistingAssets(spec, "Assets/GeneratedUI");
            string prefabPath = AIUGUIPrefabBuilder.BuildPrefab(spec, "Assets/GeneratedUI");
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Debug.Log("Built AI UGUI example prefab: " + prefabPath);
        }
    }
}
