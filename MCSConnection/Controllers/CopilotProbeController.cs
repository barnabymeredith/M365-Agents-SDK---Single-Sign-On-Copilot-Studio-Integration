using Microsoft.Agents.CopilotStudio.Client;
using Microsoft.Agents.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;

[Authorize]
public class CopilotProbeController : Controller
{
    private readonly CopilotClient _client;

    public CopilotProbeController(CopilotClient client)
    {
        _client = client;
    }

    [HttpGet("/copilot/probe")]
    public async Task<IActionResult> Probe(CancellationToken ct)
    {
        try
        {
            string? conversationId = null;

            await foreach (var act in _client.StartConversationAsync(true, ct))
            {
                conversationId ??= act.Conversation?.Id;
                if (conversationId is not null) break;
            }

            // Collect AskQuestionAsync output first
            var activities = new List<IActivity>();

            await foreach (var act in _client.AskQuestionAsync(
                               "What's the weather in London?",
                               conversationId!,
                               ct))
            {
                activities.Add(act);
            }

            // Then process them after
            string? reply = null;

            foreach (var act in activities)
            {
                Console.WriteLine(act.Type);
                Console.WriteLine(act.Text);

                if (act.Type == "message" && !string.IsNullOrWhiteSpace(act.Text))
                {
                    reply = act.Text;
                    break;
                }
            }

            return Ok(new
            {
                user = User.Identity?.Name,
                conversationId,
                reply
            });
        }
        catch (MicrosoftIdentityWebChallengeUserException ex)
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("Probe", "CopilotProbe")
            };

            properties.Items["scopes"] = string.Join(" ", ex.Scopes);

            return Challenge(
                properties,
                OpenIdConnectDefaults.AuthenticationScheme);
        }
    }
}