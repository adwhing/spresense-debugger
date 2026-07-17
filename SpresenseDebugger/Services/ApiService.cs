using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SpresenseDebugger.Services
{
    public class ApiService
    {
        private static readonly HttpClient _client = new();

        public async Task<(string Status, string Body)> PostSensorAsync(
            string url,
            Dictionary<string, object?> payload,
            TimeSpan timeout)
        {
            try
            {
                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");
                using var cts    = new CancellationTokenSource(timeout);
                using var resp   = await _client.PostAsync(url, content, cts.Token);
                var body         = await resp.Content.ReadAsStringAsync();
                return ($"{(int)resp.StatusCode} {resp.ReasonPhrase}", body);
            }
            catch (OperationCanceledException)
            {
                return ("Timeout", $"Request timed out after {timeout.TotalSeconds}s");
            }
            catch (HttpRequestException ex)
            {
                return ("Network Error", ex.Message);
            }
            catch (Exception ex)
            {
                return ("Error", ex.Message);
            }
        }

        public async Task<(string Status, string Body)> GetAsync(string url, TimeSpan timeout)
        {
            try
            {
                using var cts  = new CancellationTokenSource(timeout);
                using var resp = await _client.GetAsync(url, cts.Token);
                var body       = await resp.Content.ReadAsStringAsync();
                return ($"{(int)resp.StatusCode} {resp.ReasonPhrase}", body);
            }
            catch (OperationCanceledException)
            {
                return ("Timeout", $"Request timed out after {timeout.TotalSeconds}s");
            }
            catch (HttpRequestException ex)
            {
                return ("Network Error", ex.Message);
            }
            catch (Exception ex)
            {
                return ("Error", ex.Message);
            }
        }
    }
}
