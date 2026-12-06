#if UNITY_ANDROID && DEVELOPMENT_BUILD
using UnityEngine;

namespace Runebound.Net
{
    /// <summary>Read Android policy for the separate development package; never changes network policy.</summary>
    static class NetworkLabDevelopmentDiagnostics
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ReportAndroidPolicy()
        {
            if (Application.identifier != "com.runebound.sketchdefense.networklab.dev") return;
            try
            {
                using (var policyClass = new AndroidJavaClass("android.security.NetworkSecurityPolicy"))
                using (var policy = policyClass.CallStatic<AndroidJavaObject>("getInstance"))
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var manager = activity.Call<AndroidJavaObject>("getPackageManager"))
                {
                    var internet = manager.Call<int>("checkPermission", "android.permission.INTERNET", Application.identifier) == 0;
                    Debug.Log("[Runebound.NetDev] package=" + Application.identifier
                        + " development=" + Debug.isDebugBuild
                        + " internet=" + internet
                        + " cleartext_default=" + policy.Call<bool>("isCleartextTrafficPermitted")
                        + " cleartext_127.0.0.1=" + policy.Call<bool>("isCleartextTrafficPermitted", "127.0.0.1"));
                }
            }
            catch (System.Exception error)
            {
                // A diagnostic failure is visible and is never reported as a successful policy check.
                Debug.LogException(error);
            }
        }
    }
}
#endif
