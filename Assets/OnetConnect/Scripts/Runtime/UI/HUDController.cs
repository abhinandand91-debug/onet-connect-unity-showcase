using System;
using System.Collections;
using Onet.Data;
using Onet.Runtime.Boot;
using Onet.Runtime.Juice;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Onet.Runtime.UI
{
    /// <summary>
    /// Top bar (level, timer, star progress) + bottom booster bar,
    /// matching the reference layout. Listens to GameController events only.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] GameController game;

        [Header("Top bar")]
        [SerializeField] TMP_Text levelLabel;
        [SerializeField] TMP_Text chapterLabel;
        [SerializeField] TMP_Text coinLabel;
        [SerializeField] TMP_Text pairsLabel;
        [SerializeField] TMP_Text timerLabel;
        [SerializeField] Image starBarFill;               // legacy Image.Filled bar (optional)
        [SerializeField] RectTransform starFillRect;      // masked rounded bar: fill width is driven through anchorMax
        [SerializeField] RectTransform starBarRect;
        [SerializeField] Image star2Marker, star3Marker;   // placed at the 2★/3★ thresholds
        [SerializeField] Sprite starOn, starOff;
        [SerializeField] TMP_Text scoreLabel;
        [SerializeField] TMP_Text comboLabel;
        [SerializeField] Button pauseButton;

        [Header("Boosters")]
        [SerializeField] BoosterButton[] boosterButtons;

        [Header("Booster unlock")]
        [SerializeField] Sprite padlockOpen;
        [SerializeField] SfxPlayer sfx;

        [Header("Toast")]
        [SerializeField] CanvasGroup toastGroup;
        [SerializeField] TMP_Text toastLabel;

        //--------- Unity Methods ------
        void OnEnable()
        {
            if (timerLabel != null)
            {
                _timerColor = timerLabel.color;
            }

            game.LevelStarted += OnLevelStarted;
            game.PairMatched += OnPairMatched;
            game.BoostersChanged += RefreshBoosters;
            game.Toast += ShowToast;
            game.Timer.Tick += OnTick;
            game.Score.ScoreChanged += OnScore;
            foreach (var boosterButton in boosterButtons)
            {
                var type = boosterButton.type;
                boosterButton.button.onClick.AddListener(() => OnBoosterTapped(type));
            }
            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(game.Pause);
            }

            game.PairMatched += OnPairsChanged;
        }

        void Update()
        {
            if (coinLabel != null && game.Save != null && game.Save.Data.coins != _lastCoins)
            {
                _lastCoins = game.Save.Data.coins;
                coinLabel.text = _lastCoins.ToString("N0");
            }
        }

        void OnDisable()
        {
            game.LevelStarted -= OnLevelStarted;
            game.PairMatched -= OnPairMatched;
            game.BoostersChanged -= RefreshBoosters;
            game.Toast -= ShowToast;
            game.Timer.Tick -= OnTick;
            game.Score.ScoreChanged -= OnScore;
            foreach (var boosterButton in boosterButtons)
            {
                boosterButton.button.onClick.RemoveAllListeners();
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(game.Pause);
            }

            game.PairMatched -= OnPairsChanged;
            foreach (var boosterButton in boosterButtons)
            {
                boosterButton.unlocking = null;
                // coroutines stop with the component
            }
        }

        //--------- Unity Methods ------
        [Serializable]
        public class BoosterButton
        {
            public BoosterType type;
            public Button button;
            public TMP_Text countLabel;
            public GameObject lockIcon;
            public GameObject plusBadge; // shown when count == 0 (tap to buy)
            public TMP_Text lockLabel;   // "Lv 6" chip shown while locked
            [NonSerialized] public Coroutine unlocking;
        }

        Color _timerColor = Color.white;
        int _lastCoins = -1;
        int _lastCombo;
        Coroutine _comboPop;

        static IEnumerator Pop(RectTransform rt)
        {
            for (float elapsed = 0; elapsed < 0.25f; elapsed += Time.unscaledDeltaTime)
            {
                rt.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(elapsed / 0.25f * Mathf.PI));
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        void OnLevelStarted(GameController gameController)
        {
            levelLabel.text = $"Level {gameController.LevelNumber}";
            if (chapterLabel != null)
            {
                var chapter = AppServices.Exists ? AppServices.Instance.Database.ChapterFor(gameController.LevelNumber) : null;
                chapterLabel.text = chapter != null ? chapter.title.ToUpperInvariant() : "";
            }
            RefreshPairs();
            timerLabel.text = LevelTimer.Format(gameController.Level.timeLimit);
            SetFill(1f);
            PlaceMarker(star2Marker, gameController.Level.twoStarFraction);
            PlaceMarker(star3Marker, gameController.Level.threeStarFraction);
            OnScore(0, 0);
            RefreshBoosters();
        }

        void SetFill(float fillFraction)
        {
            if (starFillRect != null)
            {
                starFillRect.anchorMax = new Vector2(Mathf.Clamp01(fillFraction), 1f);
            }
            else if (starBarFill != null)
            {
                starBarFill.fillAmount = fillFraction;
            }
        }

        void OnPairsChanged(int _) => RefreshPairs();

        void RefreshPairs()
        {
            if (pairsLabel == null)
            {
                return;
            }

            pairsLabel.text = $"{game.PairsMatched}<size=58%><color=#5f8f8a>/{game.PairsTotal}</color></size>";
        }

        void PlaceMarker(Image marker, float fraction)
        {
            if (marker == null || starBarRect == null)
            {
                return;
            }

            var rt = marker.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(fraction, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        void OnTick(float left, float limit)
        {
            timerLabel.text = LevelTimer.Format(left);
            float fill = Onet.Core.ScoreSystem.StarBarFill(left, limit);
            SetFill(fill);
            if (star3Marker)
            {
                star3Marker.sprite = fill >= game.Level.threeStarFraction ? starOn : starOff;
            }

            if (star2Marker)
            {
                star2Marker.sprite = fill >= game.Level.twoStarFraction ? starOn : starOff;
            }

            bool urgent = left < 10f && left > 0f;
            timerLabel.color = left < 10f ? new Color(0.95f, 0.30f, 0.28f) : _timerColor;
            timerLabel.rectTransform.localScale = Vector3.one * (urgent ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : 1f);
        }

        void OnScore(int score, int combo)
        {
            if (scoreLabel)
            {
                scoreLabel.text = score.ToString("N0");
            }

            if (comboLabel)
            {
                comboLabel.gameObject.SetActive(combo > 1);
                comboLabel.text = $"Combo x{combo}";
                if (combo > 1 && combo != _lastCombo)
                {
                    if (_comboPop != null)
                    {
                        StopCoroutine(_comboPop);
                    }

                    _comboPop = StartCoroutine(Pop(comboLabel.rectTransform));
                }
                _lastCombo = combo;
            }
        }

        void OnPairMatched(int gained)
        { /* hook for floating "+20" text / SFX / haptics */ }

        void OnBoosterTapped(BoosterType boosterType)
        {
            if (game.Save.GetBooster(boosterType) <= 0)
            {
                // Simple in-place purchase; swap for a shop popup in production
                if (!game.BuyBooster(boosterType))
                {
                    ShowToast("Not enough coins");
                }

                return;
            }
            if (!game.UseBooster(boosterType))
            {
                ShowToast("Can't use that right now");
            }
        }

        void RefreshBoosters()
        {
            foreach (var boosterButton in boosterButtons)
            {
                int count = game.Save.GetBooster(boosterButton.type);
                bool locked = game.LevelNumber < game.Config.Get(boosterButton.type).unlockLevel;
                boosterButton.countLabel.text = count.ToString();
                var badge = boosterButton.countLabel.transform.parent;
                (badge != null ? badge.gameObject : boosterButton.countLabel.gameObject).SetActive(!locked && count > 0);
                if (boosterButton.plusBadge)
                {
                    boosterButton.plusBadge.SetActive(!locked && count == 0);
                }

                int unlockLevel = game.Config.Get(boosterButton.type).unlockLevel;
                if (boosterButton.lockLabel)
                {
                    boosterButton.lockLabel.text = "Lv " + unlockLevel;
                }

                boosterButton.button.interactable = !locked;

                // The level that unlocks a booster plays the unlock once; players already past it just see it open.
                string unlockKey = "unlock_" + boosterButton.type;
                bool firstTime = !locked && !game.Save.HasSeenTutorial(unlockKey);
                if (!locked)
                {
                    game.Save.MarkTutorialSeen(unlockKey);
                }

                if (firstTime && game.LevelNumber == unlockLevel && boosterButton.lockIcon != null)
                {
                    boosterButton.unlocking = StartCoroutine(PlayUnlock(boosterButton));
                }
                else if (boosterButton.unlocking == null && boosterButton.lockIcon)
                {
                    boosterButton.lockIcon.SetActive(locked);
                }
            }
        }

        /// <summary>The padlock jiggles, springs open, then floats off with its "Lv N" chip and the booster pops.</summary>
        IEnumerator PlayUnlock(BoosterButton boosterButton)
        {
            var lockRt = (RectTransform)boosterButton.lockIcon.transform;
            var padlockTf = lockRt.Find("Padlock");
            var padlock = padlockTf != null ? padlockTf.GetComponent<Image>() : null;
            var group = boosterButton.lockIcon.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = boosterButton.lockIcon.AddComponent<CanvasGroup>();
            }

            Sprite closed = padlock != null ? padlock.sprite : null;
            Vector2 home = lockRt.anchoredPosition;
            boosterButton.lockIcon.SetActive(true);
            group.alpha = 1f;

            yield return new WaitForSecondsRealtime(0.6f);           // let the board intro draw the eye first

            for (float elapsed = 0; elapsed < 0.4f; elapsed += Time.unscaledDeltaTime)  // jiggle, faster and smaller towards the end
            {
                float progress = elapsed / 0.4f;
                lockRt.localRotation = Quaternion.Euler(0, 0, 12f * Mathf.Sin(elapsed * 45f) * (1f - progress));
                yield return null;
            }
            lockRt.localRotation = Quaternion.identity;

            if (padlock != null && padlockOpen != null)
            {
                padlock.sprite = padlockOpen;
            }

            if (sfx != null)
            {
                sfx.Play(Sfx.Click, 0.8f);
            }

            for (float elapsed = 0; elapsed < 0.18f; elapsed += Time.unscaledDeltaTime)
            {
                lockRt.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(elapsed / 0.18f * Mathf.PI * 0.5f));
                yield return null;
            }

            if (sfx != null)
            {
                sfx.Play(Sfx.Hint, 1.1f);
            }

            StartCoroutine(Pop((RectTransform)boosterButton.button.transform));
            for (float elapsed = 0; elapsed < 0.45f; elapsed += Time.unscaledDeltaTime)
            {
                float progress = elapsed / 0.45f;
                lockRt.anchoredPosition = home + Vector2.up * (60f * progress);
                lockRt.localScale = Vector3.one * Mathf.Lerp(1.25f, 0.9f, progress);
                group.alpha = 1f - progress * progress;
                yield return null;
            }

            boosterButton.lockIcon.SetActive(false);
            lockRt.anchoredPosition = home;
            lockRt.localScale = Vector3.one;
            group.alpha = 1f;
            if (padlock != null)
            {
                padlock.sprite = closed;
            }

            boosterButton.unlocking = null;
        }

        Coroutine _toast;
        void ShowToast(string msg)
        {
            if (toastGroup == null)
            {
                return;
            }

            if (_toast != null)
            {
                StopCoroutine(_toast);
            }

            _toast = StartCoroutine(ToastRoutine(msg));
        }

        IEnumerator ToastRoutine(string msg)
        {
            toastLabel.text = msg;
            for (float elapsed = 0; elapsed < 0.2f; elapsed += Time.unscaledDeltaTime)
            {
                toastGroup.alpha = elapsed / 0.2f;
                yield return null;
            }
            toastGroup.alpha = 1;
            yield return new WaitForSecondsRealtime(1.4f);
            for (float elapsed = 0; elapsed < 0.3f; elapsed += Time.unscaledDeltaTime)
            {
                toastGroup.alpha = 1 - elapsed / 0.3f;
                yield return null;
            }
            toastGroup.alpha = 0;
        }
    }
}
