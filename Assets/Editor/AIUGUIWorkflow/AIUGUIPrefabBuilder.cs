using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AIUGUIWorkflow
{
    internal static class AIUGUIPrefabBuilder
    {
        public static string BuildPrefab(AIUGUIDesignSpec spec, string outputRoot)
        {
            if (spec == null)
                throw new ArgumentNullException(nameof(spec));

            Directory.CreateDirectory(AIUGUIWorkflowPaths.PrefabsFolder(outputRoot, spec.screenId));

            GameObject root = CreateRootCanvas(spec);
            Dictionary<string, RectTransform> panelsById = new Dictionary<string, RectTransform>();

            foreach (AIUGUIPanelSpec panelSpec in spec.panels)
            {
                RectTransform panel = CreatePanel(root.transform, panelSpec, spec, outputRoot);
                panelsById[panelSpec.id] = panel;
            }

            foreach (AIUGUITextSpec textSpec in spec.texts)
            {
                Transform parent = root.transform;
                if (!string.IsNullOrWhiteSpace(textSpec.parentPanelId) && panelsById.TryGetValue(textSpec.parentPanelId, out RectTransform panel))
                    parent = panel;
                CreateText(parent, textSpec);
            }

            string prefabPath = AIUGUIWorkflowPaths.PrefabPath(outputRoot, spec.screenId);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            return prefabPath;
        }

        private static GameObject CreateRootCanvas(AIUGUIDesignSpec spec)
        {
            GameObject root = new GameObject(AIUGUIWorkflowPaths.Sanitize(spec.screenId) + "_Canvas", typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            root.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = spec.referenceResolution == Vector2.zero ? new Vector2(1920, 1080) : spec.referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return root;
        }

        private static RectTransform CreatePanel(Transform parent, AIUGUIPanelSpec panelSpec, AIUGUIDesignSpec spec, string outputRoot)
        {
            GameObject panelObject = new GameObject(AIUGUIWorkflowPaths.Sanitize(panelSpec.id), typeof(RectTransform));
            panelObject.transform.SetParent(parent, false);

            RectTransform rect = panelObject.GetComponent<RectTransform>();
            ApplyRect(rect, panelSpec.anchorMin, panelSpec.anchorMax, panelSpec.anchoredPosition, panelSpec.sizeDelta);

            Image image = panelObject.AddComponent<Image>();
            Sprite sprite = LoadSprite(outputRoot, spec.screenId, panelSpec.assetId);
            image.sprite = sprite;
            image.type = HasBorder(sprite) ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;

            if (string.Equals(panelSpec.layout, "grid", StringComparison.OrdinalIgnoreCase))
                AddGridChildren(rect, panelSpec, spec, outputRoot);

            return rect;
        }

        private static void AddGridChildren(RectTransform parent, AIUGUIPanelSpec panelSpec, AIUGUIDesignSpec spec, string outputRoot)
        {
            GridLayoutGroup grid = parent.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Mathf.Max(1, panelSpec.columns);
            grid.cellSize = panelSpec.cellSize == Vector2.zero ? new Vector2(150, 150) : panelSpec.cellSize;
            grid.spacing = panelSpec.spacing;
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.padding = new RectOffset(48, 48, 108, 48);

            Sprite childSprite = LoadSprite(outputRoot, spec.screenId, panelSpec.childAssetId);
            int childCount = Mathf.Clamp(panelSpec.childCount, 0, 200);

            for (int i = 0; i < childCount; i++)
            {
                GameObject slot = new GameObject("Slot_" + (i + 1).ToString("00"), typeof(RectTransform));
                slot.transform.SetParent(parent, false);

                Image image = slot.AddComponent<Image>();
                image.sprite = childSprite;
                image.type = HasBorder(childSprite) ? Image.Type.Sliced : Image.Type.Simple;
                image.raycastTarget = true;

                Button button = slot.AddComponent<Button>();
                ColorBlock colors = button.colors;
                colors.highlightedColor = new Color(1f, 0.92f, 0.68f, 1f);
                colors.pressedColor = new Color(0.75f, 0.68f, 0.48f, 1f);
                button.colors = colors;
            }
        }

        private static void CreateText(Transform parent, AIUGUITextSpec textSpec)
        {
            GameObject textObject = new GameObject(AIUGUIWorkflowPaths.Sanitize(textSpec.id), typeof(RectTransform));
            textObject.transform.SetParent(parent, false);

            RectTransform rect = textObject.GetComponent<RectTransform>();
            ApplyRect(rect, textSpec.anchorMin, textSpec.anchorMax, textSpec.anchoredPosition, textSpec.sizeDelta);

            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.text = textSpec.text;
            text.fontSize = Mathf.Max(8, textSpec.fontSize);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.enableWordWrapping = false;

            if (ColorUtility.TryParseHtmlString(textSpec.color, out Color color))
                text.color = color;
        }

        private static void ApplyRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            rect.localScale = Vector3.one;
        }

        private static Sprite LoadSprite(string outputRoot, string screenId, string assetId)
        {
            if (string.IsNullOrWhiteSpace(assetId))
                return null;

            string path = AIUGUIWorkflowPaths.SpritePath(outputRoot, screenId, assetId);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static bool HasBorder(Sprite sprite)
        {
            return sprite != null && sprite.border.sqrMagnitude > 0.01f;
        }
    }
}
