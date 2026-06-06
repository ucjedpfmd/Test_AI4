using System;
using UnityEngine;

namespace AIUGUIWorkflow
{
    [Serializable]
    public sealed class AIUGUIDesignSpec
    {
        public string screenId = "inventory_dark";
        public string displayName = "Dark Inventory";
        public Vector2 referenceResolution = new Vector2(1920, 1080);
        public string themePrompt = "dark fantasy mobile RPG UI, ornate metal frame, readable, game ready";
        public AIUGUIAssetSpec[] assets = Array.Empty<AIUGUIAssetSpec>();
        public AIUGUIPanelSpec[] panels = Array.Empty<AIUGUIPanelSpec>();
        public AIUGUITextSpec[] texts = Array.Empty<AIUGUITextSpec>();
    }

    [Serializable]
    public sealed class AIUGUIAssetSpec
    {
        public string id = "panel_bg";
        public string kind = "panel";
        public string prompt = "dark fantasy panel background, transparent center, ornate metal border";
        public string size = "1024x1024";
        public bool transparent = true;
        public int nineSliceBorder = 96;
        public string fallbackColor = "#28313A";
    }

    [Serializable]
    public sealed class AIUGUIPanelSpec
    {
        public string id = "main_panel";
        public string assetId = "panel_bg";
        public Vector2 anchorMin = new Vector2(0.08f, 0.08f);
        public Vector2 anchorMax = new Vector2(0.92f, 0.88f);
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public string layout = "none";
        public int columns = 5;
        public int childCount = 20;
        public Vector2 cellSize = new Vector2(150, 150);
        public Vector2 spacing = new Vector2(18, 18);
        public string childAssetId = "item_slot";
    }

    [Serializable]
    public sealed class AIUGUITextSpec
    {
        public string id = "title";
        public string parentPanelId = "main_panel";
        public string text = "Inventory";
        public int fontSize = 48;
        public string color = "#F6E7B4";
        public Vector2 anchorMin = new Vector2(0.5f, 1f);
        public Vector2 anchorMax = new Vector2(0.5f, 1f);
        public Vector2 anchoredPosition = new Vector2(0, -54);
        public Vector2 sizeDelta = new Vector2(800, 80);
    }
}
