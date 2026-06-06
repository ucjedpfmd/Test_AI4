using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public sealed class OpenAIImageGeneratorUI : MonoBehaviour
{
    [SerializeField] private string endpoint = "http://localhost:8787/api/generate-image";
    [SerializeField] private InputField promptInput;
    [SerializeField] private Dropdown sizeDropdown;
    [SerializeField] private Dropdown qualityDropdown;
    [SerializeField] private Button generateButton;
    [SerializeField] private Button downloadButton;
    [SerializeField] private RawImage resultImage;
    [SerializeField] private Text statusText;
    [SerializeField] private Text historyText;

    private readonly List<GeneratedImage> recentImages = new List<GeneratedImage>(5);
    private GeneratedImage currentImage;
    private bool loading;

    private void Awake()
    {
        if (generateButton != null)
            generateButton.onClick.AddListener(OnGenerateClicked);
        if (downloadButton != null)
            downloadButton.onClick.AddListener(DownloadCurrentImage);
        UpdateState("Ready.");
    }

    private void OnGenerateClicked()
    {
        if (loading)
            return;

        string prompt = promptInput != null ? promptInput.text.Trim() : string.Empty;
        if (string.IsNullOrWhiteSpace(prompt))
        {
            UpdateState("Please enter a prompt.", true);
            return;
        }

        StartCoroutine(GenerateImage(prompt, GetSelectedSize(), GetSelectedQuality()));
    }

    private IEnumerator GenerateImage(string prompt, string size, string quality)
    {
        loading = true;
        UpdateState("Generating image...");
        SetControls(false);

        ImageRequest request = new ImageRequest { prompt = prompt, size = size, quality = quality };
        string json = JsonUtility.ToJson(request);
        using (UnityWebRequest webRequest = new UnityWebRequest(endpoint, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            webRequest.uploadHandler = new UploadHandlerRaw(body);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            yield return webRequest.SendWebRequest();

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                UpdateState(webRequest.downloadHandler.text.Length > 0 ? webRequest.downloadHandler.text : webRequest.error, true);
            }
            else
            {
                HandleImageResponse(webRequest.downloadHandler.text, prompt);
            }
        }

        loading = false;
        SetControls(true);
    }

    private void HandleImageResponse(string json, string prompt)
    {
        ImageResponse response = JsonUtility.FromJson<ImageResponse>(json);
        if (response == null || response.data == null || response.data.Length == 0 || string.IsNullOrEmpty(response.data[0].b64_json))
        {
            UpdateState("The server returned no image data.", true);
            return;
        }

        byte[] bytes = Convert.FromBase64String(response.data[0].b64_json);
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(bytes))
        {
            UpdateState("Failed to decode generated image.", true);
            return;
        }

        currentImage = new GeneratedImage
        {
            prompt = prompt,
            pngBytes = bytes,
            texture = texture,
            createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
        };

        resultImage.texture = texture;
        AddRecentImage(currentImage);
        UpdateState("Image generated.");
    }

    private void AddRecentImage(GeneratedImage image)
    {
        recentImages.Insert(0, image);
        while (recentImages.Count > 5)
        {
            GeneratedImage removed = recentImages[recentImages.Count - 1];
            if (removed.texture != null && removed.texture != image.texture)
                Destroy(removed.texture);
            recentImages.RemoveAt(recentImages.Count - 1);
        }
        UpdateHistoryText();
    }

    private void DownloadCurrentImage()
    {
        if (currentImage == null || currentImage.pngBytes == null)
        {
            UpdateState("No image to download.", true);
            return;
        }

        string directory = System.IO.Path.Combine(Application.persistentDataPath, "GeneratedImages");
        System.IO.Directory.CreateDirectory(directory);
        string file = System.IO.Path.Combine(directory, $"openai_image_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        System.IO.File.WriteAllBytes(file, currentImage.pngBytes);
        UpdateState("Saved to: " + file);
    }

    private string GetSelectedSize()
    {
        if (sizeDropdown == null || sizeDropdown.options.Count == 0)
            return "1024x1024";
        return sizeDropdown.options[sizeDropdown.value].text;
    }

    private string GetSelectedQuality()
    {
        if (qualityDropdown == null || qualityDropdown.options.Count == 0)
            return "auto";
        return qualityDropdown.options[qualityDropdown.value].text;
    }

    private void SetControls(bool enabled)
    {
        if (generateButton != null) generateButton.interactable = enabled;
        if (promptInput != null) promptInput.interactable = enabled;
        if (sizeDropdown != null) sizeDropdown.interactable = enabled;
        if (qualityDropdown != null) qualityDropdown.interactable = enabled;
        if (downloadButton != null) downloadButton.interactable = enabled && currentImage != null;
    }

    private void UpdateState(string message, bool isError = false)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = isError ? Color.red : Color.white;
        }
        if (downloadButton != null)
            downloadButton.interactable = currentImage != null && !loading;
    }

    private void UpdateHistoryText()
    {
        if (historyText == null)
            return;

        StringBuilder builder = new StringBuilder("Recent 5:\n");
        for (int i = 0; i < recentImages.Count; i++)
            builder.AppendLine($"{i + 1}. {recentImages[i].createdAt} - {recentImages[i].prompt}");
        historyText.text = builder.ToString();
    }

    [Serializable]
    private sealed class ImageRequest
    {
        public string prompt;
        public string size;
        public string quality;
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

    private sealed class GeneratedImage
    {
        public string prompt;
        public string createdAt;
        public byte[] pngBytes;
        public Texture2D texture;
    }
}
