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
        // Start over if the last attempt failed (e.g. no internet), otherwise no later attempt could ever succeed
        if (_initializationTask == null || _initializationTask.IsFaulted || _initializationTask.IsCanceled)
            _initializationTask = InitializeInternalAsync();

        return _initializationTask;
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