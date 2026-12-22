using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Firestore;
using UnityEngine;

namespace FullCount
{
    internal static class AccountSave
    {
        const string Name = "FullCount.Demo.PlayerName", Color = "FullCount.Red",
            Team = "FullCount.Lineup.v1", Tutorial = "FullCount.Tutorial.v1";
        const string Owner = "FullCount.ImportedBy";
        static string uid;
        static Task<bool> saving;
        static int generation;
        static string LocalKey(string id, string key) => FirebaseBootstrap.DevicePrefix +
            (id == null ? key : "FC." + id + "." + key);
        public static string Key(string key) => LocalKey(uid, key);
        public static string RecordFolder => FirebaseBootstrap.DevicePrefix + (uid == null ? "MatchRecords" : "MatchRecords-" + uid);
        public static bool Pending => uid != null && PlayerPrefs.HasKey(Key("pending"));
        public static string Legacy => FirebaseBootstrap.DevicePrefix != "" || PlayerPrefs.HasKey(Owner) ? "" : PlayerPrefs.GetString(Name, "");
        static string Revision => PlayerPrefs.GetString(Key("revision"), "");
        static DocumentReference Document(string id) => FirebaseBootstrap.Store.Collection("users").Document(id);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            generation++;
            uid = null;
            saving = null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static bool CanSwitchDevice => saving == null || saving.IsCompleted;

        internal static async Task<string> DeleteAccount(FirebaseUser user)
        {
            string id = user?.UserId;
            if (!CanSwitchDevice) return "저장이 끝난 후 다시 시도하세요.";
            if (id == null)
            {
                if (PlayerPrefs.HasKey(Owner)) return "미연동 팀이 없습니다.";
                ClearLocal(null);
                return "이 기기의 미연동 팀과 기록을 삭제했습니다.";
            }
            var auth = FirebaseBootstrap.Auth;
            var store = FirebaseBootstrap.Store;
            var doc = Document(id);
            int session = generation;
            bool imported = FirebaseBootstrap.DevicePrefix == "" && PlayerPrefs.GetString(Owner, "") == id;
            var exit = Application.exitCancellationToken;
            void Validate()
            {
                exit.ThrowIfCancellationRequested();
                CheckSession(id, session);
            }
            Validate();
            await user.TokenAsync(true);
            Validate();
            // A transaction fails offline instead of queuing a delete for a later session.
            var previous = await store.RunTransactionAsync(async tx =>
            {
                var snapshot = await tx.GetSnapshotAsync(doc);
                Validate();
                tx.Delete(doc);
                return snapshot;
            });
            try
            {
                Validate();
                await user.DeleteAsync();
            }
            catch (Exception error)
            {
                // Auth and Firestore cannot commit together. Never overwrite a newer profile.
                if (previous.Exists)
                {
                    try
                    {
                        await store.RunTransactionAsync(async tx =>
                        {
                            var current = await tx.GetSnapshotAsync(doc);
                            Validate();
                            if (!current.Exists) tx.Set(doc, previous.ToDictionary());
                            return true;
                        });
                    }
                    catch { return "서버 프로필 복구 미확인 · 계정 삭제 상태를 확인하세요."; }
                }
                if (error.GetBaseException() is Firebase.FirebaseException fe &&
                    fe.ErrorCode == (int)AuthError.RequiresRecentLogin)
                {
                    if (auth.CurrentUser?.UserId == id && !user.IsAnonymous) auth.SignOut();
                    return "계정 삭제 취소 · 다시 로그인한 뒤 삭제해 주세요.";
                }
                return "계정 삭제 실패 · 로그인 상태를 확인하세요.";
            }
            if (exit.IsCancellationRequested || generation != session)
                return "서버 계정 삭제 완료 · 기기 저장본 정리 미완료";
            try
            {
                if (auth.CurrentUser?.UserId == id) auth.SignOut();
                ClearLocal(id);
                if (imported)
                {
                    ClearLocal(null);
                    PlayerPrefs.DeleteKey(Owner);
                    PlayerPrefs.Save();
                }
                return "계정, 서버 프로필, 이 기기의 저장본을 삭제했습니다.";
            }
            catch { return "서버 계정 삭제 완료 · 기기 저장본 정리 실패"; }
        }

        static void ClearLocal(string id)
        {
            string name = PlayerPrefs.GetString(LocalKey(id, Name), "");
            string folder = FirebaseBootstrap.DevicePrefix + (id == null ? "MatchRecords" : "MatchRecords-" + id);
            if (System.IO.Path.GetFileName(folder) != folder) throw new InvalidOperationException();
            var path = System.IO.Path.Combine(Application.persistentDataPath, folder);
            if (System.IO.Directory.Exists(path))
            {
                if ((System.IO.File.GetAttributes(path) & System.IO.FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException();
                foreach (var file in System.IO.Directory.GetFiles(path, "*.json"))
                    if (Guid.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(file), "N", out _))
                        System.IO.File.Delete(file);
            }
            foreach (var key in new[] { Name, Color, Team, Tutorial, Stats(false, name),
                Stats(true, name), "revision", "attempt", "pending" })
                PlayerPrefs.DeleteKey(LocalKey(id, key));
            PlayerPrefs.Save();
            Reset();
        }
#endif

        static string Stats(bool multi, string name) =>
            "FullCount.Demo.Stats." + (multi ? "Friendly" : "Single") + "." + name;

        [Serializable]
        sealed class Profile
        {
            public string name, lineup, single, friendly;
            public int red, tutorial;

            public void Apply()
            {
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(lineup) ||
                    JsonUtility.FromJson<TeamLineup>(lineup)?.players?.Length != 14)
                    throw new InvalidOperationException("Invalid roster");
                TeamLineup.FromJson(lineup);
                if (!string.IsNullOrEmpty(single)) JsonUtility.FromJson<MatchProfileStats>(single);
                if (!string.IsNullOrEmpty(friendly)) JsonUtility.FromJson<MatchProfileStats>(friendly);
                PlayerPrefs.SetString(Key(Name), name);
                PlayerPrefs.SetString(Key(Team), lineup);
                PlayerPrefs.SetInt(Key(Color), red);
                PlayerPrefs.SetInt(Key(Tutorial), tutorial);
                PlayerPrefs.SetString(Key(Stats(false, name)), single ?? "");
                PlayerPrefs.SetString(Key(Stats(true, name)), friendly ?? "");
            }
        }

        static Profile Read(bool legacy = false)
        {
            string Local(string k) => legacy ? k : Key(k);
            string name = PlayerPrefs.GetString(Local(Name), "");
            return new Profile {
                name = name, lineup = PlayerPrefs.GetString(Local(Team), ""),
                red = PlayerPrefs.GetInt(Local(Color)), tutorial = PlayerPrefs.GetInt(Local(Tutorial)),
                single = PlayerPrefs.GetString(Local(Stats(false, name)), ""),
                friendly = PlayerPrefs.GetString(Local(Stats(true, name)), "")
            };
        }

        public static void ImportLegacy()
        {
            if (uid == null || Legacy == "" || PlayerProfile.DisplayName != "" || Revision != "") return;
            var profile = Read(true);
            if (string.IsNullOrEmpty(profile.lineup))
                profile.lineup = JsonUtility.ToJson(TeamLineup.FromJson(""));
            profile.Apply();
            PlayerPrefs.SetString(Owner, uid);
            Changed();
        }

        static void CheckSession(string id, int session)
        {
            if (generation != session || FirebaseBootstrap.Auth.CurrentUser?.UserId != id)
                throw new OperationCanceledException();
        }

        public static async Task Open(string id)
        {
            if (uid != id) Reset();
            uid = id;
            int session = generation;
            if (!await Flush()) throw new InvalidOperationException("Pending save");
            CheckSession(id, session);
            var snapshot = await Document(id).GetSnapshotAsync(Source.Server);
            CheckSession(id, session);
            if (snapshot.Exists)
            {
                string revision = snapshot.GetValue<string>("revision");
                if (string.IsNullOrEmpty(revision)) throw new InvalidOperationException();
                JsonUtility.FromJson<Profile>(snapshot.GetValue<string>("profile")).Apply();
                PlayerPrefs.SetString(Key("revision"), revision);
                PlayerPrefs.Save();
            }
            else if (Revision != "" || PlayerProfile.DisplayName != "")
                throw new InvalidOperationException("Missing remote profile");
            Debug.Log("[Firebase] Own profile read succeeded.");
        }

        public static void Changed()
        {
            if (uid == null || PlayerProfile.DisplayName == "") return;
            PlayerPrefs.SetString(Key("pending"), Guid.NewGuid().ToString("N"));
            PlayerPrefs.Save();
            _ = Flush();
        }

        public static Task<bool> Flush()
        {
            if (saving != null && !saving.IsCompleted) return saving;
            var task = Upload(uid, generation);
            saving = task;
            return task;
        }

        static async Task<bool> Upload(string id, int session)
        {
            try
            {
                await Task.Yield(); // Coalesce the roster and match stats saved in the same frame.
                while (session == generation && Pending)
                {
                    CheckSession(id, session);
                    string next = PlayerPrefs.GetString(Key("pending"));
                    string previous = Revision, json = JsonUtility.ToJson(Read());
                    // A lost acknowledgement may leave the previous upload on the server.
                    string attemptKey = Key("attempt");
                    string attempted = PlayerPrefs.GetString(attemptKey, "");
                    var doc = Document(id);
                    if (attempted != "" && attempted != next)
                    {
                        var state = await doc.GetSnapshotAsync(Source.Server);
                        CheckSession(id, session);
                        if (state.Exists && state.GetValue<string>("revision") == attempted)
                        {
                            previous = attempted;
                            PlayerPrefs.SetString(Key("revision"), previous);
                        }
                    }
                    PlayerPrefs.SetString(attemptKey, next);
                    PlayerPrefs.Save();
                    bool accepted = await FirebaseBootstrap.Store.RunTransactionAsync(async tx =>
                    {
                        var remote = await tx.GetSnapshotAsync(doc);
                        string current = remote.Exists ? remote.GetValue<string>("revision") : "";
                        if (current == next) return true;
                        if (current != previous || (remote.Exists && previous == "")) return false;
                        tx.Set(doc, new Dictionary<string, object> {
                            {"revision", next}, {"profile", json}, {"updatedAt", FieldValue.ServerTimestamp}
                        }, SetOptions.MergeAll);
                        return true;
                    });
                    CheckSession(id, session);
                    if (!accepted) throw new InvalidOperationException("Revision conflict");
                    PlayerPrefs.DeleteKey(attemptKey);
                    PlayerPrefs.SetString(Key("revision"), next);
                    if (PlayerPrefs.GetString(Key("pending")) == next) PlayerPrefs.DeleteKey(Key("pending"));
                    PlayerPrefs.Save();
                    Debug.Log("[Firebase] Profile saved.");
                }
                return generation == session;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Firebase] Local save retained. " + e.GetBaseException().GetType().Name);
                return false;
            }
        }
    }
}
