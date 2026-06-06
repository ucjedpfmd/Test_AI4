using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace AIUGUIWorkflow
{
    internal static class AIUGUIAssetGenerator
    {
        public static void ApplyImportSettingsForExistingAssets(AIUGUIDesignSpec spec, string outputRoot)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            foreach (AIUGUIAssetSpec asset in spec.assets)
            {
                string assetPath = AIUGUIWorkflowPaths.SpritePath(outputRoot, spec.screenId, asset.id);
                if (!File.Exists(assetPath))
                    continue;

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                ApplySpriteImportSettings(assetPath, asset);
            }

            AssetDatabase.Refresh();
        }

        public static string[] GetMissingAssetPaths(AIUGUIDesignSpec spec, string outputRoot)
        {
            if (spec == null || spec.assets == null)
                return Array.Empty<string>();

            var missing = new System.Collections.Generic.List<string>();
            foreach (AIUGUIAssetSpec asset in spec.assets)
            {
                string assetPath = AIUGUIWorkflowPaths.SpritePath(outputRoot, spec.screenId, asset.id);
                if (!File.Exists(assetPath))
                    missing.Add(assetPath);
            }

            return missing.ToArray();
        }

        public static async Task GenerateAssets(
            AIUGUIDesignSpec spec,
            string outputRoot,
            string endpoint,
            string apiKey,
            string model,
            string quality,
            bool usePlaceholders)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            Directory.CreateDirectory(AIUGUIWorkflowPaths.SpritesFolder(outputRoot, spec.screenId));

            foreach (AIUGUIAssetSpec asset in spec.assets)
            {
                string assetPath = AIUGUIWorkflowPaths.SpritePath(outputRoot, spec.screenId, asset.id);
                byte[] pngBytes;

                if (usePlaceholders || string.IsNullOrWhiteSpace(endpoint))
                    pngBytes = CreatePlaceholderPng(asset);
                else
                    pngBytes = await RequestImage(endpoint, apiKey, model, quality, ComposePrompt(spec, asset), asset);

                File.WriteAllBytes(assetPath, pngBytes);
                File.WriteAllText(
                    AIUGUIWorkflowPaths.AssetMetaPath(outputRoot, spec.screenId, asset.id),
                    JsonUtility.ToJson(new GeneratedAssetMetadata(spec, asset), true),
                    Encoding.UTF8);

                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                ApplySpriteImportSettings(assetPath, asset);
            }

            AssetDatabase.Refresh();
        }

        private static string ComposePrompt(AIUGUIDesignSpec spec, AIUGUIAssetSpec asset)
        {
            string alpha = asset.transparent ? "transparent background, isolated UI asset" : "full background image";
            string nineSlice = asset.nineSliceBorder > 0 ? "designed for 9-slice scaling, clean borders, no text" : "no text";
            return spec.themePrompt + ". " + asset.prompt + ". " + alpha + ". " + nineSlice + ".";
        }

        public static string ComposeCodexImagegenPrompt(AIUGUIDesignSpec spec, string outputRoot)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            var builder = new StringBuilder();
            builder.AppendLine("Use Codex imagegen to create Unity UGUI image assets for this spec.");
            builder.AppendLine("Save every final PNG exactly at the requested project paths. Do not leave project assets under the Codex generated_images folder.");
            builder.AppendLine("For transparent UI assets, use a flat chroma-key background first and remove it locally to alpha PNG before saving.");
            builder.AppendLine();
            builder.AppendLine("Screen: " + spec.screenId);
            builder.AppendLine("Theme: " + spec.themePrompt);
            builder.AppendLine("Output root: " + outputRoot);
            builder.AppendLine();

            foreach (AIUGUIAssetSpec asset in spec.assets)
            {
                builder.AppendLine("Asset: " + asset.id);
                builder.AppendLine("Path: " + AIUGUIWorkflowPaths.SpritePath(outputRoot, spec.screenId, asset.id));
                builder.AppendLine("Kind: " + asset.kind);
                builder.AppendLine("Target size: " + asset.size);
                builder.AppendLine("Transparent: " + asset.transparent);
                builder.AppendLine("Nine-slice border: " + asset.nineSliceBorder);
                builder.AppendLine("Prompt: " + ComposePrompt(spec, asset));
                builder.AppendLine();
            }

            builder.AppendLine("After saving assets, return the paths and ask me to click `Build From Existing Assets` in Unity.");
            return builder.ToString();
        }

        public static string WriteCodexImagegenPrompt(AIUGUIDesignSpec spec, string outputRoot)
        {
            Directory.CreateDirectory(AIUGUIWorkflowPaths.ScreenFolder(outputRoot, spec.screenId));
            string path = AIUGUIWorkflowPaths.CleanAssetPath(Path.Combine(
                AIUGUIWorkflowPaths.ScreenFolder(outputRoot, spec.screenId),
                spec.screenId + "_codex_imagegen_prompt.md"));
            File.WriteAllText(path, ComposeCodexImagegenPrompt(spec, outputRoot), Encoding.UTF8);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return path;
        }

        private static async Task<byte[]> RequestImage(
            string endpoint,
            string apiKey,
            string model,
            string quality,
            string prompt,
            AIUGUIAssetSpec asset)
        {
            if (IsOpenAIEndpoint(endpoint) && string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("OpenAI API key is required. Paste it in the AI UGUI Workflow window or set OPENAI_API_KEY.");

            ImageRequest request = new ImageRequest
            {
                model = string.IsNullOrWhiteSpace(model) ? "gpt-image-1.5" : model,
                prompt = prompt,
                size = NormalizeOpenAIImageSize(asset.size),
                quality = string.IsNullOrWhiteSpace(quality) ? "auto" : quality,
                background = asset.transparent ? "transparent" : "auto",
                output_format = "png",
                moderation = "auto",
                n = 1
            };

            using (UnityWebRequest webRequest = new UnityWebRequest(endpoint, "POST"))
            {
                byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(request));
                webRequest.uploadHandler = new UploadHandlerRaw(body);
                webRequest.downloadHandler = new DownloadHandlerBuffer();
                webRequest.SetRequestHeader("Content-Type", "application/json");
                if (!string.IsNullOrWhiteSpace(apiKey))
                    webRequest.SetRequestHeader("Authorization", "Bearer " + apiKey.Trim());

                UnityWebRequestAsyncOperation operation = webRequest.SendWebRequest();
                while (!operation.isDone)
                    await Task.Delay(50);

                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    string detail = string.IsNullOrEmpty(webRequest.downloadHandler.text)
                        ? webRequest.error
                        : webRequest.downloadHandler.text;
                    throw new InvalidOperationException(detail);
                }

                ImageResponse response = JsonUtility.FromJson<ImageResponse>(webRequest.downloadHandler.text);
                if (response == null || response.data == null || response.data.Length == 0 || string.IsNullOrEmpty(response.data[0].b64_json))
                    throw new InvalidOperationException("Image endpoint returned no b64_json data.");

                byte[] bytes = Convert.FromBase64String(response.data[0].b64_json);
                Vector2Int targetSize = ParseSize(asset.size, 1024, 1024);
                Vector2Int generatedSize = ParseSize(request.size, 1024, 1024);
                if (targetSize != generatedSize)
                    bytes = ResizePng(bytes, targetSize.x, targetSize.y);
                return bytes;
            }
        }

        private static bool IsOpenAIEndpoint(string endpoint)
        {
            return !string.IsNullOrWhiteSpace(endpoint)
                && endpoint.IndexOf("api.openai.com", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string NormalizeOpenAIImageSize(string size)
        {
            if (string.Equals(size, "1024x1024", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(size, "1536x1024", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(size, "1024x1536", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(size, "auto", StringComparison.OrdinalIgnoreCase))
                return size.ToLowerInvariant();

            return "1024x1024";
        }

        private static byte[] CreatePlaceholderPng(AIUGUIAssetSpec asset)
        {
            Vector2Int size = ParseSize(asset.size, 512, 512);
            Color baseColor = ParseColor(asset.fallbackColor, Color.gray);
            Texture2D texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);

            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    float edge = Mathf.Min(Mathf.Min(x, size.x - 1 - x), Mathf.Min(y, size.y - 1 - y));
                    float border = asset.nineSliceBorder > 0 ? Mathf.Clamp01(edge / asset.nineSliceBorder) : 1f;
                    float stripe = ((x / 24 + y / 24) % 2 == 0) ? 0.08f : -0.02f;
                    Color color = Color.Lerp(Color.black, baseColor, 0.55f + border * 0.35f + stripe);
                    color.a = asset.transparent && asset.kind != "background" ? Mathf.Lerp(0.45f, 1f, 1f - border * 0.35f) : 1f;
                    texture.SetPixel(x, y, color);
                }
            }

            byte[] bytes = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return bytes;
        }

        private static byte[] ResizePng(byte[] sourceBytes, int width, int height)
        {
            Texture2D source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(sourceBytes))
                return sourceBytes;

            Texture2D resized = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                float v = height <= 1 ? 0f : y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float u = width <= 1 ? 0f : x / (float)(width - 1);
                    resized.SetPixel(x, y, source.GetPixelBilinear(u, v));
                }
            }

            resized.Apply(false, false);
            byte[] bytes = resized.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(source);
            UnityEngine.Object.DestroyImmediate(resized);
            return bytes;
        }

        private static void ApplySpriteImportSettings(string assetPath, AIUGUIAssetSpec asset)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = asset.transparent;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = asset.nineSliceBorder > 0
                ? new Vector4(asset.nineSliceBorder, asset.nineSliceBorder, asset.nineSliceBorder, asset.nineSliceBorder)
                : Vector4.zero;
            importer.SaveAndReimport();
        }

        private static Vector2Int ParseSize(string size, int fallbackWidth, int fallbackHeight)
        {
            if (!string.IsNullOrWhiteSpace(size))
            {
                string[] parts = size.ToLowerInvariant().Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out int width) && int.TryParse(parts[1], out int height))
                    return new Vector2Int(Mathf.Clamp(width, 64, 2048), Mathf.Clamp(height, 64, 2048));
            }

            return new Vector2Int(fallbackWidth, fallbackHeight);
        }

        private static Color ParseColor(string value, Color fallback)
        {
            if (!string.IsNullOrWhiteSpace(value) && ColorUtility.TryParseHtmlString(value, out Color color))
                return color;
            return fallback;
        }

        [Serializable]
        private sealed class ImageRequest
        {
            public string model;
            public string prompt;
            public string size;
            public string quality;
            public string background;
            public string output_format;
            public string moderation;
            public int n;
        }

        [Serializable]
        private sealed class ImageResponse
        {
            public ImageData[] data;
        }

        [Serializable]
        private sealed class ImageData
        {
            public string b64_json;
        }

        [Serializable]
        private sealed class GeneratedAssetMetadata
        {
            public string screenId;
            public string assetId;
            public string kind;
            public string prompt;
            public string size;
            public bool transparent;
            public int nineSliceBorder;
            public string generatedAt;

            public GeneratedAssetMetadata(AIUGUIDesignSpec spec, AIUGUIAssetSpec asset)
            {
                screenId = spec.screenId;
                assetId = asset.id;
                kind = asset.kind;
                prompt = ComposePrompt(spec, asset);
                size = asset.size;
                transparent = asset.transparent;
                nineSliceBorder = asset.nineSliceBorder;
                generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            }
        }
    }
}
