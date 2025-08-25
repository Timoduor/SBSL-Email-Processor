using TickerQ.Utilities.Enums;
using TickerQ.Utilities.Interfaces;

namespace SBSL.EmailFilesProcessor.Infrastructure.TickerQ
{
    internal class SbslTickerExceptionHandler : ITickerExceptionHandler
    {
        private readonly ILogger _logger;

        public SbslTickerExceptionHandler(ILogger<SbslTickerExceptionHandler> logger)
        {
            _logger = logger;
        }

        public Task HandleExceptionAsync(Exception exception, Guid tickerId, TickerType tickerType)
        {
            _logger.LogError(exception, "Error occurred while processing ticker {TickerId} of type {TickerType}", tickerId, tickerType);
            return Task.CompletedTask;
        }

        public Task HandleCanceledExceptionAsync(Exception exception, Guid tickerId, TickerType tickerType)
        {
            _logger.LogWarning(exception, "Ticker {TickerId} of type {TickerType} was canceled", tickerId, tickerType);
            return Task.CompletedTask;
        }
    }
}