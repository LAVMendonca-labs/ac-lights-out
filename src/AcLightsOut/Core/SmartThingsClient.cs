using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace AcLightsOut.Core
{
    internal sealed class ApiException : Exception
    {
        public ApiException(int status, string message) : base(message)
        {
            Status = status;
        }

        /// <summary>HTTP status code, or 0 when the request never reached the server.</summary>
        public int Status { get; private set; }
    }

    /// <summary>Minimal SmartThings REST client: bearer token, JSON in and out, retries on 429.</summary>
    internal sealed class SmartThingsClient : IDisposable
    {
        private const string BaseUrl = "https://api.smartthings.com/v1";
        private const int MaxRateLimitRetries = 4;
        private readonly HttpClient _http;

        public SmartThingsClient(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException("A SmartThings token is required.", "token");
            }

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("AcLightsOut/1.0");
        }

        public Task<object> GetAsync(string path)
        {
            return SendAsync(HttpMethod.Get, path, null);
        }

        public Task<object> PostAsync(string path, object body)
        {
            return SendAsync(HttpMethod.Post, path, body);
        }

        public Task<object> PutAsync(string path, object body)
        {
            return SendAsync(HttpMethod.Put, path, body);
        }

        public Task<object> DeleteAsync(string path)
        {
            return SendAsync(HttpMethod.Delete, path, null);
        }

        /// <summary>Reads every page of a paged list endpoint (items + _links.next).</summary>
        public async Task<List<object>> GetAllItemsAsync(string path)
        {
            var result = new List<object>();
            var next = path;
            while (next != null)
            {
                var page = await GetAsync(next).ConfigureAwait(false);
                result.AddRange(Json.Items(page));
                next = Json.GetString(page, "_links", "next", "href");
            }
            return result;
        }

        private async Task<object> SendAsync(HttpMethod method, string pathOrUrl, object body)
        {
            var url = pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? pathOrUrl : BaseUrl + pathOrUrl;
            for (var attempt = 0; ; attempt++)
            {
                using (var request = new HttpRequestMessage(method, url))
                {
                    if (body != null)
                    {
                        request.Content = new StringContent(Json.Write(body), Encoding.UTF8, "application/json");
                    }

                    HttpResponseMessage response;
                    try
                    {
                        response = await _http.SendAsync(request).ConfigureAwait(false);
                    }
                    catch (HttpRequestException ex)
                    {
                        throw new ApiException(0, "Could not reach SmartThings: " + ex.Message);
                    }
                    catch (TaskCanceledException)
                    {
                        throw new ApiException(0, "SmartThings did not answer in time.");
                    }

                    using (response)
                    {
                        var text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var status = (int)response.StatusCode;
                        if (status == 429 && attempt < MaxRateLimitRetries)
                        {
                            await Task.Delay(RetryDelay(response)).ConfigureAwait(false);
                            continue;
                        }
                        if (status >= 200 && status < 300)
                        {
                            return Json.Parse(text);
                        }
                        throw new ApiException(status, Describe(status, text));
                    }
                }
            }
        }

        private static TimeSpan RetryDelay(HttpResponseMessage response)
        {
            IEnumerable<string> values;
            int milliseconds;
            if (response.Headers.TryGetValues("X-RateLimit-Reset", out values)
                && int.TryParse(values.FirstOrDefault(), out milliseconds))
            {
                return TimeSpan.FromMilliseconds(Math.Min(milliseconds + 300, 30000));
            }
            return TimeSpan.FromSeconds(6);
        }

        private static string Describe(int status, string body)
        {
            string detail = null;
            try
            {
                detail = Json.GetString(Json.Parse(body), "error", "message");
            }
            catch (ArgumentException)
            {
                // Body was not JSON; fall back to the raw text below.
            }
            if (string.IsNullOrEmpty(detail))
            {
                detail = string.IsNullOrEmpty(body) ? "no details" : body.Length > 300 ? body.Substring(0, 300) : body;
            }
            return "HTTP " + status + ": " + detail;
        }

        public void Dispose()
        {
            _http.Dispose();
        }
    }
}
