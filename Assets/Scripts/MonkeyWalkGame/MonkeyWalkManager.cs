using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonkeyWalkGame
{
    public class MonkeyWalkManager : MonoBehaviour
    {
        public static MonkeyWalkManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private MonkeyWalker monkeyWalker;
        [SerializeField] private MonkeyVisualEffects monkeyVisualEffects;
        [SerializeField] private MonkeyQuestionDatabase questionDatabase;
        [SerializeField] private MonkeyQuizUI quizUI;
        [SerializeField] private MonkeyProgressUI progressUI;
        [SerializeField] private MonkeyAudioManager audioManager;
        [SerializeField] private UnityEngine.UI.Button backpageButton;

        [Header("Game Settings")]
        [SerializeField] private int totalBananasToCollect = 5;

        private int         _collectedCount = 0;
        private BananaPoint _currentBanana;

        // ── Lifecycle ─────────────────────────────────────────────────────────

        private void Awake()
        {
            // Singleton — wajib jadi Instance sebelum Start() komponen lain berjalan
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            // Daftarkan backpage button di Awake agar tidak bergantung pada urutan Start()
            if (backpageButton != null)
                backpageButton.onClick.AddListener(ReturnToMenu);
        }

        private void Start()
        {
            // Inisialisasi QuizUI setelah Instance sudah pasti terdaftar
            if (quizUI != null)
                quizUI.Initialize();

            if (progressUI) progressUI.UpdateProgressText(_collectedCount, totalBananasToCollect);
            if (quizUI)     quizUI.HidePopup();

            // Monyet mulai jalan
            if (monkeyWalker) monkeyWalker.SetWalkingState(true);
        }

        // ── Banana Logic ──────────────────────────────────────────────────────

        public void OnBananaReached(BananaPoint banana)
        {
            if (monkeyWalker) monkeyWalker.SetWalkingState(false);

            _currentBanana = banana;
            _currentBanana.gameObject.SetActive(false);

            var question = questionDatabase != null ? questionDatabase.GetRandomQuestion() : null;
            if (question != null && quizUI != null)
                quizUI.ShowQuestionPopup(question);
            else
                HandleCorrectAnswer(); // fallback jika database kosong
        }

        /// <summary>
        /// Tutup popup soal TANPA menjawab → monyet lanjut jalan. Pisang ini
        /// dilewati (tidak terkumpul). Dipakai tombol "✕" di popup.
        /// </summary>
        public void CloseQuestion()
        {
            if (quizUI) quizUI.HidePopup();

            if (_currentBanana != null)
            {
                Destroy(_currentBanana.gameObject); // pisang dilewati (collider sudah mati)
                _currentBanana = null;
            }

            if (monkeyWalker) monkeyWalker.SetWalkingState(true);
        }

        // ── Answer Validation ─────────────────────────────────────────────────

        public void ValidateAnswer(int answeredNumber, int correctAnswer)
        {
            if (answeredNumber == correctAnswer)
                HandleCorrectAnswer();
            else
                HandleWrongAnswer();
        }

        private void HandleCorrectAnswer()
        {
            if (audioManager)       audioManager.PlayCorrectSound();
            if (audioManager)       audioManager.PlayPintarVoice(); // "Kamu pintar" tiap soal benar
            if (monkeyVisualEffects) monkeyVisualEffects.PlayHappyEffect();

            _collectedCount++;
            if (progressUI) progressUI.UpdateProgressText(_collectedCount, totalBananasToCollect);

            if (_currentBanana != null)
            {
                Destroy(_currentBanana.gameObject);
                _currentBanana = null;
            }

            StartCoroutine(ResumeWalkRoutine());
        }

        private void HandleWrongAnswer()
        {
            if (audioManager) audioManager.PlayWrongSound();
            if (quizUI)       quizUI.ShowWrongFeedback();
        }

        private IEnumerator ResumeWalkRoutine()
        {
            if (quizUI) quizUI.ShowCorrectFeedback();

            // Tampilkan feedback "Yeay!" selama 2 detik
            yield return new WaitForSeconds(2f);

            if (quizUI) quizUI.HidePopup();

            if (_collectedCount >= totalBananasToCollect)
                FinishLevel();
            else
                if (monkeyWalker) monkeyWalker.SetWalkingState(true);
        }

        private void FinishLevel()
        {
            if (monkeyWalker) monkeyWalker.SetWalkingState(false);
            if (audioManager) audioManager.PlayLevelCompleteSound();
            if (audioManager) audioManager.PlayBerhasilVoice(); // "Kamu berhasil" di akhir (5 soal)
            if (PlaceholderAudio.Instance != null) PlaceholderAudio.Instance.PlayBerhasil(); // efek yeay
            if (quizUI)       quizUI.ShowLevelCompletePanel();
        }

        // ── Navigation ────────────────────────────────────────────────────────

        public void ReturnToMenu()
        {
            SceneLoader.Load(SceneNames.TrainMenu);
        }
    }
}
