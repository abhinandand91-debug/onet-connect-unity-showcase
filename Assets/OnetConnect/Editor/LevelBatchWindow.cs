using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Onet.Core;
using Onet.Data;
using UnityEditor;
using UnityEngine;

namespace Onet.EditorTools
{
    /// <summary>
    /// Onet ▸ Batch Levels
    ///  • Generate N levels from a ProgressionCurve (size, types, time, gravity, stones, shapes)
    ///  • Bake + validate every level, add to LevelDatabase
    ///  • Audit all levels: solvability, difficulty curve graph, CSV export for balancing
    /// </summary>
    public class LevelBatchWindow : EditorWindow
    {
        ProgressionCurve _curve;
        LevelDatabase _db;
        string _folder = "Assets/OnetConnect/Levels";
        int _from = 1, _to = 60;
        bool _overwrite;
        Vector2 _scroll;

        //--------- Unity Methods ------
        void OnGUI()
        {
            EditorGUILayout.LabelField("Generate", EditorStyles.boldLabel);
            _curve = (ProgressionCurve)EditorGUILayout.ObjectField("Progression Curve", _curve, typeof(ProgressionCurve), false);
            _db = (LevelDatabase)EditorGUILayout.ObjectField("Level Database", _db, typeof(LevelDatabase), false);
            _folder = EditorGUILayout.TextField("Output folder", _folder);
            EditorGUILayout.BeginHorizontal();
            _from = EditorGUILayout.IntField("From", _from);
            _to = EditorGUILayout.IntField("To", _to);
            EditorGUILayout.EndHorizontal();
            _overwrite = EditorGUILayout.Toggle("Overwrite existing", _overwrite);

            using (new EditorGUI.DisabledScope(_curve == null || _db == null))
            {
                if (GUILayout.Button("Generate + Bake + Validate", GUILayout.Height(28)))
                {
                    Generate();
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Audit", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(_db == null))
            {
                if (GUILayout.Button("Validate all in database"))
                {
                    ValidateAll();
                }

                if (GUILayout.Button("Export CSV"))
                {
                    ExportCsv();
                }

                if (GUILayout.Button("Sort DB by level number"))
                {
                    _db.levels.Sort((left, right) => left.levelNumber.CompareTo(right.levelNumber));
                    EditorUtility.SetDirty(_db);
                }
            }
            EditorGUILayout.EndHorizontal();

            DrawDifficultyGraph();
            DrawReport();
        }

        //--------- Unity Methods ------
        struct Row
        {
            public LevelData level;
            public bool ok;
            public float diff;
            public string note;
        }
        readonly List<Row> _report = new List<Row>();

        [MenuItem("Onet/Batch Levels")]
        static void Open() => GetWindow<LevelBatchWindow>("Onet Batch Levels");

        // ------------------------------------------------------------ generation

        void Generate()
        {
            _report.Clear();
            _report.AddRange(GenerateCore(_curve, _db, _folder, _from, _to, _overwrite));
        }

        /// <summary>Used by the Demo Project builder / CI scripts.</summary>
        public static void GenerateHeadless(ProgressionCurve curve, LevelDatabase db, string folder, int from, int to)
            => GenerateCore(curve, db, folder, from, to, true);

        static List<Row> GenerateCore(ProgressionCurve curve, LevelDatabase db, string folder, int from, int to, bool overwrite)
        {
            var report = new List<Row>();
            Directory.CreateDirectory(folder);
            try
            {
                for (int index = from; index <= to; index++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Generating levels", $"Level {index}", (float)(index - from) / (to - from + 1)))
                    {
                        break;
                    }

                    string path = $"{folder}/Level_{index:000}.asset";
                    var level = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                    if (level != null && !overwrite)
                    {
                        report.Add(new Row { level = level, ok = level.metrics.verified, diff = level.metrics.difficultyScore, note = "kept" });
                        continue;
                    }
                    if (level == null)
                    {
                        level = CreateInstance<LevelData>();
                        AssetDatabase.CreateAsset(level, path);
                    }

                    Configure(curve, db, level, index);
                    report.Add(BakeAndValidate(level));
                    if (!db.levels.Contains(level))
                    {
                        db.levels.Add(level);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            db.levels.Sort((left, right) => left.levelNumber.CompareTo(right.levelNumber));
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return report;
        }

        static void Configure(ProgressionCurve curve, LevelDatabase db, LevelData level, int count)
        {
            var rng = new System.Random(count * 92821);
            int boardWidth = curve.WidthAt(count), boardHeight = curve.HeightAt(count);

            ShapePreset shape = ShapePreset.Rect;
            if (count >= curve.shapesFromLevel && !curve.IsBreather(count))
            {
                var shapes = (ShapePreset[])Enum.GetValues(typeof(ShapePreset));
                shape = shapes[rng.Next(shapes.Length)];
                // non-rect shapes lose cells – grow the canvas a little to compensate
                if (shape != ShapePreset.Rect)
                {
                    boardWidth = Mathf.Min(curve.maxWidth, boardWidth + 1);
                    boardHeight = Mathf.Min(curve.maxHeight, boardHeight + 1);
                }
            }

            level.levelNumber = count;
            level.width = boardWidth;
            level.height = boardHeight;
            level.layout = ShapeLibrary.Create(shape, boardWidth, boardHeight, rng);
            if (count >= curve.stonesFromLevel && !curve.IsBreather(count) && shape != ShapePreset.Pillars)
            {
                ShapeLibrary.AddStones(level.layout, boardWidth, boardHeight, curve.stoneDensity, rng);
            }

            level.fixedTypes = new int[boardWidth * boardHeight];
            level.gravity = curve.GravityAt(count, rng);
            int pairs = level.SlotCount / 2;
            // Design rule: every icon appears at least 4 times (≥2 pairs) – avoids "needle in haystack" boards
            level.tileTypes = Mathf.Clamp(curve.TypesAt(count), 2, Mathf.Max(2, pairs / 2));
            level.timeLimit = curve.TimeFor(count, pairs);
            level.seed = count * 1000 + 1;
            level.coinReward = 10 + count / 5 * 2;
            var chapter = db.ChapterFor(count);
            if (chapter != null && chapter.theme != null && level.tileTypes > chapter.theme.IconCount && chapter.theme.IconCount > 0)
            {
                level.tileTypes = chapter.theme.IconCount;
            }

            EditorUtility.SetDirty(level);
        }

        static Row BakeAndValidate(LevelData level)
        {
            var res = BoardGenerator.Generate(level.ToSpec());
            if (res.Board == null)
            {
                return new Row { level = level, ok = false, diff = 10, note = res.Error };
            }

            level.seed = res.SeedUsed;
            level.bakedTiles = new int[level.width * level.height];
            for (int row = 0; row < level.height; row++)
            {
                for (int column = 0; column < level.width; column++)
                {
                    level.bakedTiles[row * level.width + column] = Mathf.Max(0, res.Board.Get(column, row));
                }
            }

            var solve = new Solver().Solve(res.Board, level.gravity, level.maxTurns, 100000);
            int pairs = res.Board.TileCount / 2;
            level.metrics = new LevelMetrics
            {
                verified = solve.Solved,
                initialMoves = solve.InitialMoves,
                averageBranching = solve.AverageBranching,
                forcedSteps = solve.ForcedSteps,
                solverNodes = solve.NodesExpanded,
                difficultyScore = solve.Solved ? DifficultyModel.Score(pairs, level.tileTypes, solve.AverageBranching, level.gravity, level.timeLimit) : 10,
                validatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            };
            EditorUtility.SetDirty(level);
            return new Row { level = level, ok = solve.Solved, diff = level.metrics.difficultyScore, note = $"{level.width}x{level.height} {level.gravity}" };
        }

        void ValidateAll()
        {
            _report.Clear();
            try
            {
                for (int levelIndex = 0; levelIndex < _db.levels.Count; levelIndex++)
                {
                    var levelData = _db.levels[levelIndex];
                    if (levelData == null)
                    {
                        continue;
                    }

                    EditorUtility.DisplayProgressBar("Validating", levelData.name, (float)levelIndex / _db.levels.Count);
                    if (!levelData.HasBakedDeal)
                    {
                        _report.Add(BakeAndValidate(levelData));
                        continue;
                    }
                    var board = levelData.CreateBoard(false, out _);
                    var solveResult = new Solver().Solve(board, levelData.gravity, levelData.maxTurns, 100000);
                    levelData.metrics.verified = solveResult.Solved;
                    levelData.metrics.averageBranching = solveResult.AverageBranching;
                    levelData.metrics.initialMoves = solveResult.InitialMoves;
                    levelData.metrics.difficultyScore = solveResult.Solved ? DifficultyModel.Score(board.TileCount / 2, levelData.tileTypes, solveResult.AverageBranching, levelData.gravity, levelData.timeLimit) : 10;
                    EditorUtility.SetDirty(levelData);
                    _report.Add(new Row { level = levelData, ok = solveResult.Solved, diff = levelData.metrics.difficultyScore, note = solveResult.BudgetExceeded ? "budget exceeded" : "" });
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.SaveAssets();
        }

        void ExportCsv()
        {
            string path = EditorUtility.SaveFilePanel("Export level report", "", "onet_levels.csv", "csv");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var sb = new StringBuilder("level,width,height,slots,pairs,types,gravity,time,sec_per_pair,verified,initial_moves,avg_branching,forced,difficulty\n");
            foreach (var level in _db.levels)
            {
                if (level == null)
                {
                    continue;
                }

                int pairs = level.SlotCount / 2;
                var levelMetrics = level.metrics;
                sb.AppendLine($"{level.levelNumber},{level.width},{level.height},{level.SlotCount},{pairs},{level.tileTypes},{level.gravity},{level.timeLimit},{(pairs > 0 ? level.timeLimit / pairs : 0):F2},{levelMetrics.verified},{levelMetrics.initialMoves},{levelMetrics.averageBranching:F2},{levelMetrics.forcedSteps},{levelMetrics.difficultyScore:F1}");
            }
            File.WriteAllText(path, sb.ToString());
            EditorUtility.RevealInFinder(path);
        }

        // ------------------------------------------------------------ report UI

        void DrawDifficultyGraph()
        {
            if (_db == null || _db.levels.Count == 0)
            {
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Difficulty curve (bars = difficulty 0–10, red = unverified, blue = breather)", EditorStyles.miniBoldLabel);
            Rect rect = GUILayoutUtility.GetRect(position.width - 20, 120);
            EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f));
            int count = _db.levels.Count;
            float bw = rect.width / Mathf.Max(1, count);
            for (int index = 0; index < count; index++)
            {
                var level = _db.levels[index];
                if (level == null)
                {
                    continue;
                }

                float difficulty = Mathf.Clamp(level.metrics.difficultyScore, 0, 10) / 10f;
                Color color = !level.metrics.verified ? new Color(0.9f, 0.3f, 0.3f)
                        : (_curve != null && _curve.IsBreather(level.levelNumber)) ? new Color(0.4f, 0.6f, 1f)
                        : Color.Lerp(new Color(0.4f, 0.85f, 0.4f), new Color(1f, 0.6f, 0.2f), difficulty);
                EditorGUI.DrawRect(new Rect(rect.x + index * bw, rect.yMax - difficulty * rect.height, Mathf.Max(1, bw - 1), difficulty * rect.height), color);
            }
        }

        void DrawReport()
        {
            if (_report.Count == 0)
            {
                return;
            }

            int fails = 0;
            foreach (var row in _report)
            {
                if (!row.ok)
                {
                    fails++;
                }
            }

            EditorGUILayout.HelpBox($"{_report.Count} levels processed, {fails} unverified.", fails > 0 ? MessageType.Warning : MessageType.Info);
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.Height(220));
            foreach (var row in _report)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.ObjectField(row.level, typeof(LevelData), false, GUILayout.Width(160));
                GUILayout.Label(row.ok ? "✔" : "✖", GUILayout.Width(20));
                GUILayout.Label($"{row.diff:F1} {DifficultyModel.Label(row.diff)}", GUILayout.Width(110));
                GUILayout.Label(row.note);
                if (GUILayout.Button("Edit", GUILayout.Width(40)))
                {
                    LevelEditorWindow.Open(row.level);
                }

                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
