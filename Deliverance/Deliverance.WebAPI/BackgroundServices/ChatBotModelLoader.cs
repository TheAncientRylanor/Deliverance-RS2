using Deliverance.Services;

namespace Deliverance.WebAPI.BackgroundServices
{
    public class ChatBotModelLoader : BackgroundService
    {
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ChatBotModelLoader> _logger;

        public ChatBotModelLoader(IServiceScopeFactory scopeFactory, ILogger<ChatBotModelLoader> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var chatBot = scope.ServiceProvider.GetRequiredService<IChatBotService>();
                        if (await chatBot.LoadModelAsync(stoppingToken))
                        {
                            _logger.LogInformation("The chatbot model is loaded and ready");
                            return;
                        }
                    }
                    _logger.LogInformation("The chatbot model is not ready yet, retrying in {Delay}", RetryDelay);
                    await Task.Delay(RetryDelay, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }
    }
}
