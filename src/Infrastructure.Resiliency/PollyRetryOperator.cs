using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Timeout;

namespace Infrastructure.Resiliency;

public class PollyRetryOperator(ILogger<PollyRetryOperator> log) : IHttpRetryOperator
{
    private static Type[] DefaultRetryOnExceptions = { typeof(TimeoutRejectedException) };

    public async Task<HttpResponseMessage?> ExecuteAsync(Func<CancellationToken, Task<HttpResponseMessage>> func,
        RetryOptions options)
    {
        ResiliencePipeline<HttpResponseMessage> strategy = GetStrategyFromOptions(options, log);
        return await strategy.ExecuteAsync<HttpResponseMessage>(async token => await func(token)).ConfigureAwait(false);
    }

    private static ResiliencePipeline<HttpResponseMessage> GetStrategyFromOptions(RetryOptions options,
        ILogger<PollyRetryOperator> log)
    {
        PredicateBuilder<HttpResponseMessage> timeout =
            new PredicateBuilder<HttpResponseMessage>() // Defines exceptions to trigger retries
                .Handle<Exception>(ex =>
                {
                    if (options.RetryOnExceptions.Union(DefaultRetryOnExceptions)
                        .Any(predicate => ex.GetType() == predicate))
                        return true;

                    return false;
                })
                .HandleResult(response => !response.IsSuccessStatusCode);

        var retryOptions = new HttpRetryStrategyOptions
        {
            ShouldHandle = timeout,
            MaxRetryAttempts = options.MaxRetries,
            Delay = options.Delay,
            OnRetry = args =>
            {
                log.LogWarning("Retry attempt #{Attempt}", args.AttemptNumber);

                if (args.Outcome.Result is HttpResponseMessage resp)
                {
                    log.LogWarning("Retrying due to status code: {StatusCode}", resp.StatusCode);
                }

                if (args.Outcome.Exception != null)
                {
                    log.LogWarning("Retrying due to exception: {ExceptionType}",
                        args.Outcome.Exception.GetType().Name);
                }

                return default;
            }
        };
        return new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry<HttpResponseMessage>(retryOptions)
            .Build();
    }
}