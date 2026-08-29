using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonkeyWalkGame
{
    public class MonkeyQuizUI : MonoBehaviour
    {
        [Header("Popup Elements")]
        [SerializeField] private CanvasGroup popupCanvasGroup;
        [SerializeField] private RectTransform popupCard; // kartu soal untuk animasi bounce
        [SerializeField] private TextMeshProUGUI questionTypeText;
        [SerializeField] private TextMeshProUGUI questionContentText;
        [SerializeField] private Image questionImage;

        [Header("Mic / STT")]
        [SerializeField] private MicSTTButton micButton;
        [SerializeField] private TextMeshProUGUI recognizedText;

        [Header("Tombol Tutup")]
        [Tooltip("Tombol ✕ untuk menutup popup soal (opsional). Dibuat otomatis bila kosong.")]
        [SerializeField] private Button closeButton;
        private static Sprite _circleSprite;

        [Header("Jawab via Tap (fallback mic)")]
        [Tooltip("Container tombol pilihan angka (opsional). Dibuat otomatis bila kosong.")]
        [SerializeField] private RectTransform answerChoicesContainer;
        [Tooltip("Jumlah pilihan = jawaban benar + pengecoh.")]
        [SerializeField] private int answerChoiceCount = 3;
        private readonly List<Button> _choiceButtons = new();
        private bool _locked; // true setelah jawaban benar → cegah jawab ganda

        [Header("Hitung Benda (spawn N gambar)")]
        [Tooltip("Container (punya HorizontalLayoutGroup) tempat gambar benda di-spawn")]
        [SerializeField] private Transform objectsContainer;
        [Tooltip("Ukuran tiap gambar benda (px)")]
        [SerializeField] private Vector2 objectSize = new Vector2(80f, 80f);

        private readonly List<GameObject> _spawnedObjects = new();

        [Header("Feedback")]
        [SerializeField] private TextMeshProUGUI feedbackText;
        [SerializeField] private Color correctColor  = new Color(0.12f, 0.78f, 0.32f);
        [SerializeField] private Color wrongColor    = new Color(0.96f, 0.55f, 0.13f); // oranye lembut, bukan merah agresif

        [Header("End of Level Panel")]
        [SerializeField] private CanvasGroup levelCompletePanel;
        [SerializeField] private Button backToMenuButton;

        [Header("Popup Animation")]
        [SerializeField] private float popInDuration    = 0.35f;
        [SerializeField] private float shakeStrength    = 18f;
        [SerializeField] private int   shakeCount       = 4;
        [SerializeField] private float shakeDuration    = 0.4f;

        private QuestionData _currentQuestion;
        private Coroutine    _animCoroutine;

        // ── Dipanggil oleh MonkeyWalkManager.Start() setelah semua siap ──────

        /// <summary>
        /// Inisialisasi manual — harus dipanggil oleh MonkeyWalkManager setelah Awake()
        /// agar MonkeyWalkManager.Instance sudah tidak null.
        /// </summary>
        public void Initialize()
        {
            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.RemoveAllListeners();
                backToMenuButton.onClick.AddListener(() =>
                {
                    if (MonkeyWalkManager.Instance != null)
                        MonkeyWalkManager.Instance.ReturnToMenu();
                });
            }

            if (micButton != null)
            {
                micButton.onFinalText.RemoveAllListeners();
                micButton.onError.RemoveAllListeners();
                micButton.onFinalText.AddListener(OnSpeechResultReceived);
                micButton.onError.AddListener(OnSpeechErrorReceived);
            }

            EnsureCloseButton();
        }

        // ── Tombol Tutup (✕) ──────────────────────────────────────────────────

        private void EnsureCloseButton()
        {
            if (closeButton == null)
            {
                if (popupCard == null) return; // tak ada tempat menaruh tombol

                var go = new GameObject("CloseQuestionButton",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(popupCard, false);
                rt.anchorMin = rt.anchorMax = Vector2.one;       // pojok kanan-atas kartu
                rt.pivot     = Vector2.one;
                rt.anchoredPosition = new Vector2(-10f, -10f);
                rt.sizeDelta = new Vector2(72f, 72f);

                var img = go.GetComponent<Image>();
                img.sprite         = GetCircleSprite();
                img.color          = new Color(0.95f, 0.42f, 0.30f, 1f); // merah lembut
                img.preserveAspect = true;

                closeButton = go.GetComponent<Button>();
                closeButton.targetGraphic = img;

                // Label "✕"
                var txtGo = new GameObject("X", typeof(RectTransform), typeof(CanvasRenderer));
                var trt = txtGo.GetComponent<RectTransform>();
                trt.SetParent(rt, false);
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
                var txt = txtGo.AddComponent<TextMeshProUGUI>();
                txt.text          = "✕"; // ✕
                txt.alignment     = TextAlignmentOptions.Center;
                txt.fontSize      = 40f;
                txt.fontStyle     = FontStyles.Bold;
                txt.color         = Color.white;
                txt.raycastTarget = false;
            }

            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(OnCloseClicked);
        }

        private void OnCloseClicked()
        {
            if (MonkeyWalkManager.Instance != null)
                MonkeyWalkManager.Instance.CloseQuestion();
            else
                HidePopup();
        }

        // Lingkaran isi (putih, diwarnai via Image.color). Dibuat sekali, di-cache.
        private static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false)
            {
                wrapMode   = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            float c = (S - 1) * 0.5f, r = S * 0.47f;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);

            _circleSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            _circleSprite.name = "CloseCircle(Generated)";
            return _circleSprite;
        }

        // ── Jawab via Tap (pilihan ganda) ─────────────────────────────────────

        // Hanya soal "Pilih Angka" yang jawabannya berupa pilihan → pakai tombol tap.
        // Cocokkan longgar (case-insensitive, cukup mengandung kata "pilih").
        private static bool IsChoiceQuestion(QuestionData q)
        {
            return q != null && (q.questionType ?? "").ToLower().Contains("pilih");
        }

        // Hapus semua tombol pilihan & sembunyikan containernya (soal non-pilihan).
        private void ClearAnswerChoices()
        {
            for (int i = 0; i < _choiceButtons.Count; i++)
                if (_choiceButtons[i] != null) Destroy(_choiceButtons[i].gameObject);
            _choiceButtons.Clear();

            if (answerChoicesContainer != null)
                answerChoicesContainer.gameObject.SetActive(false);
        }

        private void BuildAnswerChoices(QuestionData q)
        {
            EnsureChoicesContainer();
            if (answerChoicesContainer == null || q == null) return;

            answerChoicesContainer.gameObject.SetActive(true); // bisa dimatikan oleh soal sebelumnya

            for (int i = 0; i < _choiceButtons.Count; i++)
                if (_choiceButtons[i] != null) Destroy(_choiceButtons[i].gameObject);
            _choiceButtons.Clear();

            int correct = Mathf.Clamp(q.correctAnswer, 0, 10);

            // Opsi = jawaban benar + pengecoh dekat (0..10, unik).
            var opts = new List<int> { correct };
            int n = Mathf.Clamp(answerChoiceCount, 2, 6), guard = 0;
            while (opts.Count < n && guard++ < 200)
            {
                int d = Mathf.Clamp(correct + Random.Range(-3, 4), 0, 10);
                if (!opts.Contains(d)) opts.Add(d);
            }
            for (int i = opts.Count - 1; i > 0; i--) // acak posisi
            {
                int j = Random.Range(0, i + 1);
                (opts[i], opts[j]) = (opts[j], opts[i]);
            }

            foreach (int num in opts) _choiceButtons.Add(CreateChoiceButton(num));
        }

        private void EnsureChoicesContainer()
        {
            if (answerChoicesContainer != null || popupCard == null) return;

            var go = new GameObject("AnswerChoices", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(popupCard, false);
            rt.anchorMin = new Vector2(0.06f, 0.24f); // band horizontal di bawah-tengah kartu
            rt.anchorMax = new Vector2(0.94f, 0.42f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment        = TextAnchor.MiddleCenter;
            hlg.spacing               = 24f;
            hlg.childForceExpandWidth  = false;
            hlg.childForceExpandHeight = false;
            hlg.childControlWidth      = false;
            hlg.childControlHeight     = false;

            answerChoicesContainer = rt;
        }

        private Button CreateChoiceButton(int number)
        {
            var go = new GameObject($"Choice_{number}",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(answerChoicesContainer, false);
            rt.sizeDelta = new Vector2(100f, 100f);

            var img = go.GetComponent<Image>();
            img.sprite         = GetCircleSprite();
            img.color          = new Color(0.36f, 0.74f, 0.98f, 1f); // biru ramah
            img.preserveAspect = true;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => OnTapAnswer(number));

            var txtGo = new GameObject("Num", typeof(RectTransform), typeof(CanvasRenderer));
            var trt = txtGo.GetComponent<RectTransform>();
            trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text          = number.ToString();
            txt.alignment     = TextAlignmentOptions.Center;
            txt.fontStyle     = FontStyles.Bold;
            txt.fontSize      = 50f;
            txt.color         = Color.white;
            txt.raycastTarget = false;

            return btn;
        }

        private void OnTapAnswer(int number)
        {
            if (_locked || _currentQuestion == null || MonkeyWalkManager.Instance == null) return;
            MonkeyWalkManager.Instance.ValidateAnswer(number, _currentQuestion.correctAnswer);
        }

        private void SetChoicesInteractable(bool on)
        {
            for (int i = 0; i < _choiceButtons.Count; i++)
                if (_choiceButtons[i] != null) _choiceButtons[i].interactable = on;
        }

        // ── Public API ────────────────────────────────────────────────────────

        public void ShowQuestionPopup(QuestionData question)
        {
            _currentQuestion = question;
            _locked = false;

            if (questionTypeText)    questionTypeText.text    = question.questionType;
            if (questionContentText) questionContentText.text = question.questionText;

            if (questionImage != null)
            {
                bool hasImg = question.questionImage != null;
                questionImage.gameObject.SetActive(hasImg);
                if (hasImg) questionImage.sprite = question.questionImage;
            }

            // Soal "Hitung Benda": tampilkan N gambar benda (mis. 5 apel)
            RebuildCountingObjects(question);

            // Mode jawab dari setting: "Tap" → semua soal pakai tombol angka & mic
            // disembunyikan. "Suara" → tombol tap hanya untuk soal "Pilih Angka".
            bool tapMode    = !SettingsManager.AnswerByVoice;
            bool useChoices = tapMode || IsChoiceQuestion(question);
            if (useChoices) BuildAnswerChoices(question);
            else            ClearAnswerChoices();

            if (micButton != null) micButton.gameObject.SetActive(!tapMode);

            if (recognizedText)
            {
                if (tapMode)         recognizedText.text = "Tekan angka yang benar ya";
                else if (useChoices) recognizedText.text = "Tekan angka atau tahan Mic";
                else                 recognizedText.text = "Tahan Mic untuk bicara";
            }
            if (feedbackText)   feedbackText.text   = "";

            ToggleCanvasGroup(popupCanvasGroup, true);

            // Animasi bounce-in
            if (_animCoroutine != null) StopCoroutine(_animCoroutine);
            _animCoroutine = StartCoroutine(AnimateBounceIn());

            // Narasi audio
            if (question.questionAudio != null && MonkeyAudioManager.Instance != null)
                MonkeyAudioManager.Instance.PlayVoiceNarration(question.questionAudio);
        }

        public void HidePopup()
        {
            ToggleCanvasGroup(popupCanvasGroup, false);
            if (micButton != null) micButton.ForceStop();
            ClearCountingObjects();
        }

        // ── Hitung Benda: spawn N gambar ──────────────────────────────────────

        private void RebuildCountingObjects(QuestionData q)
        {
            ClearCountingObjects();
            if (objectsContainer == null) return;

            bool use = q.objectSprite != null && q.objectCount > 0;
            objectsContainer.gameObject.SetActive(use);
            if (!use) return;

            for (int i = 0; i < q.objectCount; i++)
            {
                var go  = new GameObject($"Obj_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(objectsContainer, false);
                var img = go.GetComponent<Image>();
                img.sprite        = q.objectSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                go.GetComponent<RectTransform>().sizeDelta = objectSize;
                _spawnedObjects.Add(go);
            }
        }

        private void ClearCountingObjects()
        {
            for (int i = 0; i < _spawnedObjects.Count; i++)
                if (_spawnedObjects[i] != null) Destroy(_spawnedObjects[i]);
            _spawnedObjects.Clear();
        }

        public void ShowCorrectFeedback()
        {
            _locked = true;                 // cegah jawab ganda (tap/mic) sampai soal berikutnya
            SetChoicesInteractable(false);

            if (feedbackText)
            {
                feedbackText.text  = "Yeay! Kamu Pintar! 🎉";
                feedbackText.color = correctColor;
            }
            if (_animCoroutine != null) StopCoroutine(_animCoroutine);
            _animCoroutine = StartCoroutine(AnimateFeedbackPop(feedbackText));
        }

        public void ShowWrongFeedback()
        {
            if (feedbackText)
            {
                feedbackText.text  = "Coba Lagi Yuk! 💪";
                feedbackText.color = wrongColor;
            }
            if (recognizedText) recognizedText.text = "Tahan Mic untuk bicara 🎤";

            // Shake popup card
            if (_animCoroutine != null) StopCoroutine(_animCoroutine);
            _animCoroutine = StartCoroutine(AnimateShake());
        }

        public void ShowLevelCompletePanel()
        {
            ToggleCanvasGroup(levelCompletePanel, true);
        }

        // ── Animations ────────────────────────────────────────────────────────

        private IEnumerator AnimateBounceIn()
        {
            if (popupCard == null) yield break;

            popupCard.localScale = Vector3.zero;
            float elapsed = 0f;

            while (elapsed < popInDuration)
            {
                elapsed += Time.deltaTime;
                float t      = Mathf.Clamp01(elapsed / popInDuration);
                float eased  = BackEaseOut(t, 0.4f);
                popupCard.localScale = Vector3.one * eased;
                yield return null;
            }
            popupCard.localScale = Vector3.one;
        }

        private IEnumerator AnimateShake()
        {
            if (popupCard == null) yield break;

            Vector2 origin  = popupCard.anchoredPosition;
            float   elapsed = 0f;
            float   step    = shakeDuration / (shakeCount * 2);

            for (int i = 0; i < shakeCount * 2; i++)
            {
                float dir = (i % 2 == 0) ? 1f : -1f;
                float targetX = origin.x + dir * shakeStrength;
                elapsed = 0f;

                while (elapsed < step)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / step);
                    popupCard.anchoredPosition = new Vector2(
                        Mathf.Lerp(popupCard.anchoredPosition.x, targetX, t),
                        origin.y);
                    yield return null;
                }
            }
            popupCard.anchoredPosition = origin;
        }

        private IEnumerator AnimateFeedbackPop(TextMeshProUGUI target)
        {
            if (target == null) yield break;

            float duration = 0.25f;
            float peak     = 1.3f;
            float half     = duration * 0.5f;
            float t        = 0f;

            target.rectTransform.localScale = Vector3.one;

            while (t < half)
            {
                t += Time.deltaTime;
                float alpha = Mathf.Clamp01(t / half);
                target.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, peak, alpha);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float alpha = Mathf.Clamp01(t / half);
                target.rectTransform.localScale = Vector3.one * Mathf.Lerp(peak, 1f, alpha);
                yield return null;
            }
            target.rectTransform.localScale = Vector3.one;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static void ToggleCanvasGroup(CanvasGroup cg, bool isVisible)
        {
            if (cg == null) return;
            cg.alpha          = isVisible ? 1f : 0f;
            cg.interactable   = isVisible;
            cg.blocksRaycasts = isVisible;
        }

        private static float BackEaseOut(float t, float s)
        {
            float c1 = 1.70158f * s * 2f;
            float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        // ── STT Callbacks ─────────────────────────────────────────────────────

        private void OnSpeechResultReceived(string spokenText)
        {
            if (_locked || _currentQuestion == null) return; // sudah dijawab benar → abaikan

            if (IndonesianNumberParser.TryParse0To10(spokenText, out int parsedNumber))
            {
                if (recognizedText) recognizedText.text = parsedNumber.ToString();
                if (MonkeyWalkManager.Instance != null)
                    MonkeyWalkManager.Instance.ValidateAnswer(parsedNumber, _currentQuestion.correctAnswer);
            }
            else
            {
                // STT mengembalikan teks tapi BUKAN angka yang kami kenali.
                // JANGAN dihitung salah — anak mungkin sudah benar tapi suaranya
                // tidak terbaca jelas. Cukup minta sebut ulang angkanya.
                if (recognizedText) recognizedText.text = "Belum jelas, sebut angkanya lagi ya 🎤";
            }
        }

        private void OnSpeechErrorReceived(string errorMsg)
        {
            if (_locked) return;
            if (recognizedText) recognizedText.text = errorMsg;
        }
    }
}
