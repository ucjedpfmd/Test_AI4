# Codex + Imagegen + Unity UGUI 工作流指南

本文档用于说明如何在 Unity 项目中使用 **Codex + imagegen + AI UGUI Workflow** 生成游戏 UI 资产，并自动组装为 **UGUI Prefab**。

## 目标

通过自然语言、UI 参考图或 JSON 规格文件，快速生成 Unity 游戏 UI 初版：

```text
UI 需求 / 参考图
  ↓
Codex 生成 Unity UI Spec(JSON)
  ↓
Codex 使用 imagegen 生成 UI 图片资产
  ↓
图片保存到 Unity Assets 目录
  ↓
Unity 工具设置 Sprite / 9-slice
  ↓
Unity 工具生成 UGUI Prefab
```

## 适用场景

- 背包 UI
- 商店 UI
- 主菜单
- 角色面板
- 战斗 HUD
- 技能栏
- 弹窗
- 任务面板
- 活动界面

## 前置条件

### Unity

推荐版本：

```text
Unity 2022.3 LTS 或以上
```

项目需要启用：

```text
com.unity.ugui
com.unity.textmeshpro
```

### Codex

需要能使用 Codex，并且 Codex 当前环境中具备 `imagegen` 能力。

此工作流的 **Codex imagegen 模式不需要 OpenAI API Key**。

## 安装文件

将以下脚本放入 Unity 项目：

```text
Assets/Editor/AIUGUIWorkflow/
  AIUGUIWorkflowModels.cs
  AIUGUIWorkflowPaths.cs
  AIUGUIAssetGenerator.cs
  AIUGUIPrefabBuilder.cs
  AIUGUIWorkflowWindow.cs
  AIUGUIWorkflowMenu.cs
```

示例资源目录：

```text
Assets/GeneratedUI/
  Specs/
    dark_inventory_spec.json

  dark_inventory/
    Sprites/
      panel_bg.png
      item_slot.png

    Prefabs/
      dark_inventory.prefab
```

安装后，Unity 菜单中会出现：

```text
Tools -> AI UGUI Workflow
Tools -> AI UGUI Workflow -> Build Dark Inventory Example
```

## 核心概念

### Unity UI Spec(JSON)

UI Spec 是这个流程的核心输入文件，用来描述一个 UI 页面需要哪些资源、哪些面板、哪些文本和布局。

示例路径：

```text
Assets/GeneratedUI/Specs/dark_inventory_spec.json
```

示例结构：

```json
{
  "screenId": "dark_inventory",
  "displayName": "Dark Fantasy Inventory",
  "referenceResolution": {
    "x": 1920,
    "y": 1080
  },
  "themePrompt": "dark fantasy RPG inventory UI, ornate iron and gold frame",
  "assets": [],
  "panels": [],
  "texts": []
}
```

### assets

描述需要生成的图片资产，例如：

- 面板背景
- 物品格
- 按钮背景
- 图标框
- 分割线
- 标签页背景

### panels

描述 UGUI 中的面板结构，例如：

- 主面板
- 左侧栏
- 网格区域
- 底部按钮区域

### texts

描述 UGUI 文本节点，例如：

- 标题
- 按钮文字
- 数值标签

## 推荐工作流一：从 JSON 生成 UI

### 1. 打开 Unity 工具

在 Unity 菜单中打开：

```text
Tools -> AI UGUI Workflow
```

### 2. 选择 Spec JSON

在 `Spec JSON` 字段中选择：

```text
Assets/GeneratedUI/Specs/dark_inventory_spec.json
```

点击：

```text
Load Spec
```

### 3. 创建 Codex 图片生成任务

点击：

```text
Create Codex Imagegen Task
```

工具会生成一段给 Codex 使用的任务文本，并自动复制到剪贴板。

### 4. 让 Codex 生成图片

把复制的任务发给 Codex。

Codex 会使用 `imagegen` 生成图片，并保存到：

```text
Assets/GeneratedUI/<screenId>/Sprites/
```

例如：

```text
Assets/GeneratedUI/dark_inventory/Sprites/panel_bg.png
Assets/GeneratedUI/dark_inventory/Sprites/item_slot.png
```

### 5. 检查图片是否齐全

回到 Unity，点击：

```text
Check Required Assets
```

如果缺少图片，工具会列出缺失路径。

### 6. 构建 UGUI Prefab

图片齐全后，点击：

```text
Build From Existing Assets
```

工具会自动：

- 导入 PNG
- 设置 Texture Type 为 Sprite
- 设置 alpha
- 设置 9-slice border
- 创建 UGUI Canvas
- 创建面板和网格
- 创建文本节点
- 保存 Prefab

输出路径：

```text
Assets/GeneratedUI/<screenId>/Prefabs/<screenId>.prefab
```

## 推荐工作流二：从 UI 参考图生成 JSON

可以把 UI 原型图、截图、参考图或手绘图交给 Codex，让 Codex 先生成 Spec JSON。

流程：

```text
参考图
  ↓
Codex 分析布局
  ↓
Codex 生成 Unity UI Spec(JSON)
  ↓
Unity 工具加载 JSON
  ↓
Codex imagegen 生成图片
  ↓
Unity 构建 Prefab
```

给 Codex 的示例请求：

```text
请根据这张 UI 参考图，生成一个 Unity UGUI 用的 UI Spec JSON。

要求：
1. 目标分辨率：1920x1080
2. UI 类型：背包界面
3. 输出到：Assets/GeneratedUI/Specs/inventory_reference_spec.json
4. assets 中列出所有需要生成的图片资源
5. panels 中描述主要 UGUI 布局
6. texts 中描述标题和按钮文字
```

Codex 会生成类似：

```text
Assets/GeneratedUI/Specs/inventory_reference_spec.json
```

之后按“从 JSON 生成 UI”的流程继续执行。

## 示例测试

当前项目中已有一个测试例子：

```text
Spec:
Assets/GeneratedUI/Specs/dark_inventory_spec.json

Sprites:
Assets/GeneratedUI/dark_inventory/Sprites/panel_bg.png
Assets/GeneratedUI/dark_inventory/Sprites/item_slot.png

Prefab:
Assets/GeneratedUI/dark_inventory/Prefabs/dark_inventory.prefab
```

可直接在 Unity 菜单运行：

```text
Tools -> AI UGUI Workflow -> Build Dark Inventory Example
```

或手动：

```text
Tools -> AI UGUI Workflow
Load Spec
Build From Existing Assets
```

## OpenAI API 模式

工具中也保留了 API 模式：

```text
Generate OpenAI Image Assets
```

该模式需要 OpenAI Platform API Key。

如果没有 API Key，请使用推荐的 **Codex imagegen 模式**。

注意：

```text
ChatGPT Plus 订阅不能直接作为 OpenAI API Key 使用。
```

## 常见问题

### 1. Unity 里没有菜单

检查脚本是否在：

```text
Assets/Editor/AIUGUIWorkflow/
```

如果不在 `Editor` 目录下，Unity 不会把它们当作编辑器脚本编译。

### 2. Prefab 生成后图片不显示

先点击：

```text
Apply Import Settings
```

再点击：

```text
Build From Existing Assets
```

### 3. 提示缺少图片

点击：

```text
Create Codex Imagegen Task
```

把任务交给 Codex 生成缺失图片。

### 4. 生成图片风格不对

修改 Spec JSON 中的：

```text
themePrompt
assets[].prompt
```

然后重新让 Codex 生成图片。

### 5. 九宫格拉伸不好看

调整 Spec JSON 中对应 asset 的：

```text
nineSliceBorder
```

例如：

```json
{
  "id": "panel_bg",
  "nineSliceBorder": 128
}
```

## 团队协作建议

推荐把以下内容提交到版本库：

```text
Assets/Editor/AIUGUIWorkflow/
Assets/GeneratedUI/Specs/
Assets/GeneratedUI/<screenId>/Sprites/
Assets/GeneratedUI/<screenId>/Prefabs/
```

不建议提交：

```text
个人 API Key
本地临时生成目录
Unity Library/
Unity Temp/
```

## 一句话总结

这个方案是：

```text
用 JSON 描述 UI，用 Codex imagegen 生成图片，用 Unity Editor 工具把图片自动组装成 UGUI Prefab。
```
