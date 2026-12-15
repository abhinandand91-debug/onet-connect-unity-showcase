using System.Collections;
using System.Collections.Generic;
using Onet.Core;
using Onet.Data;
using TMPro;
using UnityEngine;

namespace Onet.Runtime.Juice
{
    /// <summary>
    /// Listens to <see cref="GameController"/> events and plays presentation-only feedback:
    /// particle bursts, procedural SFX, floating score text and a camera nudge on big combos.
    /// Nothing here reads or mutates rules, so it can be removed without affecting gameplay.
    /// </summary>
    public class FxDirector : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] BoardView board;
        [SerializeField] SfxPlayer sfx;
        [SerializeField] Camera cam;

        [Header("Particle prefabs")]
        [SerializeField] GameObject matchFx;
        [SerializeField] GameObject[] comboFx;      // index = combo-2 (x2..x5)
        [SerializeField] GameObject shuffleFx;
        [SerializeField] GameObject hintFx;
        [SerializeField] GameObject winFx;
        [SerializeField] GameObject loseFx;

        [Header("Tuning")]
        [SerializeField] int particleSortingOrder = 100;
        [SerializeField] float fxLifetime = 2.5f;
        [SerializeField] float floatTextRise = 1.2f;
        [SerializeField] TMP_FontAsset floatFont;

        readonly Dictionary<GameObject, Stack<GameObject>> _pools = new Dictionary<GameObject, Stack<GameObject>>();
        readonly Stack<TextMeshPro> _textPool = new Stack<TextMeshPro>();
        Vector3 _camHome;

        // ------------------------------------------------------------------ handlers

        int _lastCombo;
        Vector3 _lastMid;

        //--------- Unity Methods ------
        void Awake()
        {
            if (cam == null)
            {
                cam = Camera.main;
            }
        }

        void OnEnable()
        {
            if (cam != null)
            {
                _camHome = cam.transform.position;
            }

            game.TileSelected += OnSelected;
            game.TileRejected += OnRejected;
            game.MatchResolved += OnMatch;
            game.PairMatched += OnPair;
            game.Shuffled += OnShuffled;
            game.HintShown += OnHint;
            game.LevelWon += OnWon;
            game.LevelLost += OnLost;
        }

        void OnDisable()
        {
            game.TileSelected -= OnSelected;
            game.TileRejected -= OnRejected;
            game.MatchResolved -= OnMatch;
            game.PairMatched -= OnPair;
            game.Shuffled -= OnShuffled;
            game.HintShown -= OnHint;
            game.LevelWon -= OnWon;
            game.LevelLost -= OnLost;
        }

        //--------- Unity Methods ------
        // Taps are sound-only: particles are reserved for correct matches.
        void OnSelected(Cell cell) => sfx.Play(Sfx.Select);
        void OnRejected(Cell cell) => sfx.Play(Sfx.Reject);

        void OnMatch(Vector3 firstVector, Vector3 secondVector, int combo, int turns)
        {
            _lastCombo = combo;
            _lastMid = (firstVector + secondVector) * 0.5f;
            sfx.PlayMatch(combo);
            Spawn(matchFx, firstVector, 0.8f);
            Spawn(matchFx, secondVector, 0.8f);
            if (combo >= 2 && comboFx != null && comboFx.Length > 0)
            {
                Spawn(comboFx[Mathf.Clamp(combo - 2, 0, comboFx.Length - 1)], _lastMid, 1f + 0.15f * combo);
            }

            if (combo >= 4)
            {
                StartCoroutine(CameraNudge(0.05f * combo, 0.18f));
            }
        }

        void OnPair(int gained) => FloatText($"+{gained}", _lastMid, _lastCombo);

        void OnShuffled()
        {
            sfx.Play(Sfx.Shuffle);
            Spawn(shuffleFx, board.transform.position, 1.6f);
        }
        void OnHint(Cell firstCell, Cell secondCell)
        {
            sfx.Play(Sfx.Hint);
            Spawn(hintFx, board.CellToWorld(firstCell), 0.6f);
            Spawn(hintFx, board.CellToWorld(secondCell), 0.6f);
        }

        void OnWon(int stars, int score, int coins)
        {
            sfx.Play(Sfx.Win);
            var boardPosition = board.transform.position;
            Spawn(winFx, boardPosition, 2f);
            for (int starIndex = 0; starIndex < stars; starIndex++)
            {
                StartCoroutine(DelayedSpawn(winFx, boardPosition + new Vector3((starIndex - 1) * 2.5f, 3f, 0), 1.2f, 0.25f * (starIndex + 1)));
            }
        }

        void OnLost()
        {
            sfx.Play(Sfx.Lose);
            Spawn(loseFx, board.transform.position, 1.5f);
        }

        // ------------------------------------------------------------------ spawning

        IEnumerator DelayedSpawn(GameObject prefab, Vector3 pos, float scale, float delay)
        {
            yield return new WaitForSeconds(delay);
            Spawn(prefab, pos, scale);
        }

        void Spawn(GameObject prefab, Vector3 world, float cellScale)
        {
            if (prefab == null)
            {
                return;
            }

            var go = Rent(prefab);
            go.transform.position = new Vector3(world.x, world.y, 0f);
            go.transform.localScale = Vector3.one * cellScale * Mathf.Max(0.5f, board.CellSize);
            foreach (var particleSystemRenderer in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                particleSystemRenderer.sortingOrder = particleSortingOrder;
            }

            go.SetActive(true);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Clear(true);
                ps.Play(true);
            }
            StartCoroutine(Return(prefab, go, fxLifetime));
        }

        GameObject Rent(GameObject prefab)
        {
            if (!_pools.TryGetValue(prefab, out var stack))
            {
                _pools[prefab] = stack = new Stack<GameObject>();
            }

            while (stack.Count > 0)
            {
                var targetObject = stack.Pop();
                if (targetObject != null)
                {
                    return targetObject;
                }
            }
            var inst = Instantiate(prefab, transform);
            // Prefabs from the pack may carry self-destruct scripts; pooling owns lifetime instead.
            foreach (var monoBehaviour in inst.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (monoBehaviour != null && monoBehaviour.GetType().Name.Contains("Destroy"))
                {
                    Destroy(monoBehaviour);
                }
            }

            return inst;
        }

        IEnumerator Return(GameObject prefab, GameObject go, float after)
        {
            yield return new WaitForSeconds(after);
            if (go == null)
            {
                yield break;
            }

            go.SetActive(false);
            _pools[prefab].Push(go);
        }

        // ------------------------------------------------------------------ text & camera

        void FloatText(string msg, Vector3 world, int combo)
        {
            var textMeshPro = _textPool.Count > 0 ? _textPool.Pop() : CreateText();
            textMeshPro.text = msg;
            textMeshPro.color = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.2f), Mathf.Clamp01((combo - 1) / 4f));
            textMeshPro.fontSize = 6f + combo * 0.8f;
            textMeshPro.gameObject.SetActive(true);
            StartCoroutine(FloatRoutine(textMeshPro, new Vector3(world.x, world.y, 0)));
        }

        TextMeshPro CreateText()
        {
            var go = new GameObject("FloatText");
            go.transform.SetParent(transform, false);
            var textMeshPro = go.AddComponent<TextMeshPro>();
            textMeshPro.alignment = TextAlignmentOptions.Center;
            textMeshPro.fontStyle = FontStyles.Bold;
            if (floatFont != null)
            {
                textMeshPro.font = floatFont;
            }

            textMeshPro.sortingOrder = particleSortingOrder + 10;
            textMeshPro.outlineWidth = 0.25f;
            textMeshPro.outlineColor = new Color32(60, 40, 10, 255);
            return textMeshPro;
        }

        IEnumerator FloatRoutine(TextMeshPro textMeshPro, Vector3 start)
        {
            const float dur = 0.8f;
            for (float elapsed = 0; elapsed < dur; elapsed += Time.deltaTime)
            {
                float progress = elapsed / dur;
                textMeshPro.transform.position = start + Vector3.up * (floatTextRise * (1f - (1f - progress) * (1f - progress)));
                textMeshPro.transform.localScale = Vector3.one * (progress < 0.15f ? Mathf.Lerp(0.5f, 1.2f, progress / 0.15f) : 1.2f - 0.2f * progress);
                var textColor = textMeshPro.color;
                textColor.a = progress < 0.6f ? 1f : 1f - (progress - 0.6f) / 0.4f;
                textMeshPro.color = textColor;
                yield return null;
            }
            textMeshPro.gameObject.SetActive(false);
            _textPool.Push(textMeshPro);
        }

        IEnumerator CameraNudge(float amount, float duration)
        {
            if (cam == null)
            {
                yield break;
            }

            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float fall = 1f - elapsed / duration;
                cam.transform.position = _camHome + (Vector3)(Random.insideUnitCircle * amount * fall);
                yield return null;
            }
            cam.transform.position = _camHome;
        }
    }
}
