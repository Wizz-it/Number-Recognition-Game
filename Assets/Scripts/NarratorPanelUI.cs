using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel narator hewan: avatar + bubble teks + tombol ulangi.
/// AudioClip opsional (kalau ada rekaman narasi).
/// </summary>
public class NarratorPanelUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image narratorImage;
    [SerializeField] private TextMeshProUGUI bubbleText;
    [SerializeField] private Button replayButton;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [Header("Animation (optional)")]
    [SerializeField] private Animator animator;
    [SerializeField] private string talkingBool = "Talking";

    private string lastText;
    private AudioClip lastClip;
    private Coroutine currentRoutine;

    private void Awake()
    {
        if (replayButton != null)
            replayButton.onClick.AddListener(ReplayLast);
    }

    public void SetNarratorSprite(Sprite sprite)
    {
        if (narratorImage != null) narratorImage.sprite = sprite;
    }

    public void PlayInstruction(string text, AudioClip clip, Action onComplete = null)
    {
        lastText = text;
        lastClip = clip;

        if (currentRoutine != null) StopCoroutine(currentRoutine);
        currentRoutine = StartCoroutine(PlayRoutine(text, clip, onComplete));
    }

    public bool IsPlaying => audioSource != null && audioSource.isPlaying;

    private void ReplayLast()
    {
        if (string.IsNullOrWhiteSpace(lastText) && lastClip == null)
            return;

        PlayInstruction(lastText, lastClip);
    }

    private IEnumerator PlayRoutine(string text, AudioClip clip, Action onComplete)
    {
        if (bubbleText != null) bubbleText.text = text;

        SetTalking(true);

        float duration;
        if (audioSource != null && clip != null)
        {
            audioSource.clip = clip;
            audioSource.Play();
            duration = clip.length;
        }
        else
        {
            // Fallback kalau belum punya audio: estimasi durasi bacaan agar tetap bisa "dengar dulu".
            duration = Mathf.Clamp(0.8f + (text?.Length ?? 0) * 0.04f, 1.2f, 5.0f);
        }

        yield return new WaitForSeconds(duration);

        SetTalking(false);
        currentRoutine = null;
        onComplete?.Invoke();
    }

    private void SetTalking(bool talking)
    {
        if (animator != null && !string.IsNullOrWhiteSpace(talkingBool))
            animator.SetBool(talkingBool, talking);
    }
}

