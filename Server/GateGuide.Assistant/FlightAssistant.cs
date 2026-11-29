using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Core.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GateGuide.Assistant;

public sealed class FlightAssistant
{
    private static readonly string SystemPrompt = ReadSystemPrompt();
    private static readonly TimeZoneInfo AirportZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");

    // Remembered after the first successful call, so later requests skip models/parameters the gateway rejects.
    private static volatile string? _workingModel;
    private static volatile bool _preferCompletionTokens;
    private static volatile bool _jsonModeUnsupported;

    private readonly HttpClient _http;
    private readonly FlightEvidenceStore _store;
    private readonly AssistantOptions _options;
    private readonly ILogger<FlightAssistant> _logger;

    internal FlightAssistant(HttpClient http, FlightEvidenceStore store, IOptions<AssistantOptions> options,
        ILogger<FlightAssistant> logger)
    {
        _http = http;
        _store = store;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Static waiting-place plan for an airport, used by the demo status switch.</summary>
    public static DelayPlan GetDelayPlan(AirportCode airport, string? kind = null) =>
        DelayGuide.For(airport, kind is "delayed" or "rescheduled" or "cancelled" or "possible"
            ? new DisruptionInfo(kind, false, null)
            : null, DateTimeOffset.UtcNow);

    /// <summary>Stay options (map + three stays + bus/taxi) for the "other options" button and the demo switch.</summary>
    public static StayPlan GetStayPlan(AirportCode airport, string? trigger = null) =>
        StayGuide.For(airport, trigger == "arrival" ? "arrival" : "next_day");

    public async Task<AssistantAnswer> AskAsync(AssistantQuestion question, CancellationToken ct)
    {
        var text = question.Question;
        var history = question.History ?? [];
        var nowUtc = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, AirportZone).DateTime);
        var reference = FlightReference.Parse(text, history, today);
        var airportReply = text.Trim().TrimEnd('.', '!', '?').ToUpperInvariant() is "BTS" or "KSC";

        bool IsIntent(string message) => DelayGuide.IsDelayRequest(message) || ArrivalGuide.IsArrivalRequest(message) || StayGuide.IsStayRequest(message);
        var lastIntent = history.LastOrDefault(IsIntent);
        var previousArrival = history.LastOrDefault(ArrivalGuide.IsArrivalRequest);
        var delayRequested = DelayGuide.IsDelayRequest(text) ||
                             (airportReply && lastIntent is not null && DelayGuide.IsDelayRequest(lastIntent));
        var arrivalRequested = ArrivalGuide.IsArrivalRequest(text) ||
                               (airportReply && lastIntent is not null && ArrivalGuide.IsArrivalRequest(lastIntent));
        var stayRequested = StayGuide.IsStayRequest(text) ||
                            (StayGuide.IsOtherOptions(text) && lastIntent is not null && DelayGuide.IsDelayRequest(lastIntent)) ||
                            (airportReply && lastIntent is not null && StayGuide.IsStayRequest(lastIntent));
        var stayTrigger = delayRequested || (lastIntent is not null && DelayGuide.IsDelayRequest(lastIntent)) ? "next_day" : "arrival";
        var chatAirport = delayRequested || arrivalRequested || stayRequested
            ? FlightReference.ParseAirport(text) ??
              history.Reverse().Where(IsIntent).Select(FlightReference.ParseAirport).FirstOrDefault(code => code.HasValue)
            : null;

        if (reference.Ambiguous)
            return new("clarification_required", null, [], "Вкажи номер одного рейсу, про який хочеш запитати.");

        // No flight number: waiting places for a delay come first, then onward travel.
        if (reference.Number is null && (delayRequested || arrivalRequested || stayRequested))
        {
            if (chatAirport is not { } knownAirport)
                return new("clarification_required", null, [],
                    "Which airport are you at, Bratislava (BTS) or Košice (KSC)?");

            var requestedArrival = arrivalRequested
                ? ArrivalGuide.For(knownAirport, airportReply ? previousArrival ?? text : text)
                : null;
            var requestedDelay = delayRequested ? DelayGuide.For(knownAirport, null, nowUtc) : null;
            var requestedStay = stayRequested ? StayGuide.For(knownAirport, stayTrigger) : null;
            return new(delayRequested ? "delay" : arrivalRequested ? "arrival" : "stay", null, [],
                Arrival: requestedArrival, Delay: requestedDelay, Stay: requestedStay);
        }

        ArrivalPlan? arrival = null;
        DelayPlan? delay = null;
        StayPlan? stay = null;
        EvidenceContext? context = null;
        if (reference.Number is { } number)
        {
            if (reference.Date == DateOnly.MinValue)
                return new("clarification_required", number, [], "Уточни дату рейсу у форматі РРРР-ММ-ДД.");

            var matches = await _store.FindExactAsync(number, reference.Airport, reference.Stage,
                reference.Date ?? today.AddDays(-2), reference.Date ?? today.AddDays(2), ct);

            if (matches.Count == 0)
                return new("flight_not_found", number, [], reference.Date is null
                    ? "Не знайшов цей номер у найближчих розкладах. Перевір номер або уточни дату й аеропорт."
                    : "Не знайшов цей рейс за вказаними даними. Перевір номер, дату й аеропорт.");

            if (matches.Count > 1)
                return new("clarification_required", number, [],
                    "Знайшов кілька записів. Уточни дату, аеропорт або виліт чи приліт.", matches);

            var match = matches[0];
            context = await _store.LoadAsync(match.Id, ct);
            if (Enum.TryParse<AirportCode>(match.Airport, out var airport))
            {
                if (match.Stage == nameof(PassengerStage.Arrival) &&
                    (arrivalRequested ||
                     context?.Cards.Any(card => card.Topic == "status" && card.Text == nameof(FlightStatus.Landed) &&
                         card.Sources.Any(source => source.Freshness == "current")) == true))
                    arrival = ArrivalGuide.For(airport, text);

                // Departure that is delayed, rescheduled or cancelled (or the passenger asks where to wait).
                if (match.Stage == nameof(PassengerStage.Departure) && (delayRequested || context?.Disruption is not null))
                    delay = DelayGuide.For(airport, context?.Disruption, nowUtc);

                if (stayRequested)
                    stay = StayGuide.For(airport, match.Stage == nameof(PassengerStage.Departure) ? "next_day" : "arrival",
                        context?.LandingEtaUtc, context?.EtaSource);
            }

            if (context is null || context.Cards.Count == 0)
                return new("unavailable", number, [], "Для цього рейсу наразі немає даних із джерелами.",
                    Arrival: arrival, Delay: delay, Stay: stay);
        }

        AssistantAnswer Finish(AssistantAnswer answer) => answer with { Arrival = arrival, Delay = delay, Stay = stay };

        if (string.IsNullOrWhiteSpace(_options.ApiKey) || string.IsNullOrWhiteSpace(_options.Model))
        {
            _logger.LogError("Flight assistant is not configured: FlightAssistant:ApiKey or FlightAssistant:Model is empty. " +
                             "With Docker Compose start the stack with: docker compose --env-file perun.env up --build");
            return Finish(ProviderUnavailable(context, text));
        }

        try
        {
            var userJson = JsonSerializer.Serialize(new
            {
                question = text.Trim(),
                history,
                selectedFlight = context?.FlightNumber,
                disruption = context?.Disruption is { } d
                    ? new { kind = d.Kind, confirmed = d.Confirmed, delayMinutes = d.DelayMinutes }
                    : null,
                waitingPlacesCardShown = delay is not null,
                evidence = context?.Cards.Select(card => new
                {
                    id = card.Id, topic = card.Topic, text = card.Text,
                    freshness = card.Sources.Select(source => source.Freshness)
                })
            });

            var content = await CompleteAsync(userJson, ct);
            return content is null
                ? Finish(ProviderUnavailable(context, text))
                : Finish(InterpretReply(context, content, text));
        }
        catch (Exception error) when (!ct.IsCancellationRequested &&
            (error is HttpRequestException or OperationCanceledException or JsonException or
                KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException))
        {
            _logger.LogWarning("Flight assistant upstream failed with {ErrorType}: {Message}", error.GetType().Name, error.Message);
            return Finish(ProviderUnavailable(context, text));
        }
    }

    /// <summary>
    /// Calls the chat-completions gateway. Adapts to what the gateway accepts (token-limit parameter name, JSON mode),
    /// tries fallback models, and retries transient errors. Returns null when nothing worked.
    /// </summary>
    private async Task<string?> CompleteAsync(string userJson, CancellationToken ct)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(30));

        foreach (var model in CandidateModels())
        {
            var completionTokens = _preferCompletionTokens;
            var jsonMode = !_jsonModeUnsupported;

            for (var attempt = 0; attempt < 4 && !budget.IsCancellationRequested; attempt++)
            {
                (int Status, string Body) reply;
                try
                {
                    reply = await PostAsync(model, userJson, completionTokens, jsonMode, budget.Token);
                }
                catch (Exception error) when (!ct.IsCancellationRequested &&
                    (error is HttpRequestException or OperationCanceledException))
                {
                    _logger.LogWarning("Flight assistant call to model {Model} failed with {ErrorType}: {Message}",
                        model, error.GetType().Name, error.Message);
                    break;
                }

                if (reply.Status is >= 200 and < 300)
                {
                    var content = TryReadContent(reply.Body);
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        _workingModel = model;
                        _preferCompletionTokens = completionTokens;
                        _jsonModeUnsupported = !jsonMode;
                        return content;
                    }

                    _logger.LogWarning("Flight assistant model {Model} returned an empty message: {Body}", model, Snippet(reply.Body));
                    break;
                }

                _logger.LogWarning("Flight assistant upstream returned HTTP {StatusCode} for model {Model}: {Body}",
                    reply.Status, model, Snippet(reply.Body));

                if (reply.Status is 401 or 403)
                    return null; // credentials problem: other models will fail the same way

                if (reply.Status == 400 && !completionTokens && Mentions(reply.Body, "max_completion_tokens"))
                {
                    completionTokens = true;
                    continue;
                }

                if (reply.Status == 400 && jsonMode && (Mentions(reply.Body, "response_format") || Mentions(reply.Body, "json_object")))
                {
                    jsonMode = false;
                    continue;
                }

                if ((reply.Status is 429 or >= 500) && attempt < 2)
                {
                    try
                    {
                        await Task.Delay(400 * (attempt + 1), budget.Token);
                    }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                    {
                        break;
                    }

                    continue;
                }

                break; // unknown model or a request this model refuses: try the next candidate
            }
        }

        return null;
    }

    private async Task<(int Status, string Body)> PostAsync(string model, string userJson, bool completionTokens,
        bool jsonMode, CancellationToken ct)
    {
        var payload = new Dictionary<string, object?>
        {
            ["model"] = model,
            ["messages"] = new object[]
            {
                new { role = "system", content = SystemPrompt },
                new { role = "user", content = userJson }
            },
            [completionTokens ? "max_completion_tokens" : "max_tokens"] = 1024
        };
        if (jsonMode)
            payload["response_format"] = new { type = "json_object" };

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions") { Content = JsonContent.Create(payload) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey.Trim());
        using var response = await _http.SendAsync(request, ct);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct));
    }

    private IEnumerable<string> CandidateModels()
    {
        var models = new List<string>();
        if (_workingModel is { Length: > 0 } working)
            models.Add(working);
        models.Add(_options.Model.Trim());
        models.AddRange(_options.FallbackModels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return models.Distinct(StringComparer.Ordinal);
    }

    internal static string? TryReadContent(string body)
    {
        try
        {
            using var envelope = JsonDocument.Parse(body);
            var message = envelope.RootElement.GetProperty("choices")[0].GetProperty("message");
            if (!message.TryGetProperty("content", out var content))
                return null;

            return content.ValueKind switch
            {
                JsonValueKind.String => content.GetString(),
                JsonValueKind.Array => string.Concat(content.EnumerateArray().Select(part =>
                    part.ValueKind == JsonValueKind.Object && part.TryGetProperty("text", out var t) &&
                    t.ValueKind == JsonValueKind.String ? t.GetString() : null)),
                _ => null
            };
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            return null;
        }
    }

    /// <summary>The model sometimes wraps the JSON in Markdown fences or adds a sentence around it.</summary>
    internal static string? ExtractJson(string content)
    {
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        return start >= 0 && end > start ? content[start..(end + 1)] : null;
    }

    internal static AssistantAnswer InterpretReply(EvidenceContext? context, string content, string? question = null)
    {
        var json = ExtractJson(content);
        if (json is null)
        {
            // Plain-text reply: acceptable for casual chat, never for flight facts.
            var plain = content.Trim();
            return context is null && plain.Length is > 0 and <= 1200
                ? new("chat", null, [], plain)
                : ProviderUnavailable(context, question);
        }

        try
        {
            using var result = JsonDocument.Parse(json);
            var root = result.RootElement;
            var state = ReadString(root, "state");
            var message = ReadString(root, "message");
            var ids = root.TryGetProperty("ids", out var idList) && idList.ValueKind == JsonValueKind.Array
                ? idList.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!).ToArray()
                : [];

            if (state is "chat" or "clarification_required")
                return !string.IsNullOrWhiteSpace(message) && message.Length <= 1200
                    ? new(state, null, [], message.Trim())
                    : ProviderUnavailable(context, question);

            if (state == "out_of_scope")
                return new(state, null, [], "Я допомагаю з подорожами через аеропорти Братислави та Кошиць.");
            if (state == "unavailable")
                return new(state, context?.FlightNumber, [], "Не знайшов підтверджених даних для відповіді.");
            if (context is null || state is not ("answered" or "uncertainty"))
                return ProviderUnavailable(context, question);

            // Ignore invented ids instead of failing the whole answer.
            var byId = context.Cards.ToDictionary(card => card.Id);
            var valid = ids.Where(byId.ContainsKey).Distinct().Take(5).ToArray();
            return valid.Length == 0
                ? ProviderUnavailable(context, question)
                : AnswerWithCards(state, context, valid.Select(id => byId[id]));
        }
        catch (JsonException)
        {
            return ProviderUnavailable(context, question);
        }
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static AssistantAnswer ProviderUnavailable(EvidenceContext? context, string? question)
    {
        if (context is not null)
        {
            var basics = context.Cards.Where(card => card.Topic is "schedule" or "status" or "gate").Take(5).ToArray();
            if (basics.Length > 0)
                return AnswerWithCards("uncertainty", context, basics,
                    "Модель тимчасово недоступна. Ось базові дані рейсу з джерелами.");
        }

        return LimitedMode(context, question);
    }

    /// <summary>Never leave the passenger with a bare error: say what works without the model.</summary>
    private static AssistantAnswer LimitedMode(EvidenceContext? context, string? question)
    {
        var ukrainian = question?.Any(c => c is >= '\u0400' and <= '\u04FF') == true;
        var message = ukrainian
            ? "ШІ-модель зараз недоступна, тому я відповідаю в обмеженому режимі. Напиши номер рейсу й дату (наприклад, FR1234 2026-12-01), " +
              "і я покажу розклад, гейт і статус із джерелами. Також можу показати, де чекати при затримці (напиши «затримка BTS»), " +
              "або як дістатися з аеропорту (напиши «приліт KSC»)."
            : "The AI model is unavailable right now, so I am in limited mode. Send a flight number and date (for example FR1234 2026-12-01) " +
              "and I will show the schedule, gate and status with sources. I can also show where to wait during a delay " +
              "(write “delay BTS”) or how to get from the airport (write “arrival KSC”).";
        return new("chat", context?.FlightNumber, [], message);
    }

    private static AssistantAnswer AnswerWithCards(string state, EvidenceContext context,
        IEnumerable<EvidenceCard> selection, string? message = null)
    {
        // For a delayed, rescheduled or cancelled departure the status and the rights/steps card always come first.
        var forced = context.Disruption is null
            ? Array.Empty<EvidenceCard>()
            : context.Cards.Where(card => card.Topic is "status" or "disruption").ToArray();
        var selected = forced.Concat(selection).DistinctBy(card => card.Id).ToList();
        foreach (var topic in selected.Where(card => card.Sources.Any(s => s.Freshness == "conflicting"))
                     .Select(card => card.Topic).Distinct().ToArray())
            selected.AddRange(context.Cards.Where(card => card.Topic == topic));

        var cards = selected.DistinctBy(card => card.Id).ToArray();
        if (context.Disruption is not null)
            cards = cards.OrderBy(card => card.Topic == "disruption" ? 0 : card.Topic == "status" ? 1 : 2).ToArray();
        if (cards.Any(card => card.Sources.Any(s => s.Freshness is "stale" or "conflicting" or "needs_verification")))
            state = "uncertainty";

        return new(state, context.FlightNumber, cards, message);
    }

    /// <summary>Development-only probe: shows what the gateway accepts without exposing the API key.</summary>
    public async Task<object> DiagnoseAsync(CancellationToken ct)
    {
        var keyConfigured = !string.IsNullOrWhiteSpace(_options.ApiKey);
        var models = Array.Empty<string>();
        int? modelsStatus = null;
        string? modelsError = null;
        (int Status, string Body)? probe = null;
        string? probeError = null;

        if (keyConfigured)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "models");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey.Trim());
                using var response = await _http.SendAsync(request, ct);
                modelsStatus = (int)response.StatusCode;
                var body = await response.Content.ReadAsStringAsync(ct);
                if (response.IsSuccessStatusCode)
                {
                    using var list = JsonDocument.Parse(body);
                    models = list.RootElement.GetProperty("data").EnumerateArray()
                        .Select(m => m.TryGetProperty("id", out var id) ? id.GetString() : null)
                        .OfType<string>().Order().Take(100).ToArray();
                }
                else
                {
                    modelsError = Snippet(body);
                }
            }
            catch (Exception error) when (error is HttpRequestException or JsonException or KeyNotFoundException or
                InvalidOperationException or OperationCanceledException)
            {
                modelsError = $"{error.GetType().Name}: {error.Message}";
            }

            if (!string.IsNullOrWhiteSpace(_options.Model))
            {
                try
                {
                    probe = await PostAsync(_options.Model.Trim(),
                        "{\"question\":\"hello\",\"history\":[],\"selectedFlight\":null}", _preferCompletionTokens,
                        !_jsonModeUnsupported, ct);
                }
                catch (Exception error) when (error is HttpRequestException or OperationCanceledException)
                {
                    probeError = $"{error.GetType().Name}: {error.Message}";
                }
            }
        }

        var configured = _options.Model.Trim();
        return new
        {
            keyConfigured,
            baseUrl = _http.BaseAddress?.GetLeftPart(UriPartial.Path),
            configuredModel = configured,
            fallbackModels = _options.FallbackModels,
            workingModel = _workingModel,
            modelsStatus,
            modelsError,
            configuredModelListed = models.Contains(configured),
            availableModels = models,
            chatProbe = probe is null
                ? null
                : new
                {
                    status = probe.Value.Status,
                    ok = probe.Value.Status is >= 200 and < 300,
                    reply = Snippet(probe.Value.Body)
                },
            chatProbeError = probeError,
            hint = !keyConfigured
                ? "API key is empty. With Docker Compose use: docker compose --env-file perun.env up --build"
                : modelsStatus == 200 && models.Length > 0 && !models.Contains(configured)
                    ? "The configured model is not in availableModels. Set GATEGUIDE_OPENAI_MODEL to one of them."
                    : null
        };
    }

    private static bool Mentions(string body, string word) => body.Contains(word, StringComparison.OrdinalIgnoreCase);

    private static string Snippet(string body)
    {
        var flat = body.ReplaceLineEndings(" ");
        return flat.Length <= 300 ? flat : flat[..300] + "…";
    }

    private static string ReadSystemPrompt()
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("GateGuide.Assistant.SystemPrompt.txt")
            ?? throw new InvalidOperationException("Flight assistant system prompt is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
