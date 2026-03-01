using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Creeper.Core;

//run client with this command: dotnet run --project .\Creeper.Cli\Creeper.Cli.csproj

public class SoftServeRunner
{
    private const string SOFTSERVE_URL = "https://softserve.harding.edu/";
    private const string PLAYER_NAME = "team6-ai";
    private const string PLAYER_EMAIL = "wheavin@harding.edu";
    private const string EVENT_NAME = "midterm";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task Main()
    {
        using var http = new HttpClient
        {
            BaseAddress = new Uri(SOFTSERVE_URL)
        };

        string token = await GetOrCreateTokenAsync(http);

        var rng = new Random();

        AIHelper ai = new AIHelper();

        while (true)
        {
            try {
                // POST /aivai/play-state
                var playReq = new PlayStateRequest
                {
                    Event = EVENT_NAME,
                    Player = PLAYER_NAME,
                    Token = token
                };

                using var playResp = await http.PostAsJsonAsync("/aivai/play-state", playReq, JsonOpts);

                // If 204: no move waiting
                if (playResp.StatusCode == HttpStatusCode.NoContent)
                {
                    Console.WriteLine("Waiting for move");
                    await Task.Delay(TimeSpan.FromSeconds(5));
                    continue;
                }

                // Throw on other non-success responses
                playResp.EnsureSuccessStatusCode();

                var playData = await playResp.Content.ReadFromJsonAsync<PlayStateResponse>(JsonOpts);
                if (playData is null)
                    throw new Exception("Failed to parse /aivai/play-state response.");

                string state = playData.State;
                int actionId = playData.ActionId;

                Console.WriteLine($"state:\t{state}");

                //prettyPrint(state);

                // GET /state/{state}/actions
                var actionsResp = await http.GetFromJsonAsync<ActionsResponse>($"/state/{state}/actions", JsonOpts);
                if (actionsResp?.Actions is null || actionsResp.Actions.Length == 0)
                    throw new Exception("No actions returned from /state/{state}/actions.");

                string action = ai.getMoveFromAI(state);

                // // Simulate thinking time
                // await Task.Delay(TimeSpan.FromSeconds(2));

                Console.WriteLine($"action:\t{action}");

                // POST /aivai/submit-action
                var submitReq = new SubmitActionRequest
                {
                    Action = action,
                    ActionId = actionId,
                    Player = PLAYER_NAME,
                    Token = token
                };

                using var submitResp = await http.PostAsJsonAsync("/aivai/submit-action", submitReq, JsonOpts);
                submitResp.EnsureSuccessStatusCode();

                var submitData = await submitResp.Content.ReadFromJsonAsync<SubmitActionResponse>(JsonOpts);
                if (submitData is null)
                    throw new Exception("Failed to parse /aivai/play-state response.");

                Console.WriteLine($"result:\t{submitData.Winner}");
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                await Task.Delay(TimeSpan.FromSeconds(2));
                continue;
            }
        }
    }

    private static async Task<string> GetOrCreateTokenAsync(HttpClient http)
    {
        string tokenFile = $"Creeper.Cli/{PLAYER_NAME}_token.txt";

        // Load token if present
        if (File.Exists(tokenFile))
        {
            string existing = await File.ReadAllTextAsync(tokenFile);
            if (!string.IsNullOrWhiteSpace(existing))
                return existing.Trim();
        }

        // Otherwise: POST /player/create
        var createReq = new CreatePlayerRequest
        {
            Name = PLAYER_NAME,
            Email = PLAYER_EMAIL
        };

        using var resp = await http.PostAsJsonAsync("/player/create", createReq, JsonOpts);
        Console.WriteLine(resp.RequestMessage);
        resp.EnsureSuccessStatusCode();

        var createData = await resp.Content.ReadFromJsonAsync<CreatePlayerResponse>(JsonOpts);
        if (createData is null || string.IsNullOrWhiteSpace(createData.Token))
            throw new Exception("Failed to parse token from /player/create response.");

        string token = createData.Token.Trim();

        // Save for next time
        await File.WriteAllTextAsync(tokenFile, token);

        return token;
    }

    public static void prettyPrint(string s)
{
    Console.WriteLine(s.Length);

    for (int pin = 0; pin < 49; pin++) {
        Console.Write(s[pin]);    
        if ((pin+1) % 7 == 0)
        {
            Console.WriteLine();
        }
    }
    
    Console.WriteLine();

    for (int pin = 0; pin < 36; pin++) {
        Console.Write(s[pin + 49]);    
        if ((pin+1) % 6 == 0)
        {
            Console.WriteLine();
        }
    }

    Console.WriteLine();

    Console.WriteLine(s[s.Length - 1]);


}

    // ---- DTOs ----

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
        public int ActionId { get; set; } = 0;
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
        public int ActionId { get; set; } = 0;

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