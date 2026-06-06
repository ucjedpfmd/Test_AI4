using System.IO;
using System.Text.RegularExpressions;

namespace AIUGUIWorkflow
{
    internal static class AIUGUIWorkflowPaths
    {
        public static string CleanAssetPath(string path)
        {
            return path.Replace('\\', '/').TrimEnd('/');
        }

        public static string ScreenFolder(string outputRoot, string screenId)
        {
            return CleanAssetPath(Path.Combine(outputRoot, Sanitize(screenId)));
        }

        public static string SpritesFolder(string outputRoot, string screenId)
        {
            return CleanAssetPath(Path.Combine(ScreenFolder(outputRoot, screenId), "Sprites"));
        }

        public static string SpecsFolder(string outputRoot)
        {
            return CleanAssetPath(Path.Combine(outputRoot, "Specs"));
        }

        public static string PrefabsFolder(string outputRoot, string screenId)
        {
            return CleanAssetPath(Path.Combine(ScreenFolder(outputRoot, screenId), "Prefabs"));
        }

        public static string SpritePath(string outputRoot, string screenId, string assetId)
        {
            return CleanAssetPath(Path.Combine(SpritesFolder(outputRoot, screenId), Sanitize(assetId) + ".png"));
        }

        public static string AssetMetaPath(string outputRoot, string screenId, string assetId)
        {
            return CleanAssetPath(Path.Combine(SpritesFolder(outputRoot, screenId), Sanitize(assetId) + ".meta.json"));
        }

        public static string PrefabPath(string outputRoot, string screenId)
        {
            return CleanAssetPath(Path.Combine(PrefabsFolder(outputRoot, screenId), Sanitize(screenId) + ".prefab"));
        }

        public static string Sanitize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "unnamed";

            string cleaned = Regex.Replace(value.Trim(), "[^A-Za-z0-9_\\-]+", "_");
            cleaned = Regex.Replace(cleaned, "_+", "_").Trim('_');
            return string.IsNullOrEmpty(cleaned) ? "unnamed" : cleaned;
        }
    }
}
