using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Godot;

public class SoftServeRunner
{
    private const string SOFTSERVE_URL = "https://softserve.harding.edu/";
    private static string PLAYER_NAME = "team6-ai";
    private const string PLAYER_EMAIL = "wheavin@harding.edu";
    private static string EVENT_NAME = "final";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly System.Net.Http.HttpClient _http;
    private readonly AIHelper _ai;

    public bool IsRunning { get; private set; }

    public event Action<string>? StatusChanged;
    public event Action<string>? MoveSubmitted;

    public SoftServeRunner()
    {
        _http = new System.Net.Http.HttpClient
        {
            BaseAddress = new Uri(SOFTSERVE_URL)
        };

        _ai = new AIHelper();
    }

    public async Task StartAsync(CancellationToken cancellationToken, string teamName, string eventName)
    {
        PLAYER_NAME = teamName;

        EVENT_NAME = eventName;

        if (IsRunning)
            return;

        IsRunning = true;

        try
        {
            string token = await GetOrCreateTokenAsync(_http);

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var playReq = new PlayStateRequest
                    {
                        Event = EVENT_NAME,
                        Player = PLAYER_NAME,
                        Token = token
                    };

                    using var playResp = await _http.PostAsJsonAsync("/aivai/play-state", playReq, JsonOpts, cancellationToken);

                    GD.Print($"play-state status: {(int)playResp.StatusCode} {playResp.StatusCode}");

                    if (!playResp.IsSuccessStatusCode)
                    {
                        string body = await playResp.Content.ReadAsStringAsync();
                        GD.PrintErr($"play-state failed: {body}");
                    }

                    if (playResp.StatusCode == HttpStatusCode.NoContent)
                    {
                        StatusChanged?.Invoke("Waiting for move...");
                        await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                        continue;
                    }

                    playResp.EnsureSuccessStatusCode();

                    var playData = await playResp.Content.ReadFromJsonAsync<PlayStateResponse>(JsonOpts, cancellationToken);
                    if (playData is null)
                        throw new Exception("Failed to parse /aivai/play-state response.");

                    string state = playData.State;
                    int actionId = playData.ActionId;

                    StatusChanged?.Invoke($"Got state: {state}");

                    var actionsResp = await _http.GetFromJsonAsync<ActionsResponse>($"/state/{state}/actions", JsonOpts, cancellationToken);
                    if (actionsResp?.Actions is null || actionsResp.Actions.Length == 0)
                        throw new Exception("No actions returned from /state/{state}/actions.");

                    string action = _ai.getMoveFromAI(state);

                    StatusChanged?.Invoke($"Submitting action: {action}");

                    var submitReq = new SubmitActionRequest
                    {
                        Action = action,
                        ActionId = actionId,
                        Player = PLAYER_NAME,
                        Token = token
                    };

                    using var submitResp = await _http.PostAsJsonAsync("/aivai/submit-action", submitReq, JsonOpts, cancellationToken);
                    GD.Print($"submit-action status: {(int)submitResp.StatusCode} {submitResp.StatusCode}");

                    if (!submitResp.IsSuccessStatusCode)
                    {
                        string body = await submitResp.Content.ReadAsStringAsync();
                        GD.PrintErr($"submit-action failed: {body}");
                    }
                    submitResp.EnsureSuccessStatusCode();

                    var submitData = await submitResp.Content.ReadFromJsonAsync<SubmitActionResponse>(JsonOpts, cancellationToken);
                    if (submitData is null)
                        throw new Exception("Failed to parse /aivai/submit-action response.");

                    MoveSubmitted?.Invoke($"Winner: {submitData.Winner}");
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception e)
                {
                    StatusChanged?.Invoke($"Error: {e.Message}");
                    await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
                }
            }
        }
        finally
        {
            IsRunning = false;
            StatusChanged?.Invoke("Stopped.");
        }
    }

    private static async Task<string> GetOrCreateTokenAsync(System.Net.Http.HttpClient http)
    {
        string tokenFile = ProjectSettings.GlobalizePath($"team6-ai_token.txt");

        if (File.Exists(tokenFile))
        {
            string existing = await File.ReadAllTextAsync(tokenFile);
            if (!string.IsNullOrWhiteSpace(existing))
                return existing.Trim();
        }

        var createReq = new CreatePlayerRequest
        {
            Name = PLAYER_NAME,
            Email = PLAYER_EMAIL
        };

        using var resp = await http.PostAsJsonAsync("/player/create", createReq, JsonOpts);
        GD.Print($"create status: {(int)resp.StatusCode} {resp.StatusCode}");

                    if (!resp.IsSuccessStatusCode)
                    {
                        string body = await resp.Content.ReadAsStringAsync();
                        GD.PrintErr($"create failed: {body}");
                    }
        resp.EnsureSuccessStatusCode();

        var createData = await resp.Content.ReadFromJsonAsync<CreatePlayerResponse>(JsonOpts);
        if (createData is null || string.IsNullOrWhiteSpace(createData.Token))
            throw new Exception("Failed to parse token from /player/create response.");

        string token = createData.Token.Trim();
        await File.WriteAllTextAsync(tokenFile, token);

        return token;
    }

    private sealed class CreatePlayerRequest
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("email")]
        public string Email { get; set; } = "";
    }

    private sealed class CreatePlayerResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = "";
    }

    private sealed class PlayStateRequest
    {
        [JsonPropertyName("event")]
        public string Event { get; set; } = "";

        [JsonPropertyName("player")]
        public string Player { get; set; } = "";

        [JsonPropertyName("token")]
        public string Token { get; set; } = "";
    }

    private sealed class PlayStateResponse
    {
        [JsonPropertyName("state")]
        public string State { get; set; } = "";

        [JsonPropertyName("action_id")]
        public int ActionId { get; set; }
    }

    private sealed class ActionsResponse
    {
        [JsonPropertyName("actions")]
        public string[] Actions { get; set; } = Array.Empty<string>();
    }

    private sealed class SubmitActionRequest
    {
        [JsonPropertyName("action")]
        public string Action { get; set; } = "";

        [JsonPropertyName("action_id")]
        public int ActionId { get; set; }

        [JsonPropertyName("player")]
        public string Player { get; set; } = "";

        [JsonPropertyName("token")]
        public string Token { get; set; } = "";
    }

    private sealed class SubmitActionResponse
    {
        [JsonPropertyName("winner")]
        public string Winner { get; set; } = "";
    }
}