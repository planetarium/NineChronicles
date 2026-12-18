#nullable enable

using System;
using System.Net;
using System.Net.Http;
using GraphQL;
using GraphQL.Client.Http;
using GraphQL.Client.Serializer.Newtonsoft;
using System.Threading.Tasks;

namespace Nekoyume.GraphQL
{
    public class NineChroniclesAPIClient
    {
        public bool IsInitialized => _client != null;

        private readonly GraphQLHttpClient? _client = null;

        public NineChroniclesAPIClient(string host)
        {
            if (string.IsNullOrEmpty(host))
            {
                NcDebug.LogError($"[{nameof(NineChroniclesAPIClient)}] ApiClient initialized with empty host url.");
                return;
            }

            // Ask for gzip/deflate and decompress transparently. Servers that compress (e.g. Mimir)
            // then send far fewer bytes; servers that do not keep answering as before.
            var options = new GraphQLHttpClientOptions
            {
                EndPoint = new Uri(host),
                HttpMessageHandler = new HttpClientHandler
                {
                    AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                },
            };
            _client = new GraphQLHttpClient(options, new NewtonsoftJsonSerializer());
            NcDebug.Log($"[{nameof(NineChroniclesAPIClient)}] ApiClient initialized with host url: {host}.");
        }

        public async Task<T?> GetObjectAsync<T>(string query) where T : class
        {
            var graphQlRequest = new GraphQLHttpRequest(query);
            return await GetObjectAsync<T>(graphQlRequest);
        }

        public async Task<T?> GetObjectAsync<T>(GraphQLRequest request) where T : class
        {
            if (_client == null)
            {
                NcDebug.LogWarning("This API client is not initialized.");
                return null;
            }

            try
            {
                var graphQlRequest = await _client.SendQueryAsync<T>(request);
                if (graphQlRequest.Errors is not { Length: > 0 })
                {
                    return graphQlRequest.Data;
                }

                foreach (var error in graphQlRequest.Errors)
                {
                    NcDebug.LogError(error.Message);
                }

                return null;
            }
            catch (Exception e)
            {
                NcDebug.LogError($"Failed to get object with GraphQL Request.\n{e}");
                return null;
            }
        }
    }
}
