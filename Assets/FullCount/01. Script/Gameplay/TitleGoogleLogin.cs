using System.Threading.Tasks;
using Firebase.Auth;
using UnityEngine;

namespace FullCount
{
    public sealed partial class TitleMenuController
    {
        [SerializeField, HideInInspector] string googleWebClientId;

#if UNITY_EDITOR
        [System.Serializable] sealed class Services { public Client[] client; }
        [System.Serializable] sealed class Client { public ClientInfo client_info; public OAuth[] oauth_client; }
        [System.Serializable] sealed class ClientInfo { public AndroidInfo android_client_info; }
        [System.Serializable] sealed class AndroidInfo { public string package_name; }
        [System.Serializable] sealed class OAuth { public string client_id; public int client_type; }

        // Only copy the public web client ID into the built scene.
        [UnityEditor.Callbacks.PostProcessScene]
        static void ConfigureGoogleLogin()
        {
            if (!UnityEditor.BuildPipeline.isBuildingPlayer ||
                UnityEditor.EditorUserBuildSettings.activeBuildTarget != UnityEditor.BuildTarget.Android) return;
            const string path = "Assets/google-services.json";
            if (!System.IO.File.Exists(path)) return;
            var services = JsonUtility.FromJson<Services>(System.IO.File.ReadAllText(path));
            foreach (var title in Object.FindObjectsByType<TitleMenuController>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                title.googleWebClientId = "";
                foreach (var client in services.client ?? System.Array.Empty<Client>())
                {
                    if (client.client_info?.android_client_info?.package_name != "com.dahyeok.fullcount") continue;
                    foreach (var oauth in client.oauth_client ?? System.Array.Empty<OAuth>())
                        if (oauth.client_type == 3) title.googleWebClientId = oauth.client_id;
                }
                if (string.IsNullOrEmpty(title.googleWebClientId))
                    Debug.LogWarning("[FullCount] Missing Google web client ID in google-services.json");
            }
        }
#endif

        async Task<bool> GoogleSignIn(FirebaseAuth auth)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(googleWebClientId))
            {
                RenderAccount("Google 로그인 설정이 필요합니다.");
                return false;
            }
            var stop = destroyCancellationToken;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var picker = new AndroidJavaObject("com.dahyeok.fullcount.FullCountGoogle",
                activity, googleWebClientId);
            string token;
            try
            {
                do
                {
                    await Task.Delay(150, stop);
                    token = picker.Call<string>("poll");
                } while (string.IsNullOrEmpty(token));
            }
            finally { picker.Call("cancel"); }

            if (token == "cancel" || token == "failed")
            {
                RenderAccount(token == "cancel" ? "" : "Google 계정을 확인하고 다시 시도해 주세요.");
                return false;
            }
            if (auth.CurrentUser != null) return false;
            using var credential = GoogleAuthProvider.GetCredential(token, null);
            await auth.SignInWithCredentialAsync(credential);
            return true;
#else
            await Task.CompletedTask;
            RenderAccount("Google 로그인은 Android 기기에서 이용할 수 있어요.");
            return false;
#endif
        }
    }
}
