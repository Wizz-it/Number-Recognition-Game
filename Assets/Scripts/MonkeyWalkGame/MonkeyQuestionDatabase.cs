using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonkeyWalkGame
{
    [CreateAssetMenu(fileName = "MonkeyQuestionDatabase", menuName = "TrialGameTA/Monkey Question Database")]
    public class MonkeyQuestionDatabase : ScriptableObject
    {
        public List<QuestionData> questions = new();

        // Indeks soal terakhir (runtime, tidak diserialisasi) → hindari ulang berturut-turut.
        [NonSerialized] private int _lastIndex = -1;

        public QuestionData GetRandomQuestion()
        {
            if (questions == null || questions.Count == 0) return null;
            if (questions.Count == 1) return questions[0];

            // Acak, tapi jangan sama dengan soal sebelumnya (lebih bervariasi untuk anak).
            int idx;
            do { idx = UnityEngine.Random.Range(0, questions.Count); }
            while (idx == _lastIndex);

            _lastIndex = idx;
            return questions[idx];
        }
    }

    [Serializable]
    public class QuestionData
    {
        [Tooltip("Jenis soal (contoh: Hitung Benda, Mengenal Angka)")]
        public string questionType = "Hitung Benda";

        [TextArea]
        [Tooltip("Teks pertanyaan yang muncul di UI")]
        public string questionText = "Ada berapa apel?";

        [Tooltip("Jawaban angka yang benar")]
        public int correctAnswer = 3;

        [Tooltip("Gambar benda/angka untuk pertanyaan (opsional). Cocok untuk 'Ini angka berapa?'")]
        public Sprite questionImage;

        [Header("Soal Hitung Benda (opsional)")]
        [Tooltip("Sprite benda yang dihitung (mis. apel). UI akan menampilkan sebanyak 'objectCount'.")]
        public Sprite objectSprite;

        [Tooltip("Berapa banyak benda ditampilkan. 0 = tidak pakai. " +
                 "Untuk soal hitung, biasanya = correctAnswer.")]
        public int objectCount = 0;

        [Tooltip("Audio narasi pertanyaan (opsional)")]
        public AudioClip questionAudio;
    }
}
