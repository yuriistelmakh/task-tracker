using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using TaskTracker.Domain.DTOs.Auth;
using TaskTracker.Domain.Enums;
using TaskTracker.Services.Abstraction.Interfaces.APIs;
using TaskTracker.Services.Abstraction.Interfaces.Services;

namespace TaskTracker.Services.Auth;

public class AuthService : IAuthService
{
    private readonly IAuthApi _authApi;
    private readonly ISessionCacheService _sessionCacheService;
    private readonly ProtectedLocalStorage _protectedLocalStorage;
    private readonly AuthenticationStateProvider _authStateProvider;

    public AuthService(
        IAuthApi authApi,
        ISessionCacheService sessionCacheService,
        ProtectedLocalStorage protectedLocalStorage,
        AuthenticationStateProvider authStateProvider)
    {
        _authApi = authApi;
        _sessionCacheService = sessionCacheService;
        _protectedLocalStorage = protectedLocalStorage;
        _authStateProvider = authStateProvider;
    }

    public async Task<AuthErrorType> LoginAsync(LoginRequest request)
    {
        try
        {
            var response = await _authApi.LoginAsync(request);
            return await HandleAuthResponse(response.Content);
        }
        catch (Exception)
        {
            return AuthErrorType.None;
        }
    }

    public async Task<AuthErrorType> SignupAsync(SignupRequest request)
    {
        try
        {
            var response = await _authApi.SignupAsync(request);
            return await HandleAuthResponse(response.Content);
        }
        catch (Exception)
        {
            return AuthErrorType.Unknown;
        }
    }

    public async Task LogoutAsync()
    {
        var sessionId = _sessionCacheService.CurrentSessionId;

        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            _sessionCacheService.RemoveSession(sessionId);
        }

        if (_authStateProvider is CustomAuthStateProvider customProvider)
        {
            await customProvider.NotifyLoggedOut();
        }
    }

    public async Task<bool> RefreshTokenAsync()
    {
        try
        {
            var sessionId = _sessionCacheService.CurrentSessionId;

            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return false;
            }

            var userData = _sessionCacheService.GetSessionData(sessionId);

            if (userData is null || string.IsNullOrWhiteSpace(userData.AccessToken) || string.IsNullOrWhiteSpace(userData.RefreshToken))
            {
                return false;
            }

            var request = new RefreshRequest
            {
                AccessToken = userData.AccessToken,
                RefreshToken = userData.RefreshToken
            };

            var response = await _authApi.RefreshAsync(request);

            if (response.Content is null || response.Content.ErrorType != AuthErrorType.None)
            {
                return false;
            }

            if (response.Content.UserData is null || string.IsNullOrWhiteSpace(response.Content.UserData.AccessToken))
            {
                return false;
            }

            _sessionCacheService.UpdateSessionTokens(
                sessionId,
                response.Content.UserData.AccessToken,
                response.Content.UserData.RefreshToken);

            if (_authStateProvider is CustomAuthStateProvider customProvider)
            {
                await customProvider.RefreshAuthenticationState();
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task<AuthErrorType> HandleAuthResponse(AuthResponse? content)
    {
        if (content is null)
        {
            return AuthErrorType.Unknown;
        }

        if (content.ErrorType != AuthErrorType.None)
        {
            return content.ErrorType;
        }

        if (content.UserData is null || string.IsNullOrWhiteSpace(content.UserData.AccessToken))
        {
            return AuthErrorType.Unknown;
        }

        var sessionId = _sessionCacheService.CreateSession(content.UserData);
        await _protectedLocalStorage.SetAsync("s_id", sessionId);
        _sessionCacheService.CurrentSessionId = sessionId;

        if (_authStateProvider is CustomAuthStateProvider customProvider)
        {
            customProvider.NotifyLoggedIn(sessionId);
        }

        return AuthErrorType.None;
    }
}