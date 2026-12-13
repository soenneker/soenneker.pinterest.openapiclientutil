using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Extensions.Configuration;
using Soenneker.Extensions.ValueTask;
using Soenneker.Pinterest.HttpClients.Abstract;
using Soenneker.Pinterest.OpenApiClientUtil.Abstract;
using Soenneker.Pinterest.OpenApiClient;
using Soenneker.Kiota.GenericAuthenticationProvider;
using Soenneker.Utils.AsyncSingleton;

namespace Soenneker.Pinterest.OpenApiClientUtil;

public sealed class PinterestOpenApiClientUtil : IPinterestOpenApiClientUtil
{
    private readonly AsyncSingleton<PinterestOpenApiClient> _client;

    public PinterestOpenApiClientUtil(IPinterestOpenApiHttpClient httpClientUtil, IConfiguration configuration)
    {
        _client = new AsyncSingleton<PinterestOpenApiClient>((httpClientUtil, configuration), static async (state, token) =>
        {
            var (clientProvider, config) = ((IPinterestOpenApiHttpClient, IConfiguration))state;
            HttpClient httpClient = await clientProvider.Get(token).NoSync();

            var apiKey = config.GetStringStrict("Pinterest:AccessToken");
            string authHeaderName = config["Pinterest:AuthHeaderName"] ?? "Authorization";
            string authHeaderValueTemplate = config["Pinterest:AuthHeaderValueTemplate"] ?? "Bearer {token}";
            string authHeaderValue = authHeaderValueTemplate.Replace("{token}", apiKey, StringComparison.Ordinal);

            var requestAdapter = new HttpClientRequestAdapter(new GenericAuthenticationProvider(headerName: authHeaderName, headerValue: authHeaderValue),
                httpClient: httpClient)
            {
                BaseUrl = config["Pinterest:ClientBaseUrl"] ?? "https://api.pinterest.com/v5"
            };

            return new PinterestOpenApiClient(requestAdapter);
        });
    }

    public ValueTask<PinterestOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}
