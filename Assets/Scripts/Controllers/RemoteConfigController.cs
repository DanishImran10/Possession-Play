using UnityEngine;
using Unity.Services.RemoteConfig;

#if !UNITY_SERVER
using System.Threading.Tasks;
#endif

public class RemoteConfigController : MonoBehaviour
{
    private struct userAttributes { }
    private struct appAttributes { }

    public static RemoteConfigController Instance { get; private set; }

    [SerializeField] private AuthenticationManager _authenticationManager;

#if !UNITY_SERVER
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private async void Start()
    {
        // initialize Unity's authentication and core services, however check for internet connection
        // in order to fail gracefully without throwing exception if connection does not exist
        // Utilities.CheckForInternetConnection waits for a web request on the main thread, which freezes web builds
        if (Application.internetReachability != NetworkReachability.NotReachable)
            await InitializeRemoteConfigAsync();

        RemoteConfigService.Instance.FetchCompleted += OnFetchCompleted;
        RemoteConfigService.Instance.FetchConfigs(new userAttributes(), new appAttributes());
    }

    private async Task InitializeRemoteConfigAsync()
    {
        await _authenticationManager.EnsureAuthenticatedAsync();
    }

    private void OnFetchCompleted(ConfigResponse configResponse)
    {
        Debug.Log("AppConfig fetched: " + RemoteConfigService.Instance.appConfig.config.ToString());
    }
#endif

    public T GetRemoteConfigValue<T>(string key, T defaultValue)
    {
        var config = RemoteConfigService.Instance.appConfig;

        return defaultValue switch
        {
            string s => (T)(object)config.GetString(key, s),
            int i => (T)(object)config.GetInt(key, i),
            float f => (T)(object)config.GetFloat(key, f),
            bool b => (T)(object)config.GetBool(key, b),
            _ => JsonUtility.FromJson<T>(config.GetJson(key, JsonUtility.ToJson(defaultValue)))
        };
    }
}