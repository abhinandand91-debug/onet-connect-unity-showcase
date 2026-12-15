using Onet.Core;
using Onet.Data;
using UnityEditor;
using UnityEngine;

namespace Onet.EditorTools
{
    /// <summary>Compact inspector: thumbnail of the shape + metrics + "Open in Level Editor".</summary>
    [CustomEditor(typeof(LevelData))]
    public class LevelDataInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            var level = (LevelData)target;
            if (GUILayout.Button("Open in Level Editor", GUILayout.Height(26)))
            {
                LevelEditorWindow.Open(level);
            }

            var levelMetrics = level.metrics;
            EditorGUILayout.HelpBox(levelMetrics.verified
                ? $"Verified ✔  Difficulty {levelMetrics.difficultyScore} ({DifficultyModel.Label(levelMetrics.difficultyScore)})  •  {level.SlotCount / 2} pairs  •  {level.gravity}"
                : "Not validated – open the Level Editor and press Validate.",
                levelMetrics.verified ? MessageType.Info : MessageType.Warning);

            DrawThumb(level);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }

        static void DrawThumb(LevelData level)
        {
            if (level.layout == null || level.layout.Length != level.width * level.height)
            {
                return;
            }

            const float thumbScale = 10f;
            Rect rect = GUILayoutUtility.GetRect(level.width * thumbScale, level.height * thumbScale, GUILayout.ExpandWidth(false));
            for (int row = 0; row < level.height; row++)
            {
                for (int column = 0; column < level.width; column++)
                {
                    var lc = level.layout[row * level.width + column];
                    Color col = lc == LayoutCell.Slot ? new Color(0.9f, 0.88f, 0.8f)
                              : lc == LayoutCell.Blocked ? new Color(0.35f, 0.33f, 0.3f) : new Color(0, 0, 0, 0.1f);
                    EditorGUI.DrawRect(new Rect(rect.x + column * thumbScale, rect.y + row * thumbScale, thumbScale - 1, thumbScale - 1), col);
                }
            }
        }
    }
}
