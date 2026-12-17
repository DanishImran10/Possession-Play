using UnityEngine;

#if !UNITY_SERVER
using Unity.Services.Core;
using Unity.Services.Authentication;
using System.Threading.Tasks;
#endif

public class AuthenticationManager : MonoBehaviour
{
#if !UNITY_SERVER
    private Task _initializationTask;

    public bool IsAuthenticated { get; private set; }

    public Task EnsureAuthenticatedAsync()
    {
        return _initializationTask ??= InitializeInternalAsync();
    }

    private void Awake()
    {
        _initializationTask = InitializeInternalAsync();
    }

    private async Task InitializeInternalAsync()
    {
        await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance
                .SignInAnonymouslyAsync();
        }

        IsAuthenticated = true;

        Debug.Log($"Player ID: {AuthenticationService.Instance.PlayerId}");
    }
#endif
}