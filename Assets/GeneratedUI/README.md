# AI UGUI Workflow

Open the tool from `Tools/AI UGUI Workflow`.

## Quick test

1. Assign `Assets/GeneratedUI/Specs/dark_inventory_spec.json` to `Spec JSON`.
2. Click `Load Spec`.
3. Click `Run Full Placeholder Workflow`.
4. The generated prefab is saved to `Assets/GeneratedUI/dark_inventory/Prefabs/dark_inventory.prefab`.

## Codex imagegen flow

Use this mode when you want Codex to generate images through its built-in `imagegen` capability instead of calling the OpenAI API from Unity.

1. Open `Tools/AI UGUI Workflow`.
2. Assign a spec JSON and click `Load Spec`.
3. Click `Create Codex Imagegen Task`.
4. Send the copied task text to Codex.
5. Codex generates PNG files under `Assets/GeneratedUI/<screen>/Sprites/`.
6. Return to Unity and click `Build From Existing Assets`.

This mode does not require an OpenAI API key in Unity.

## OpenAI image flow

The editor tool defaults to the official Images API endpoint:

`https://api.openai.com/v1/images/generations`

Paste your OpenAI API key into the `OpenAI API Key` field, keep the model as `gpt-image-1.5`, then click `Generate OpenAI Image Assets`.

`gpt-image-2` is not a supported Images API model name. The currently supported GPT Image model choices are `gpt-image-1.5`, `gpt-image-1`, and `gpt-image-1-mini`.

The legacy local proxy still exists in `OpenAIImageProxyServer` for runtime demos, but the editor workflow no longer depends on it.
