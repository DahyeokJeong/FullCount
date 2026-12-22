using System.Linq;
using Mirror;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class LobbyMenuController : MonoBehaviour
    {
        [SerializeField] private LanLobbyUI roomCodePanel;
        public GameObject multi, records, settings, exit;
        public Text teamName, teamLevel, player, position;
        public Text[] singleStats, multiStats;
        public Renderer hero;
        public Material navyUniform,redUniform;
        public AudioClip lobbyMusic;

        void Start()
        {
            if (NetworkManager.singleton) NetworkManager.singleton.offlineScene = gameObject.scene.path;
            RefreshTeam();
            GameSettingsPanel.PlayMusic(gameObject, lobbyMusic);
        }

        public void RefreshTeam()
        {
            if (hero)
            {
                byte uniform = Portraits.Uniform;
                hero.sharedMaterial = uniform == 1 ? redUniform : navyUniform;
                var block = new MaterialPropertyBlock();
                hero.GetPropertyBlock(block);
                Portraits.Tint(block, uniform);
                hero.SetPropertyBlock(block);
            }
            var roster = TeamLineup.Load().players;
            var rep = roster.First(p=>p.representative);
            teamName.text = string.IsNullOrEmpty(PlayerProfile.DisplayName) ? "FULL COUNT" : PlayerProfile.DisplayName;
            teamLevel.text = "TEAM   LV. " + (int)roster.Take(10).Average(p=>p.level);
            player.text = $"#{rep.number:00}   {rep.name}";
            position.text = TeamLineup.Positions[rep.position] + "   /   LV. " + rep.level;
        }

        public void ShowRecords()
        {
            Fill(singleStats, MatchProfileStats.Load(false));
            Fill(multiStats, MatchProfileStats.Load(true));
            records.SetActive(true);
        }

        static void Fill(Text[] cells, MatchProfileStats s)
        {
            cells[0].text = $"{s.games} 경기   {s.wins} 승";
            cells[1].text = s.WinRate.HasValue ? $"{s.WinRate:F1}%" : "-";
            cells[2].text = s.Average?.ToString("F3") ?? "-";
            cells[3].text = s.Era?.ToString("F2") ?? "-";
        }

        static bool Load(string scene) => !Managers.Loading.IsLoading &&
            Application.CanStreamedLevelBeLoaded(scene) && Managers.Loading.TryLoad(scene, showLoadingScene:true);

        public void StartSingle()
        {
            if (!Load("GameScene")) return;
            GameModeSelection.Current = GameMode.Single;
            Managers.GameState.NewGame(9, 9,useMultiplayerEndRules:false,allowExtraInnings:false);
        }

        public void ExitLobby()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        public void CreateRoom() => TryJoinRoom(null);
        public void OpenRoomCode()
        {
            multi.SetActive(false);
            roomCodePanel.Show();
        }

        internal void CloseRoomCode() => multi.SetActive(true);
        internal bool TryJoinRoom(string code)
        {
            if (Managers.Loading.IsLoading) return false;
            LanLobbyUI.PendingRoomCode = code;
            if (Load("RoomScene")) return true;
            LanLobbyUI.PendingRoomCode = null;
            return false;
        }
    }
}
