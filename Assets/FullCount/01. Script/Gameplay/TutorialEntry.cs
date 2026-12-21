using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    [RequireComponent(typeof(Button))]
    public sealed class TutorialEntry : MonoBehaviour
    {
        public bool debugOnly;
        LobbyMenuController lobby;
        LineupMenu roster;
        CanvasGroup group;
        Rect safe;
        GameObject code;

        void Start()
        {
            if (debugOnly) return;
            lobby = FindFirstObjectByType<LobbyMenuController>();
            roster = FindFirstObjectByType<LineupMenu>(FindObjectsInactive.Include);
            group = gameObject.AddComponent<CanvasGroup>();
            if (lobby)
                foreach (var t in lobby.GetComponentsInChildren<Transform>(true))
                    if (t.name == "06_Join_Code") code = t.gameObject;
        }

        void LateUpdate()
        {
            if (safe != Screen.safeArea && Screen.width > 0 && Screen.height > 0)
            {
                safe = Screen.safeArea;
                var edge = debugOnly ? safe.max : safe.min;
                var rect = (RectTransform)transform;
                rect.anchorMin = rect.anchorMax = new Vector2(edge.x/Screen.width,edge.y/Screen.height);
            }
            if (!group || !lobby) return;
            bool show = !lobby.multi.activeInHierarchy && !lobby.settings.activeInHierarchy &&
                !lobby.records.activeInHierarchy && !lobby.exit.activeInHierarchy &&
                (!roster || !roster.panel.activeInHierarchy) && (!code || !code.activeInHierarchy);
            group.alpha = show ? 1 : 0;
            group.blocksRaycasts = group.interactable = show;
        }
        void Awake()
        {
            if (debugOnly && !Application.isEditor && !Debug.isDebugBuild) gameObject.SetActive(false);
            else GetComponent<Button>().onClick.AddListener(TutorialSession.Begin);
        }
    }
}
