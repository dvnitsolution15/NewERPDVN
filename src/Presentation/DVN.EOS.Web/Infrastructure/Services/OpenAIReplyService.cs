using DVN.EOS.SharedKernel.Primitives;
using DVN.EOS.WhatsApp.Application.Services;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DVN.EOS.Web.Infrastructure.Services;

public class OpenAIReplyService(IConfiguration config, ILogger<OpenAIReplyService> logger) : IAIReplyService
{
    private const string DefaultModel = "gpt-4o-mini";
    private const string Endpoint = "https://api.openai.com/v1/chat/completions";

    public async Task<(string Reply, int InputTokens, int OutputTokens, string ModelName)> GenerateReplyAsync(
        string incomingMessage, IEnumerable<string> conversationHistory,
        string? businessContext, TenantId tenantId, CancellationToken ct = default)
    {
        var apiKey = config["OpenAI:ApiKey"];
        var model = config["OpenAI:Model"] ?? DefaultModel;

        if (string.IsNullOrEmpty(apiKey) || apiKey.StartsWith("YOUR_"))
        {
            logger.LogWarning("OpenAI API key not configured. Using fallback.");
            return ("Thank you for your message. Our team will respond shortly during business hours (Mon-Fri, 9 AM - 6 PM IST).", 0, 0, "fallback");
        }

        var msgs = new List<object> { new { role = "system", content = BuildPrompt(businessContext) } };
        foreach (var h in conversationHistory.TakeLast(8))
        {
            if (h.StartsWith("Customer: ")) msgs.Add(new { role = "user", content = h[10..] });
            else if (h.StartsWith("Agent: ")) msgs.Add(new { role = "assistant", content = h[7..] });
        }
        msgs.Add(new { role = "user", content = incomingMessage });

        var body = JsonSerializer.Serialize(new { model, messages = msgs, max_tokens = 500, temperature = 0.7 });
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            var resp = await http.PostAsync(Endpoint, new StringContent(body, Encoding.UTF8, "application/json"), ct);
            var raw = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode) { logger.LogError("OpenAI error: {Body}", raw); return ("Our team will respond shortly.", 0, 0, model); }
            var doc = JsonDocument.Parse(raw);
            var text = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
            var usage = doc.RootElement.GetProperty("usage");
            return (text.Trim(), usage.GetProperty("prompt_tokens").GetInt32(), usage.GetProperty("completion_tokens").GetInt32(), model);
        }
        catch (Exception ex) { logger.LogError(ex, "OpenAI call failed"); return ("Thank you. Our team will respond shortly.", 0, 0, model); }
    }

    private static string BuildPrompt(string? ctx) => @"You are a professional customer service agent for DVN Jewelry, a B2B jewelry manufacturer (OEM/ODM/Private Label).
Help customers with: pricing, delivery, manufacturing, quality. Keep replies under 200 words. Professional but warm tone.
For quotes, collect: design reference, metal type & karat, quantity, required delivery date.
Products: Gold (9K-24K), Gold Filled, Gold Vermeil, Sterling Silver, Gemstone Jewelry. Lead time: 4-8 weeks." + (ctx != null ? "\nContext: " + ctx : "");
}