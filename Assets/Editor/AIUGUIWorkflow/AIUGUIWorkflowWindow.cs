using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace AIUGUIWorkflow
{
    public sealed class AIUGUIWorkflowWindow : EditorWindow
    {
        private const string EndpointKey = "AIUGUIWorkflow.Endpoint";
        private const string OutputRootKey = "AIUGUIWorkflow.OutputRoot";
        private const string ApiKeyKey = "AIUGUIWorkflow.ApiKey";
        private const string ModelKey = "AIUGUIWorkflow.Model";
        private const string QualityKey = "AIUGUIWorkflow.Quality";

        [SerializeField] private TextAsset specAsset;
        [SerializeField] private string endpoint = "https://api.openai.com/v1/images/generations";
        [SerializeField] private string apiKey;
        [SerializeField] private string model = "gpt-image-1.5";
        [SerializeField] private string quality = "auto";
        [SerializeField] private string outputRoot = "Assets/GeneratedUI";

        private Vector2 scrollPosition;
        private AIUGUIDesignSpec currentSpec;
        private string currentSpecJson;
        private string codexPromptPreview;
        private string status = "Ready.";
        private bool busy;

        [MenuItem("Tools/AI UGUI Workflow")]
        public static void Open()
        {
            GetWindow<AIUGUIWorkflowWindow>("AI UGUI Workflow");
        }

        private void OnEnable()
        {
            endpoint = EditorPrefs.GetString(EndpointKey, endpoint);
            apiKey = EditorPrefs.GetString(ApiKeyKey, Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty);
            model = EditorPrefs.GetString(ModelKey, model);
            quality = EditorPrefs.GetString(QualityKey, quality);
            outputRoot = EditorPrefs.GetString(OutputRootKey, outputRoot);
        }

        private void OnDisable()
        {
            EditorPrefs.SetString(EndpointKey, endpoint);
            EditorPrefs.SetString(ApiKeyKey, apiKey);
            EditorPrefs.SetString(ModelKey, model);
            EditorPrefs.SetString(QualityKey, quality);
            EditorPrefs.SetString(OutputRootKey, outputRoot);
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            EditorGUILayout.LabelField("Source", EditorStyles.boldLabel);
            specAsset = (TextAsset)EditorGUILayout.ObjectField("Spec JSON", specAsset, typeof(TextAsset), false);
            endpoint = EditorGUILayout.TextField("Images Endpoint", endpoint);
            apiKey = EditorGUILayout.PasswordField("OpenAI API Key", apiKey);
            model = EditorGUILayout.TextField("Image Model", model);
            quality = EditorGUILayout.TextField("Quality", quality);
            outputRoot = EditorGUILayout.TextField("Output Root", outputRoot);

            EditorGUILayout.Space(8);
            using (new EditorGUI.DisabledScope(busy))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Create Sample Spec"))
                    CreateSampleSpec();
                if (GUILayout.Button("Load Spec"))
                    LoadSpecFromSelection();
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Codex Imagegen Mode", EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Create Codex Imagegen Task"))
                    CreateCodexImagegenTask();
                if (GUILayout.Button("Check Required Assets"))
                    CheckRequiredAssets();
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Apply Import Settings"))
                    ApplyImportSettings();
                if (GUILayout.Button("Build From Existing Assets"))
                    BuildFromExistingAssets();
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("API Mode", EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Generate Placeholder Assets"))
                    _ = GenerateAssets(true);
                if (GUILayout.Button("Generate OpenAI Image Assets"))
                    _ = GenerateAssets(false);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Build UGUI Prefab"))
                    BuildPrefab();
                if (GUILayout.Button("Run Full Placeholder Workflow"))
                    _ = RunFullWorkflow(true);
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox(status, MessageType.Info);

            if (currentSpec != null)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Loaded Spec", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Screen", currentSpec.screenId);
                EditorGUILayout.LabelField("Display Name", currentSpec.displayName);
                EditorGUILayout.LabelField("Assets", currentSpec.assets == null ? "0" : currentSpec.assets.Length.ToString());
                EditorGUILayout.LabelField("Panels", currentSpec.panels == null ? "0" : currentSpec.panels.Length.ToString());
                EditorGUILayout.LabelField("Texts", currentSpec.texts == null ? "0" : currentSpec.texts.Length.ToString());
            }

            if (!string.IsNullOrEmpty(codexPromptPreview))
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Codex Task Preview", EditorStyles.boldLabel);
                EditorGUILayout.TextArea(codexPromptPreview, GUILayout.MinHeight(180));
            }

            EditorGUILayout.EndScrollView();
        }

        private void CreateSampleSpec()
        {
            Directory.CreateDirectory(AIUGUIWorkflowPaths.SpecsFolder(outputRoot));
            AIUGUIDesignSpec spec = CreateDefaultInventorySpec();
            string json = JsonUtility.ToJson(spec, true);
            string path = AIUGUIWorkflowPaths.CleanAssetPath(Path.Combine(AIUGUIWorkflowPaths.SpecsFolder(outputRoot), spec.screenId + "_spec.json"));
            File.WriteAllText(path, json, Encoding.UTF8);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            specAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            currentSpec = spec;
            currentSpecJson = json;
            status = "Sample spec created: " + path;
        }

        private void LoadSpecFromSelection()
        {
            if (specAsset == null)
            {
                status = "Assign a TextAsset JSON spec first.";
                return;
            }

            try
            {
                currentSpecJson = specAsset.text;
                currentSpec = JsonUtility.FromJson<AIUGUIDesignSpec>(currentSpecJson);
                ValidateSpec(currentSpec);
                codexPromptPreview = null;
                status = "Loaded spec: " + currentSpec.screenId;
            }
            catch (Exception ex)
            {
                currentSpec = null;
                status = "Failed to load spec: " + ex.Message;
            }
        }

        private void CreateCodexImagegenTask()
        {
            if (!EnsureSpecLoaded())
                return;

            try
            {
                string path = AIUGUIAssetGenerator.WriteCodexImagegenPrompt(currentSpec, outputRoot);
                codexPromptPreview = AIUGUIAssetGenerator.ComposeCodexImagegenPrompt(currentSpec, outputRoot);
                EditorGUIUtility.systemCopyBuffer = codexPromptPreview;
                status = "Codex imagegen task written and copied to clipboard: " + path;
            }
            catch (Exception ex)
            {
                status = "Failed to create Codex task: " + ex.Message;
            }
        }

        private void CheckRequiredAssets()
        {
            if (!EnsureSpecLoaded())
                return;

            string[] missing = AIUGUIAssetGenerator.GetMissingAssetPaths(currentSpec, outputRoot);
            if (missing.Length == 0)
            {
                status = "All required PNG assets exist.";
                return;
            }

            status = "Missing " + missing.Length + " asset(s):\n" + string.Join("\n", missing);
        }

        private void ApplyImportSettings()
        {
            if (!EnsureSpecLoaded())
                return;

            try
            {
                AIUGUIAssetGenerator.ApplyImportSettingsForExistingAssets(currentSpec, outputRoot);
                status = "Sprite import settings applied for existing assets.";
            }
            catch (Exception ex)
            {
                status = "Failed to apply import settings: " + ex.Message;
            }
        }

        private void BuildFromExistingAssets()
        {
            if (!EnsureSpecLoaded())
                return;

            string[] missing = AIUGUIAssetGenerator.GetMissingAssetPaths(currentSpec, outputRoot);
            if (missing.Length > 0)
            {
                status = "Cannot build yet. Missing " + missing.Length + " asset(s):\n" + string.Join("\n", missing);
                return;
            }

            ApplyImportSettings();
            BuildPrefab();
        }

        private async Task<bool> GenerateAssets(bool placeholders)
        {
            if (!EnsureSpecLoaded())
                return false;

            busy = true;
            status = placeholders ? "Generating placeholder assets..." : "Generating GPU-Image2 assets...";
            Repaint();

            try
            {
                await AIUGUIAssetGenerator.GenerateAssets(currentSpec, outputRoot, endpoint, apiKey, model, quality, placeholders);
                status = "Assets generated under " + AIUGUIWorkflowPaths.SpritesFolder(outputRoot, currentSpec.screenId);
                return true;
            }
            catch (Exception ex)
            {
                status = "Asset generation failed: " + ex.Message;
                return false;
            }
            finally
            {
                busy = false;
                Repaint();
            }
        }

        private async Task RunFullWorkflow(bool placeholders)
        {
            bool generated = await GenerateAssets(placeholders);
            if (generated && currentSpec != null)
                BuildPrefab();
        }

        private void BuildPrefab()
        {
            if (!EnsureSpecLoaded())
                return;

            try
            {
                string prefabPath = AIUGUIPrefabBuilder.BuildPrefab(currentSpec, outputRoot);
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                status = "Prefab built: " + prefabPath;
            }
            catch (Exception ex)
            {
                status = "Prefab build failed: " + ex.Message;
            }
        }

        private bool EnsureSpecLoaded()
        {
            if (currentSpec != null)
                return true;

            LoadSpecFromSelection();
            return currentSpec != null;
        }

        private static void ValidateSpec(AIUGUIDesignSpec spec)
        {
            if (spec == null)
                throw new InvalidOperationException("Spec JSON is empty or invalid.");
            if (string.IsNullOrWhiteSpace(spec.screenId))
                throw new InvalidOperationException("screenId is required.");
            if (spec.assets == null)
                spec.assets = Array.Empty<AIUGUIAssetSpec>();
            if (spec.panels == null)
                spec.panels = Array.Empty<AIUGUIPanelSpec>();
            if (spec.texts == null)
                spec.texts = Array.Empty<AIUGUITextSpec>();
        }

        private static AIUGUIDesignSpec CreateDefaultInventorySpec()
        {
            return new AIUGUIDesignSpec
            {
                screenId = "dark_inventory",
                displayName = "Dark Fantasy Inventory",
                referenceResolution = new Vector2(1920, 1080),
                themePrompt = "dark fantasy RPG inventory UI, premium mobile game, ornate iron and gold frame, high contrast, clean empty center, no text",
                assets = new[]
                {
                    new AIUGUIAssetSpec
                    {
                        id = "panel_bg",
                        kind = "panel",
                        prompt = "large inventory panel background, ornate metal border, subtle leather surface, transparent center, no text",
                        size = "1024x1024",
                        transparent = true,
                        nineSliceBorder = 128,
                        fallbackColor = "#2A3038"
                    },
                    new AIUGUIAssetSpec
                    {
                        id = "item_slot",
                        kind = "slot",
                        prompt = "square RPG item slot frame, worn gold trim, dark inset, transparent background, no item inside",
                        size = "512x512",
                        transparent = true,
                        nineSliceBorder = 72,
                        fallbackColor = "#4B3F2B"
                    }
                },
                panels = new[]
                {
                    new AIUGUIPanelSpec
                    {
                        id = "inventory_panel",
                        assetId = "panel_bg",
                        anchorMin = new Vector2(0.08f, 0.08f),
                        anchorMax = new Vector2(0.92f, 0.88f),
                        anchoredPosition = Vector2.zero,
                        sizeDelta = Vector2.zero,
                        layout = "grid",
                        columns = 5,
                        childCount = 20,
                        cellSize = new Vector2(150, 150),
                        spacing = new Vector2(18, 18),
                        childAssetId = "item_slot"
                    }
                },
                texts = new[]
                {
                    new AIUGUITextSpec
                    {
                        id = "title",
                        parentPanelId = "inventory_panel",
                        text = "Inventory",
                        fontSize = 54,
                        color = "#F4D48A",
                        anchorMin = new Vector2(0.5f, 1f),
                        anchorMax = new Vector2(0.5f, 1f),
                        anchoredPosition = new Vector2(0, -58),
                        sizeDelta = new Vector2(720, 90)
                    }
                }
            };
        }
    }
}
