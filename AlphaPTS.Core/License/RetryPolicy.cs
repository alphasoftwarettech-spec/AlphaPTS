using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace AlphaPTS.License
{
    /// <summary>
    /// Lisans API çağrıları için retry politikası
    /// Exponential backoff: 1s → 2s → 4s
    /// </summary>
    public class RetryPolicy
    {
        public int MaxRetries { get; set; } = 3;
        public int InitialDelayMs { get; set; } = 1000; // 1 saniye
        public int TimeoutMs { get; set; } = 30000; // 30 saniye
        public double BackoffMultiplier { get; set; } = 2.0;

        /// <summary>
        /// Senkron operasyon için retry
        /// </summary>
        public T Execute<T>(Func<T> operation, string operationName)
        {
            int retryCount = 0;
            int delayMs = InitialDelayMs;

            while (retryCount < MaxRetries)
            {
                try
                {
                    LicenseLogger.LogDebug($"[RETRY] {operationName} - Attempt {retryCount + 1}/{MaxRetries}");
                    return operation();
                }
                catch (TimeoutException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY] {operationName} - All retries failed (timeout)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY] {operationName} - Timeout on attempt {retryCount}, retrying in {delayMs}ms");
                    System.Threading.Thread.Sleep(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (HttpRequestException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY] {operationName} - All retries failed (network error)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY] {operationName} - Network error on attempt {retryCount}, retrying in {delayMs}ms: {ex.Message}");
                    System.Threading.Thread.Sleep(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (Exception ex)
                {
                    retryCount++;

                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY] {operationName} - All retries failed", ex);
                        throw;
                    }

                    LicenseLogger.LogWarning($"[RETRY] {operationName} - Attempt {retryCount} failed, retrying in {delayMs}ms: {ex.Message}");
                    System.Threading.Thread.Sleep(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
            }

            throw new Exception($"[RETRY] {operationName} - Max retries exceeded");
        }

        /// <summary>
        /// Action için retry (void operasyon)
        /// </summary>
        public void Execute(Action operation, string operationName)
        {
            int retryCount = 0;
            int delayMs = InitialDelayMs;

            while (retryCount < MaxRetries)
            {
                try
                {
                    LicenseLogger.LogDebug($"[RETRY] {operationName} - Attempt {retryCount + 1}/{MaxRetries}");
                    operation();
                    return;
                }
                catch (TimeoutException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY] {operationName} - All retries failed (timeout)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY] {operationName} - Timeout on attempt {retryCount}, retrying in {delayMs}ms");
                    System.Threading.Thread.Sleep(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (HttpRequestException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY] {operationName} - All retries failed (network error)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY] {operationName} - Network error on attempt {retryCount}, retrying in {delayMs}ms: {ex.Message}");
                    System.Threading.Thread.Sleep(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (Exception ex)
                {
                    retryCount++;

                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY] {operationName} - All retries failed", ex);
                        throw;
                    }

                    LicenseLogger.LogWarning($"[RETRY] {operationName} - Attempt {retryCount} failed, retrying in {delayMs}ms: {ex.Message}");
                    System.Threading.Thread.Sleep(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
            }

            throw new Exception($"[RETRY] {operationName} - Max retries exceeded");
        }

        /// <summary>
        /// Async operasyon için retry
        /// </summary>
        public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation, string operationName)
        {
            int retryCount = 0;
            int delayMs = InitialDelayMs;

            while (retryCount < MaxRetries)
            {
                try
                {
                    LicenseLogger.LogDebug($"[RETRY_ASYNC] {operationName} - Attempt {retryCount + 1}/{MaxRetries}");
                    
                    var task = operation();
                    if (await Task.WhenAny(task, Task.Delay(TimeoutMs)) == task)
                    {
                        return await task;
                    }
                    else
                    {
                        throw new TimeoutException($"Operation timeout after {TimeoutMs}ms");
                    }
                }
                catch (TimeoutException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY_ASYNC] {operationName} - All retries failed (timeout)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY_ASYNC] {operationName} - Timeout on attempt {retryCount}, retrying in {delayMs}ms");
                    await Task.Delay(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (HttpRequestException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY_ASYNC] {operationName} - All retries failed (network error)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY_ASYNC] {operationName} - Network error on attempt {retryCount}, retrying in {delayMs}ms: {ex.Message}");
                    await Task.Delay(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (Exception ex)
                {
                    retryCount++;

                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY_ASYNC] {operationName} - All retries failed", ex);
                        throw;
                    }

                    LicenseLogger.LogWarning($"[RETRY_ASYNC] {operationName} - Attempt {retryCount} failed, retrying in {delayMs}ms: {ex.Message}");
                    await Task.Delay(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
            }

            throw new Exception($"[RETRY_ASYNC] {operationName} - Max retries exceeded");
        }

        /// <summary>
        /// Async action için retry
        /// </summary>
        public async Task ExecuteAsync(Func<Task> operation, string operationName)
        {
            int retryCount = 0;
            int delayMs = InitialDelayMs;

            while (retryCount < MaxRetries)
            {
                try
                {
                    LicenseLogger.LogDebug($"[RETRY_ASYNC] {operationName} - Attempt {retryCount + 1}/{MaxRetries}");
                    
                    var task = operation();
                    if (await Task.WhenAny(task, Task.Delay(TimeoutMs)) == task)
                    {
                        await task;
                        return;
                    }
                    else
                    {
                        throw new TimeoutException($"Operation timeout after {TimeoutMs}ms");
                    }
                }
                catch (TimeoutException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY_ASYNC] {operationName} - All retries failed (timeout)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY_ASYNC] {operationName} - Timeout on attempt {retryCount}, retrying in {delayMs}ms");
                    await Task.Delay(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (HttpRequestException ex)
                {
                    retryCount++;
                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY_ASYNC] {operationName} - All retries failed (network error)", ex);
                        throw;
                    }
                    LicenseLogger.LogWarning($"[RETRY_ASYNC] {operationName} - Network error on attempt {retryCount}, retrying in {delayMs}ms: {ex.Message}");
                    await Task.Delay(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
                catch (Exception ex)
                {
                    retryCount++;

                    if (retryCount >= MaxRetries)
                    {
                        LicenseLogger.LogError($"[RETRY_ASYNC] {operationName} - All retries failed", ex);
                        throw;
                    }

                    LicenseLogger.LogWarning($"[RETRY_ASYNC] {operationName} - Attempt {retryCount} failed, retrying in {delayMs}ms: {ex.Message}");
                    await Task.Delay(delayMs);
                    delayMs = (int)(delayMs * BackoffMultiplier);
                }
            }

            throw new Exception($"[RETRY_ASYNC] {operationName} - Max retries exceeded");
        }
    }
}
