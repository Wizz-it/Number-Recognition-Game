using System;
using UnityEngine;

/// <summary>
/// Pola "dengar dulu, baru jawab":
/// - Jawaban/mic dinonaktifkan saat instruksi diputar.
/// - Setelah selesai, jawaban/mic aktif.
/// </summary>
public class ListenThenAnswerGate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NarratorPanelUI narrator;

    [Tooltip("Root UI jawaban (panel pilihan, tombol, dsb). Pakai CanvasGroup supaya gampang disable input.")]
    [SerializeField] private CanvasGroup answerRoot;

    [Tooltip("Optional: object overlay 'ikon telinga' saat mendengar.")]
    [SerializeField] private GameObject listeningOverlay;

    public void PlayPromptAndUnlock(string text, AudioClip clip, Action onUnlocked = null)
    {
        Lock();
        if (narrator == null)
        {
            Debug.LogWarning("[ListenThenAnswerGate] Narrator belum di-assign, unlock langsung.");
            Unlock();
            onUnlocked?.Invoke();
            return;
        }

        narrator.PlayInstruction(text, clip, () =>
        {
            Unlock();
            onUnlocked?.Invoke();
        });
    }

    public void Lock()
    {
        if (answerRoot != null)
        {
            answerRoot.interactable = false;
            answerRoot.blocksRaycasts = false;
        }
        if (listeningOverlay != null) listeningOverlay.SetActive(true);
    }

    public void Unlock()
    {
        if (answerRoot != null)
        {
            answerRoot.interactable = true;
            answerRoot.blocksRaycasts = true;
        }
        if (listeningOverlay != null) listeningOverlay.SetActive(false);
    }
}

