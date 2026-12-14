using Agenda.Core;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;

namespace Agenda.App;

internal sealed class MicrosoftAuthentication : IAccessTokenProvider
{
    private static readonly string[] Scopes = ["https://graph.microsoft.com/Calendars.ReadBasic"];
    private readonly IPublicClientApplication _client;
    private readonly Task<MsalCacheHelper> _cacheReady;

    public MicrosoftAuthentication(AppSettings settings, string directory)
    {
        _client = PublicClientApplicationBuilder.Create(settings.ClientId)
            .WithAuthority($"https://login.microsoftonline.com/{settings.Tenant}")
            .WithRedirectUri("http://localhost")
            .Build();
        _cacheReady = RegisterCacheAsync(directory, settings.ClientId, settings.Tenant);
    }

    private async Task<MsalCacheHelper> RegisterCacheAsync(string directory, string clientId, string tenant)
    {
        Directory.CreateDirectory(directory);
        var properties = new StorageCreationPropertiesBuilder(
            $"msal-{clientId}-{tenant}.cache", directory).Build();
        var helper = await MsalCacheHelper.CreateAsync(properties);
        helper.VerifyPersistence();
        helper.RegisterCache(_client.UserTokenCache);
        return helper;
    }

    public async Task SignInAsync(CancellationToken cancellationToken)
    {
        await _cacheReady;
        var result = await _client.AcquireTokenInteractive(Scopes)
            .WithUseEmbeddedWebView(false)
            .WithPrompt(Prompt.SelectAccount)
            .ExecuteAsync(cancellationToken);
        foreach (var account in await _client.GetAccountsAsync())
        {
            if (account.HomeAccountId.Identifier != result.Account.HomeAccountId.Identifier)
                await _client.RemoveAsync(account);
        }
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await _cacheReady;
        var accounts = (await _client.GetAccountsAsync()).ToArray();
        if (accounts.Length != 1)
            throw new SignInRequiredException();
        var account = accounts[0];
        try
        {
            var result = await _client.AcquireTokenSilent(Scopes, account).ExecuteAsync(cancellationToken);
            return result.AccessToken;
        }
        catch (MsalUiRequiredException)
        {
            throw new SignInRequiredException();
        }
    }
}
