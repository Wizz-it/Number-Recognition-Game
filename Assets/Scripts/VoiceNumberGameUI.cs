using TMPro;
using UnityEngine;

/// <summary>
/// Contoh 1 mini-game "jawab pakai suara" yang bisa dipakai untuk PAUD & TK.
/// Rentang angka di UI tidak ditampilkan sebagai "1-5" / "1-10"; hanya dipakai internal.
/// </summary>
public class VoiceNumberGameUI : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private ListenThenAnswerGate gate;
    [SerializeField] private NarratorPanelUI narrator;

    [Header("Mic")]
    [SerializeField] private MicSTTButton mic;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private TextMeshProUGUI resultText;

    [Header("Audio (optional)")]
    [SerializeField] private AudioClip[] numberClips0To10 = new AudioClip[11];

    private int target;
    private int min;
    private int max;

    private void Awake()
    {
        if (mic != null)
        {
            mic.onFinalText.AddListener(OnMicFinalText);
            mic.onError.AddListener(msg =>
            {
                if (resultText != null) resultText.text = msg;
            });
        }
    }

    private void Start()
    {
        // PAUD: 1-5, TK: 1-10 (internal, tidak ditulis di menu/hub).
        if (AppState.SelectedAgeGroup == AgeGroup.Paud)
        {
            min = 1;
            max = 5;
        }
        else
        {
            min = 1;
            max = 10;
        }

        NextQuestion();
    }

    public void NextQuestion()
    {
        target = Random.Range(min, max + 1);

        if (resultText != null) resultText.text = string.Empty;
        if (promptText != null) promptText.text = "Dengar dulu ya, lalu jawab pakai suara.";

        var instruction = "Sebutkan angka yang narator sebutkan.";
        var clip = GetClip(target);

        // 1) Narator kasih instruksi (fase dengar)
        // 2) Setelah selesai, baru mic/jawaban aktif (fase jawab)
        if (gate != null)
        {
            gate.PlayPromptAndUnlock(instruction, null, () =>
            {
                // Setelah instruksi, narator "mengucapkan" angka target (audio optional).
                // Kita lock lagi saat narator mengucapkan target agar anak benar-benar dengar dulu.
                gate.PlayPromptAndUnlock(NumberToIndonesianWord(target), clip);
            });
        }
        else if (narrator != null)
        {
            narrator.PlayInstruction(NumberToIndonesianWord(target), clip);
        }
    }

    private void OnMicFinalText(string sttText)
    {
        if (resultText == null) return;

        if (!IndonesianNumberParser.TryParse0To10(sttText, out var value))
        {
            resultText.text = "Coba sebutkan angkanya ya.";
            return;
        }

        if (value == target)
        {
            resultText.text = "Benar! Hebat!";
            Invoke(nameof(NextQuestion), 1.2f);
        }
        else
        {
            resultText.text = $"Hampir! Coba lagi.";
        }
    }

    private AudioClip GetClip(int number)
    {
        if (numberClips0To10 == null) return null;
        if (number < 0 || number >= numberClips0To10.Length) return null;
        return numberClips0To10[number];
    }

    private static string NumberToIndonesianWord(int n)
    {
        return n switch
        {
            0 => "nol", 
            1 => "satu",
            2 => "dua",
            3 => "tiga",
            4 => "empat", 
            6 => "enam", 
            7 => "tujuh", 
            8 => "delapan", 
            9 => "sembilan",
            10 => "sepuluh", 
            _ => n.ToString()
        };
    }
}

