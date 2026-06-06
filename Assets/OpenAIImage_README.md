# OpenAI GPT Image 2 Unity 接入说明

## 文件

- `Assets/OpenAIImageProxyServer.cs`
  - 本地后端代理。
  - 在 Unity 运行时启动 `http://localhost:8787/api/generate-image`。
  - API Key 只从服务端环境变量 `OPENAI_API_KEY` 读取，不暴露到 UI。

- `Assets/OpenAIImageGeneratorUI.cs`
  - Unity UI 逻辑。
  - 包含 Prompt、尺寸、质量、生成、下载、最近 5 张记录、loading 和错误提示。

- `Assets/Scenes/SampleScene.unity/OpenAI Image Generator UI`
  - 已创建好的测试 UI 和代理服务对象。

## 使用前配置

在启动 Unity 前设置环境变量：

Windows PowerShell：

```powershell
setx OPENAI_API_KEY "你的 API Key"
```

设置后需要重新打开 Unity，让 Unity 进程能读取环境变量。

## 使用方式

1. 打开 `Assets/Scenes/SampleScene.unity`。
2. 进入 Play Mode。
3. 左侧 UI 输入 Prompt。
4. 选择 Size：
   - `1024x1024`
   - `1024x1536`
   - `1536x1024`
5. 选择 Quality：
   - `auto`
   - `low`
   - `medium`
   - `high`
6. 点击 `Generate`。
7. 生成成功后，图片显示在右侧。
8. 点击 `Download` 可保存 PNG 到：

```text
Application.persistentDataPath/GeneratedImages
```

Unity Console / UI 状态栏会显示实际保存路径。

## 最近 5 张

最近 5 张生成图保存在运行时本地状态里：

- 不写入磁盘。
- 不跨 Play Mode 保存。
- UI 会显示最近 5 条 prompt 和生成时间。

## 安全说明

- 前端 / Unity UI 不保存 API Key。
- API Key 不出现在 Inspector。
- API Key 只由 `OpenAIImageProxyServer` 从服务器环境变量读取。

## 注意

当前实现适合 Unity Editor / 本机测试。
如果要发布给玩家使用，不应让客户端直接运行代理服务；应把 `/api/generate-image` 放到真正的远程后端服务器上。
