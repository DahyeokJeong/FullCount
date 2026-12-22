using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using UnityEngine;

namespace FullCount
{
    internal static class FirebaseBootstrap
    {
        const string ProjectId = "fullcount-5fabf";
        public static Task<bool> Ready { get; private set; }

        public static FirebaseAuth Auth { get; private set; }
        public static FirebaseFirestore Store { get; private set; }
        public static string DevicePrefix { get; private set; } = "";
        static FirebaseApp activeApp;

        internal static void SelectDevice(string name)
        {
            var app = FirebaseApp.DefaultInstance;
            if (name != "")
                app = FirebaseApp.GetInstance(name) ?? FirebaseApp.Create(app.Options, name);
            var auth = FirebaseAuth.GetAuth(app);
            var store = FirebaseFirestore.GetInstance(app);
            if (auth == null || store == null) throw new InvalidOperationException("Firebase unavailable");
            activeApp = app;
            Auth = auth;
            Store = store;
            DevicePrefix = name == "" ? "" : name + ".";
            AccountSave.Reset();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start() => Ready = InitializeAsync();

        static async Task<bool> InitializeAsync()
        {
            var exit = Application.exitCancellationToken;
            try
            {
                var status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (exit.IsCancellationRequested) return false;
                if (status != DependencyStatus.Available)
                {
                    Debug.LogError($"[Firebase] Dependencies unavailable: {status}");
                    return false;
                }

                var app = FirebaseApp.DefaultInstance;
                if (app.Options.ProjectId != ProjectId)
                {
                    Debug.LogError("[Firebase] Unexpected project ID. Check configuration files.");
                    return false;
                }

                SelectDevice("");

                Debug.Log($"[Firebase] Auth and Firestore SDKs initialized ({ProjectId}).");
                return true;
            }
            catch (Exception error)
            {
                if (!exit.IsCancellationRequested)
                    Debug.LogError($"[Firebase] Initialization failed: {error.GetBaseException().Message}");
                return false;
            }
        }
    }
}
