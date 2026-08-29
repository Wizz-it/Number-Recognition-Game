using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tombol mic reusable untuk semua game.
/// Menggunakan plugin SpeechToText yang sudah ada di project.
///
/// MODE PUSH-TO-TALK (default): TAHAN tombol untuk bicara, LEPAS untuk berhenti.
/// Saat dilepas, sesi diselesaikan (ForceStop) → hasil dikirim via onFinalText.
/// Setelah lepas, tidak ada suara baru yang masuk sampai ditahan lagi.
/// </summary>
public class MicSTTButton : MonoBehaviour, ISpeechToTextListener,
    IPointerDownHandler, IPointerUpHandler
{
    [Header("UI")]
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Events")]
    public UnityEvent<string> onFinalText;
    public UnityEvent<string> onError;

    [Header("Settings")]
    [SerializeField] private string locale = "id-ID";
    [SerializeField] private bool showPartial = false;

    [Tooltip("TAHAN untuk bicara, lepas untuk berhenti (push-to-talk). " +
             "Jika false → sekali tap mulai mendengarkan (mode lama).")]
    [SerializeField] private bool holdToTalk = true;

    [Tooltip("Berapa kali coba ulang otomatis bila layanan suara error transien " +
             "(mis. code 11 SERVER_DISCONNECTED yang sering sembuh bila diulang).")]
    [SerializeField] private int maxRetries = 2;

    private bool busy;
    private bool holding;
    private int  _retryCount;

    private void Awake()
    {
        // Mode tap (lama) hanya bila push-to-talk dimatikan.
        // Mode hold pakai OnPointerDown/Up (jangan daftarkan onClick agar tidak dobel).
        if (button != null && !holdToTalk)
            button.onClick.AddListener(StartListening);
    }

    // ── Push-to-talk: tahan untuk bicara, lepas untuk selesai ──────────────────

    public void OnPointerDown(PointerEventData _)
    {
        if (!holdToTalk) return;
        holding = true;
        _retryCount = 0;       // gesture baru → reset hitungan retry
        StartListening();
    }

    public void OnPointerUp(PointerEventData _)
    {
        if (!holdToTalk) return;
        holding = false;

        // Selesaikan sesi → hasil dikirim lewat OnResultReceived.
        // Setelah ini tidak ada suara baru yang masuk sampai ditahan lagi.
        if (busy)
        {
            SetStatus("Memproses...");
            SpeechToText.ForceStop();
        }
        else
        {
            // Dilepas sebelum sesi sempat mulai (tap terlalu cepat / izin belum
            // keluar). Beri petunjuk supaya tidak terasa seperti tombol mati.
            SetStatus("Tahan tombolnya sambil bicara ya 🎤");
        }
    }

    private void Start()
    {
        // Aman dipanggil berkali-kali; plugin biasanya ignore bila sudah init.
        SpeechToText.Initialize(locale);
    }

    // Dipanggil saat tap (mode lama) — reset retry karena ini gesture baru user.
    public void StartListening()
    {
        if (!holdToTalk) _retryCount = 0;
        BeginSession();
    }

    private void BeginSession()
    {
        if (busy) return;

        SpeechToText.RequestPermissionAsync(permission =>
        {
            if (permission != SpeechToText.Permission.Granted)
            {
                EmitError("Mic belum diizinkan ya");
                holding = false;
                return;
            }

            // Mode hold: bila tombol sudah dilepas sebelum izin keluar → batal.
            if (holdToTalk && !holding) return;

            busy = true;
            // Di mode hold tombol tetap interaktif agar OnPointerUp pasti terbaca.
            if (!holdToTalk) SetInteractable(false);
            SetStatus("Mendengarkan...");
            // Param ke-3 = preferOfflineRecognition (BUKAN partial). Pakai online (false);
            // partial results selalu aktif di plugin & cuma DITAMPILKAN bila showPartial.
            SpeechToText.Start(this, true, false);
        });
    }

    public void ForceStop()
    {
        SpeechToText.ForceStop();
        busy    = false;
        holding = false;
        SetInteractable(true);
    }

    // ISpeechToTextListener
    public void OnReadyForSpeech() { }
    public void OnBeginningOfSpeech() { }
    public void OnVoiceLevelChanged(float normalizedVoiceLevel) { }

    public void OnPartialResultReceived(string spokenText)
    {
        if (showPartial) SetStatus(spokenText);
    }

    public void OnResultReceived(string spokenText, int? errorCode)
    {
        busy = false;
        SetInteractable(true);

        if (errorCode.HasValue)
        {
            int code = errorCode.Value;
            Debug.LogWarning($"[MicSTT] STT error code: {code}");

            // Error transien (layanan suara putus/sibuk/jaringan) sering sembuh bila
            // diulang. Coba ulang otomatis selama tombol MASIH ditahan (atau mode tap).
            bool transient = code == 1 || code == 2 || code == 4 ||
                             code == 5 || code == 8 || code == 11;
            if (transient && _retryCount < maxRetries && (!holdToTalk || holding))
            {
                _retryCount++;
                SetStatus("Sebentar ya...");
                StartCoroutine(RetryAfter(0.35f));
                return;
            }

            _retryCount = 0;
            EmitError(FriendlyError(code));
            return;
        }

        _retryCount = 0;
        var text = (spokenText ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            EmitError("Tidak terdengar, coba ulangi ya");
            return;
        }

        SetStatus(text);
        onFinalText?.Invoke(text);
    }

    private IEnumerator RetryAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        // Bila sudah dilepas (push-to-talk) → batal, jangan mulai sesi baru.
        if (holdToTalk && !holding) { _retryCount = 0; yield break; }
        BeginSession();
    }

    // Pesan ramah anak (kode mentah tetap di-log untuk developer).
    private static string FriendlyError(int code)
    {
        switch (code)
        {
            case 9:  return "Mic belum diizinkan. Aktifkan izin mikrofon ya";
            case 6:
            case 7:  return "Belum terdengar, coba lagi ya";
            case 12:
            case 13: return "Bahasa suara belum tersedia di perangkat ini";
            default: return "Suara gagal dikenali, coba lagi ya";
        }
    }

    private void EmitError(string message)
    {
        SetStatus(message);
        onError?.Invoke(message);
    }

    private void SetStatus(string s)
    {
        if (statusText != null) statusText.text = s;
    }

    private void SetInteractable(bool interactable)
    {
        if (button != null) button.interactable = interactable;
    }
}

