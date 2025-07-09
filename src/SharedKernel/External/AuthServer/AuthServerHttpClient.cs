using ApiGw.SharedKernel.External.AuthServer.Contracts;

namespace ApiGw.SharedKernel.External.AuthServer
{
    public class AuthServerHttpClient(HttpClient httpClient)
    {
        public async Task<ValidateSessionResponse?> ValidateSession(ValidateSessionRequest request, CancellationToken cancellationToken)
        {
            var response = await httpClient.PostAsJsonAsync("api/session/validate", request, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<ValidateSessionResponse>(cancellationToken: cancellationToken);
        }
    }
}
