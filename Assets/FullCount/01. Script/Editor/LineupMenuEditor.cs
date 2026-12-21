using UnityEditor;
using UnityEngine;

namespace FullCount
{
    [CustomEditor(typeof(LineupMenu))]
    public sealed class LineupMenuEditor : Editor
    {
        TeamLineup roster;
        string[] names;
        bool expanded = true;
        string message;

        void Reload()
        {
            roster = TeamLineup.Load();
            names = System.Array.ConvertAll(roster.players, p => p.name);
            message = "";
        }

        public override void OnInspectorGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                roster = null;
                EditorGUILayout.HelpBox("선수 성장 화면에서 이름을 눌러 수정하세요.", MessageType.Info);
            }
            else if (expanded = EditorGUILayout.Foldout(expanded, "선수 이름 편집", true))
            {
                if (roster == null) Reload();
                EditorGUILayout.HelpBox("에디터의 현재 선수단에 저장됩니다. 이름은 1~8자로 입력하세요.", MessageType.Info);
                bool valid = true, changed = false;
                for (int i = 0; i < names.Length; i++)
                {
                    var p = roster.players[i];
                    string role = i < 10 ? TeamLineup.Positions[p.position] : i < 12 ? "후보 타자" : "후보 투수";
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Label($"#{p.number:00}  {role}", GUILayout.Width(105));
                    EditorGUI.BeginChangeCheck();
                    names[i] = EditorGUILayout.TextField(names[i]);
                    if (EditorGUI.EndChangeCheck()) message = "";
                    EditorGUILayout.EndHorizontal();
                    string value = names[i].Trim();
                    valid &= value.Length >= 1 && value.Length <= 8;
                    changed |= value != p.name;
                }
                if (!valid) EditorGUILayout.HelpBox("빈 이름이나 8자를 넘는 이름을 확인하세요.", MessageType.Warning);
                EditorGUILayout.BeginHorizontal();
                using (new EditorGUI.DisabledScope(!valid || !changed))
                    if (GUILayout.Button("선수 이름 저장")) SaveNames();
                if (GUILayout.Button("다시 불러오기")) Reload();
                EditorGUILayout.EndHorizontal();
                if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Info);
                EditorGUILayout.Space();
            }
            DrawDefaultInspector();
        }

        void SaveNames()
        {
            var current = TeamLineup.Load();
            for (int i = 0; i < names.Length; i++)
            {
                var p = current.players[i];
                if (p.number != roster.players[i].number || p.name != roster.players[i].name)
                {
                    message = "선수단이 변경됐습니다. 다시 불러온 뒤 수정하세요.";
                    return;
                }
                p.name = names[i].Trim();
            }
            current.Save();
            Reload();
            message = "선수 이름을 저장했습니다.";
        }
    }
}
