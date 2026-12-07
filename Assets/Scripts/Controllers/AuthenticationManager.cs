#if !UNITY_SERVER
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using System.Threading.Tasks;

public class AuthenticationManager : MonoBehaviour
{
    public static AuthenticationManager Instance { get; private set; }

    private bool _isAuthenticated;
    public bool IsAuthenticated => _isAuthenticated;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(this);

        InitializeAsync();
    }

    public async Task InitializeAsync()
    {
        await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance
                .IsSignedIn)
        {
            await AuthenticationService.Instance
                .SignInAnonymouslyAsync();
        }

        _isAuthenticated = true;

        Debug.Log(
            $"Player ID: " +
            AuthenticationService.Instance.PlayerId
        );
    }
}
#endif