using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class OpenAIImageProxyServer : MonoBehaviour
{
    [SerializeField] private int port = 8787;
    [SerializeField] private string model = "gpt-image-1.5";
    [SerializeField] private bool startOnAwake = true;

    private HttpListener listener;
    private CancellationTokenSource cancellation;

    private void Awake()
    {
        if (startOnAwake)
            StartServer();
    }

    private void OnDestroy()
    {
        StopServer();
    }

    [ContextMenu("Start Server")]
    public void StartServer()
    {
        if (listener != null)
            return;

        listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{port}/");
        listener.Start();
        cancellation = new CancellationTokenSource();
        _ = ListenLoop(cancellation.Token);
        Debug.Log($"OpenAI image proxy listening on http://localhost:{port}/api/generate-image");
    }

    [ContextMenu("Stop Server")]
    public void StopServer()
    {
        cancellation?.Cancel();
        cancellation = null;
        if (listener == null)
            return;

        listener.Stop();
        listener.Close();
        listener = null;
    }

    private async Task ListenLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested && listener != null)
        {
            try
            {
                HttpListenerContext context = await listener.GetContextAsync();
                _ = HandleRequest(context, token);
            }
            catch (ObjectDisposedException) { }
            catch (HttpListenerException) { }
            catch (Exception ex)
            {
                Debug.LogError(ex.Message);
            }
        }
    }

    private async Task HandleRequest(HttpListenerContext context, CancellationToken token)
    {
        try
        {
            if (context.Request.HttpMethod == "OPTIONS")
            {
                WriteCorsHeaders(context.Response);
                context.Response.StatusCode = 204;
                context.Response.Close();
                return;
            }

            if (context.Request.HttpMethod != "POST" || context.Request.Url.AbsolutePath != "/api/generate-image")
            {
                await WriteJson(context.Response, 404, "{\"error\":\"Not found\"}");
                return;
            }

            string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                await WriteJson(context.Response, 500, "{\"error\":\"OPENAI_API_KEY is not set on the server machine.\"}");
                return;
            }

            string requestBody;
            using (var reader = new System.IO.StreamReader(context.Request.InputStream, context.Request.ContentEncoding))
                requestBody = await reader.ReadToEndAsync();

            ImageRequest request = JsonUtility.FromJson<ImageRequest>(requestBody);
            if (request == null || string.IsNullOrWhiteSpace(request.prompt))
            {
                await WriteJson(context.Response, 400, "{\"error\":\"Prompt is required.\"}");
                return;
            }

            string size = string.IsNullOrWhiteSpace(request.size) ? "1024x1024" : request.size;
            string quality = string.IsNullOrWhiteSpace(request.quality) ? "auto" : request.quality;
            string background = request.transparent ? "transparent" : "auto";
            string openAIRequest = $"{{\"model\":\"{EscapeJson(model)}\",\"prompt\":\"{EscapeJson(request.prompt)}\",\"size\":\"{EscapeJson(NormalizeOpenAIImageSize(size))}\",\"quality\":\"{EscapeJson(quality)}\",\"background\":\"{EscapeJson(background)}\",\"output_format\":\"png\",\"moderation\":\"auto\",\"n\":1}}";

            using (WebClient client = new WebClient())
            {
                client.Encoding = Encoding.UTF8;
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                client.Headers[HttpRequestHeader.Authorization] = "Bearer " + apiKey;
                string response = await client.UploadStringTaskAsync("https://api.openai.com/v1/images/generations", openAIRequest);
                await WriteJson(context.Response, 200, response);
            }
        }
        catch (WebException ex)
        {
            string message = ex.Message;
            if (ex.Response != null)
            {
                using (var stream = ex.Response.GetResponseStream())
                using (var reader = new System.IO.StreamReader(stream))
                    message = await reader.ReadToEndAsync();
            }
            await WriteJson(context.Response, 502, $"{{\"error\":{QuoteJson(message)}}}");
        }
        catch (Exception ex)
        {
            await WriteJson(context.Response, 500, $"{{\"error\":{QuoteJson(ex.Message)}}}");
        }
    }

    private async Task WriteJson(HttpListenerResponse response, int statusCode, string json)
    {
        WriteCorsHeaders(response);
        response.StatusCode = statusCode;
        response.ContentType = "application/json";
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
        response.Close();
    }

    private void WriteCorsHeaders(HttpListenerResponse response)
    {
        response.Headers["Access-Control-Allow-Origin"] = "*";
        response.Headers["Access-Control-Allow-Headers"] = "Content-Type";
        response.Headers["Access-Control-Allow-Methods"] = "POST, OPTIONS";
    }

    private static string QuoteJson(string value)
    {
        return "\"" + EscapeJson(value) + "\"";
    }

    private static string EscapeJson(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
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

    [Serializable]
    private sealed class ImageRequest
    {
        public string prompt;
        public string size;
        public string quality;
        public bool transparent;
    }
}
