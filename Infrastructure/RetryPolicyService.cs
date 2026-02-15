using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Npgsql;
using Polly;
using Polly.Retry;

namespace MailUserFoldersQueryFunctionApp.Infrastructure
{
    /// <summary>  
    /// Provides retry policies for database operations.  
    /// </summary>  
    public class RetryPolicyService
    {
        private readonly ILogger<RetryPolicyService> _logger;

        public RetryPolicyService(ILogger<RetryPolicyService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>  
        /// Gets a retry policy for database operations.  
        /// </summary>  
        public AsyncRetryPolicy GetDatabaseRetryPolicy()
        {
            return Policy
                .Handle<NpgsqlException>(ex => ex.IsTransient)
                .Or<TimeoutException>()
                .WaitAndRetryAsync(
                    retryCount: 3,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (exception, timeSpan, retryCount, context) =>
                    {
                        _logger.LogWarning(
                            exception,
                            "⚠️ Database operation failed (attempt {RetryCount}). Retrying in {RetryDelay}ms...",
                            retryCount,
                            timeSpan.TotalMilliseconds);
                    });
        }

        /// <summary>  
        /// Executes a database operation with retry policy.  
        /// </summary>  
        public async Task<T> ExecuteWithRetryAsync<T>(
            Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken)
        {
            var policy = GetDatabaseRetryPolicy();
            return await policy.ExecuteAsync(async (ct) => await operation(ct), cancellationToken);
        }
    }
}