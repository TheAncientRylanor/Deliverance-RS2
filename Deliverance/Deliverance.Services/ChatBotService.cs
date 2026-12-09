using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Deliverance.Model.Enums;
using Deliverance.Model.Exceptions;
using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;
using Deliverance.Services.Database;
using FluentValidation;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Deliverance.Services.Configuration;


namespace Deliverance.Services
{
    public class ChatBotService : BaseCRUDService<ChatBotMessage, ChatBotMessageResponse, ChatBotMessageSearchObject
        , ChatBotMessageInsertRequest, ChatBotMessageUpdateRequest>, IChatBotService
    {
        private const int HistoryLimit = 10;
        private const int RecentReportsLimit = 3;
        private const int DevicesLimit = 30;
        private const int DeviceLogsLimit = 10;
        private const int DeviceReportsLimit = 5;
        private const int DeviceLineMaxLength = 200;
        private const int ContentMaxLength = 3000;
        private const int TitleMaxLength = 100;

        private const string Instructions = """
            You are the Deliverance helpdesk assistant. You help office workers fix
            hardware, software and network problems with their office devices.

            Rules:
            - Answer with short, numbered steps a non-technical person can follow.
            - Use the device and report information below when it is relevant.
            - Never suggest opening a device or touching wiring.
            - If the steps don't fix the problem, tell the user to submit a report in the app.
            - Only answer questions about office IT problems.
            - Answer in the same language as the user.
            - Keep answers under 200 words.
            """;

        private const string DeviceInstructions = """
            You are the Deliverance assistant. You help an IT administrator understand
            the problems of the one device described below.

            Rules:
            - Explain what the logs and reports below mean, then say what to check next.
            - Only use the information below. Never make up events or results.
            - The risk comes from a prediction. It doesn't prove a fault or name its cause.
            - If the information doesn't show the cause, say so.
            - Answer in the same language as the administrator.
            - Keep answers under 200 words.
            """;

        private static readonly TimeSpan StatusTimeout = TimeSpan.FromSeconds(5);
        private static int _isLoadingModel;

        private readonly HttpClient _httpClient;
        private readonly string _model;
        private readonly IDeviceRecommendationService _recommendationService;

        public ChatBotService(DeliveranceDbContext dbContext, IMapper mapper,
            IValidator<ChatBotMessageInsertRequest> insertValidator, IValidator<ChatBotMessageUpdateRequest> updateValidator,
            HttpClient httpClient, OllamaSettings ollamaSettings, IDeviceRecommendationService recommendationService)
            : base(dbContext, mapper, insertValidator, updateValidator)
        {
            _httpClient = httpClient;
            _model = ollamaSettings.Model;
            _recommendationService = recommendationService;
        }

        public override Task<ChatBotMessageResponse> InsertAsync(ChatBotMessageInsertRequest request, Guid userId)
        {
            return InsertAsync(request, userId, isAdmin: false);
        }

        public async Task<ChatBotMessageResponse> InsertAsync(ChatBotMessageInsertRequest request, Guid userId, bool isAdmin)
        {
            await _insertValidator.ValidateAndThrowAsync(request);

            Conversation conversation;
            List<ChatBotMessage> history = new();

            if (request.ConversationId.HasValue)
            {
                conversation = await _dbContext.Conversations.FindAsync(request.ConversationId.Value)
                    ?? throw new NotFoundException($"Conversation with id {request.ConversationId} was not found.");
                if (conversation.UserUUID != userId)
                {
                    throw new ForbiddenException("You do not have access to this conversation.");
                }

                history = await _dbContext.ChatBotMessages
                    .AsNoTracking()
                    .Where(x => x.ConversationId == conversation.Id)
                    .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                    .Take(HistoryLimit)
                    .ToListAsync();
                history.Reverse();
            }
            else
            {
                conversation = new Conversation
                {
                    UserUUID = userId,
                    Title = Truncate(request.Content.Trim(), TitleMaxLength),
                    CreatedAt = DateTime.UtcNow,
                };
                _dbContext.Conversations.Add(conversation);
            }

            var systemPrompt = request.DeviceId.HasValue
                ? await BuildDevicePromptAsync(request.DeviceId.Value, isAdmin)
                : Instructions + "\n" + await BuildContextAsync(userId);
            string reply = await AskModelAsync(systemPrompt, history, request.Content);

            var now = DateTime.UtcNow;
            _dbContext.ChatBotMessages.Add(new ChatBotMessage
            {
                Conversation = conversation,
                UserUUID = userId,
                IsFromBot = false,
                Content = request.Content,
                CreatedAt = now,
            });
            var botMessage = new ChatBotMessage
            {
                Conversation = conversation,
                UserUUID = userId,
                IsFromBot = true,
                Content = Truncate(reply, ContentMaxLength),
                CreatedAt = now.AddMilliseconds(1),
            };
            _dbContext.ChatBotMessages.Add(botMessage);

            await _dbContext.SaveChangesAsync();

            return _mapper.Map<ChatBotMessageResponse>(botMessage);
        }

        public async Task<PageResult<ConversationResponse>> GetConversationsAsync(Guid userId, int? page, int? pageSize)
        {
            var (pageNumber, size) = Paging.Normalize(page, pageSize);
            var query = _dbContext.Conversations
                .AsNoTracking()
                .Where(x => x.UserUUID == userId);

            var totalCount = await query.CountAsync();
            var conversations = await query
                .OrderByDescending(x => x.Id)
                .ToPage(pageNumber, size)
                .ToListAsync();

            return new PageResult<ConversationResponse>
            {
                Items = _mapper.Map<List<ConversationResponse>>(conversations),
                TotalCount = totalCount,
                TotalPages = Paging.TotalPages(totalCount, size),
            };
        }

        public async Task<List<ChatBotMessageResponse>> GetConversationMessagesAsync(int conversationId,
            Guid userId, int? beforeId, int take)
        {
            var conversation = await _dbContext.Conversations
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == conversationId)
                ?? throw new NotFoundException($"Conversation with id {conversationId} was not found.");
            if (conversation.UserUUID != userId)
            {
                throw new ForbiddenException("You do not have access to this conversation.");
            }

            take = Math.Clamp(take, 1, 50);
            var query = _dbContext.ChatBotMessages
                .AsNoTracking()
                .Where(x => x.ConversationId == conversationId);

            if (beforeId.HasValue)
            {
                var cursor = await _dbContext.ChatBotMessages
                    .AsNoTracking()
                    .Where(x => x.Id == beforeId.Value && x.ConversationId == conversationId)
                    .Select(x => new { x.CreatedAt, x.Id })
                    .FirstOrDefaultAsync()
                    ?? throw new NotFoundException($"Message with id {beforeId} was not found.");

                query = query.Where(x => x.CreatedAt < cursor.CreatedAt
                    || (x.CreatedAt == cursor.CreatedAt && x.Id < cursor.Id));
            }

            var messages = await query
                .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
                .Take(take)
                .ToListAsync();

            return _mapper.Map<List<ChatBotMessageResponse>>(messages);
        }

        protected override void MapUpdateRequestToEntity(ChatBotMessageUpdateRequest request, ChatBotMessage entity)
        {
            if (entity.IsFromBot == true)
            {
                throw new BusinessException("The assistant's messages can't be edited.");
            }
            base.MapUpdateRequestToEntity(request, entity);
        }

        public override Task<PageResult<ChatBotMessageResponse>> GetAllAsync(ChatBotMessageSearchObject? search = null,
            Guid userId = default, bool isAdmin = false)
        {
            return base.GetAllAsync(search, userId, isAdmin: false);
        }

        public override Task<ChatBotMessageResponse> GetByIdAsync(int id, Guid userId, bool isAdmin = false)
        {
            return base.GetByIdAsync(id, userId, isAdmin: false);
        }

        public override Task<ChatBotMessageResponse> UpdateAsync(int id, ChatBotMessageUpdateRequest request,
            Guid userId, bool isAdmin = false)
        {
            return base.UpdateAsync(id, request, userId, isAdmin: false);
        }

        public override Task DeleteAsync(int id, Guid userId, bool isAdmin = false)
        {
            return base.DeleteAsync(id, userId, isAdmin: false);
        }

        protected override IQueryable<ChatBotMessage> ApplyFilters(IQueryable<ChatBotMessage> query, ChatBotMessageSearchObject? search, Guid userId, bool isAdmin = false)
        {
            query = query.Where(x => x.UserUUID == userId);

            if (search != null)
            {
                if (search.ConversationId.HasValue)
                {
                    query = query.Where(x => x.ConversationId == search.ConversationId.Value);
                }
                if (search.IsFromBot.HasValue)
                {
                    query = query.Where(x => x.IsFromBot == search.IsFromBot.Value);
                }
                if (!string.IsNullOrWhiteSpace(search.Content))
                {
                    query = query.Where(x => x.Content != null && x.Content.Contains(search.Content));
                }
            }
            return query;
        }

        public async Task<ChatBotStatusResponse> GetStatusAsync()
        {
            using var timeout = new CancellationTokenSource(StatusTimeout);
            try
            {
                var installed = await _httpClient.GetFromJsonAsync<OllamaModelList>("api/tags", timeout.Token);
                if (!ContainsModel(installed))
                {
                    return Status(ChatBotStatusEnum.ModelMissing,
                        $"The assistant model {_model} is not installed on the server, so the assistant can't answer.");
                }

                var loaded = await _httpClient.GetFromJsonAsync<OllamaModelList>("api/ps", timeout.Token);
                if (ContainsModel(loaded))
                {
                    return Status(ChatBotStatusEnum.Ready, "The assistant is ready.");
                }

                _ = LoadModelAsync();
                return Status(ChatBotStatusEnum.Loading,
                    "The assistant is loading its language model. This can take a minute or two.");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                return Status(ChatBotStatusEnum.Starting,
                    "The assistant service is still starting. It will be available shortly.");
            }
        }

        public async Task<bool> LoadModelAsync(CancellationToken cancellationToken = default)
        {
            if (Interlocked.Exchange(ref _isLoadingModel, 1) == 1)
            {
                return false;
            }
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/generate",
                    new OllamaLoadRequest(_model, false), cancellationToken);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return false;
            }
            finally
            {
                Interlocked.Exchange(ref _isLoadingModel, 0);
            }
        }

        private bool ContainsModel(OllamaModelList? list)
            => list?.Models?.Any(m => m.Name == _model || m.Name == $"{_model}:latest") == true;

        private static ChatBotStatusResponse Status(ChatBotStatusEnum status, string message)
            => new() { Status = status, Message = message };

        private async Task<string> AskModelAsync(string systemPrompt, List<ChatBotMessage> history, string content)
        {
            var messages = new List<OllamaMessage>
            {
                new("system", systemPrompt),
            };
            foreach (var message in history.SkipWhile(x => x.IsFromBot == true))
            {
                messages.Add(new(message.IsFromBot == true ? "assistant" : "user", message.Content ?? string.Empty));
            }
            messages.Add(new("user", content));

            var request = new OllamaChatRequest(_model, messages, false, new OllamaOptions(
                NumCtx: 8192,
                NumPredict: 400,
                Temperature: 0.3));

            OllamaChatResponse? response;
            try
            {
                var httpResponse = await _httpClient.PostAsJsonAsync("api/chat", request);
                httpResponse.EnsureSuccessStatusCode();
                response = await httpResponse.Content.ReadFromJsonAsync<OllamaChatResponse>();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                throw new BusinessException("The assistant isn't ready yet. It may still be loading its model, so try again in a minute.");
            }

            var reply = response?.Message?.Content?.Trim();

            if (string.IsNullOrEmpty(reply))
            {
                throw new BusinessException("The assistant could not answer this message. Try rephrasing it.");
            }
            return reply;
        }

        private async Task<string> BuildContextAsync(Guid userId)
        {
            var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x => x.UUID == userId);

            var devices = await _dbContext.Devices
                .AsNoTracking()
                .Include(x => x.Office)
                .OrderBy(x => x.Office!.Name).ThenBy(x => x.Name)
                .Take(DevicesLimit)
                .ToListAsync();

            var reports = await _dbContext.Reports
                .AsNoTracking()
                .Where(x => x.UserUUID == userId)
                .OrderByDescending(x => x.DateReported)
                .Take(RecentReportsLimit)
                .ToListAsync();

            var context = new StringBuilder();
            context.AppendLine($"The user's name is {user?.FirstName ?? "unknown"}.");

            context.AppendLine();
            context.AppendLine("Devices in the offices:");
            if (devices.Count == 0)
            {
                context.AppendLine("- none registered");
            }
            foreach (var device in devices)
            {
                context.AppendLine($"- {device.Name} (office: {device.Office?.Name ?? "unknown"}, type: {device.DeviceType?.Name ?? "unknown"}, " +
                    $"OS: {device.OS ?? "unknown"}, manufacturer: {device.Manufacturer ?? "unknown"}, IP: {device.IpAddress ?? "unknown"})");
            }

            context.AppendLine();
            context.AppendLine("The user's most recent reports:");
            if (reports.Count == 0)
            {
                context.AppendLine("- none");
            }
            foreach (var report in reports)
            {
                context.AppendLine($"- {report.ReportName} ({report.DateReported:yyyy-MM-dd}, status: {report.Status ?? "unknown"}, " +
                    $"severity: {report.Severity?.ToString() ?? "unknown"}, issue: {report.IssueType?.ToString() ?? "unknown"}): {report.Detail}");
            }

            return context.ToString();
        }

        private async Task<string> BuildDevicePromptAsync(int deviceId, bool isAdmin)
        {
            var evidence = await _recommendationService.GetDeviceEvidenceAsync(deviceId, isAdmin);
            var prediction = evidence.Recommendation;
            var device = await _dbContext.Devices
                .AsNoTracking()
                .Where(x => x.Id == deviceId)
                .Select(x => new { x.Name, OfficeName = x.Office!.Name })
                .FirstAsync();

            var prompt = new StringBuilder();
            prompt.AppendLine(DeviceInstructions);
            prompt.AppendLine();
            prompt.AppendLine($"Device: {device.Name} (office: {device.OfficeName}).");
            prompt.AppendLine(prediction is null
                ? "Prediction: not available yet, because there is not enough report history to train the model."
                : $"Prediction: {prediction.NeedsFixProbability:P0} risk of a problem in the next 14 days, " +
                  $"most likely type: {prediction.LikelyIssue}.");

            prompt.AppendLine();
            prompt.AppendLine("Logs from the last 7 days, most frequent first:");
            var logs = evidence.Logs
                .GroupBy(x => Truncate(x.Log, DeviceLineMaxLength))
                .OrderByDescending(x => x.Count())
                .Take(DeviceLogsLimit)
                .Select(x => $"{x.Key} (seen {x.Count()} times)")
                .ToList();
            if (logs.Count == 0)
            {
                prompt.AppendLine("- none");
            }
            foreach (var log in logs)
            {
                prompt.AppendLine($"- {log}");
            }

            prompt.AppendLine();
            prompt.AppendLine("Reports from the last 90 days, newest first:");
            if (evidence.Reports.Count == 0)
            {
                prompt.AppendLine("- none");
            }
            foreach (var report in evidence.Reports.Take(DeviceReportsLimit))
            {
                var comment = report.Comment == null ? "" : $" Admin comment: {Truncate(report.Comment, DeviceLineMaxLength)}";
                prompt.AppendLine($"- {report.ReportName} ({report.DateReported:yyyy-MM-dd}, status: {report.Status ?? "unknown"}, " +
                    $"severity: {report.Severity?.ToString() ?? "unknown"}, issue: {report.IssueType?.ToString() ?? "unknown"}): " +
                    $"{report.Detail}{comment}");
            }

            return prompt.ToString();
        }

        private static string Truncate(string value, int maxLength)
        {
            return value.Length <= maxLength ? value : value[..maxLength];
        }

        private record OllamaMessage(string Role, string Content);

        private record OllamaOptions(
            [property: JsonPropertyName("num_ctx")] int NumCtx,
            [property: JsonPropertyName("num_predict")] int NumPredict,
            double Temperature);

        private record OllamaChatRequest(string Model, List<OllamaMessage> Messages, bool Stream, OllamaOptions Options);

        private record OllamaChatResponse(OllamaMessage? Message);

        private record OllamaLoadRequest(string Model, bool Stream);

        private record OllamaModelList(List<OllamaModel>? Models);

        private record OllamaModel(string Name);
    }
}
