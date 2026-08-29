using UnityEngine;

/// <summary>
/// State sederhana untuk menyimpan pilihan usia antar scene.
/// </summary>
public static class AppState
{
    public static AgeGroup SelectedAgeGroup { get; private set; } = AgeGroup.Paud;

    public static void SetAgeGroup(AgeGroup group)
    {
        SelectedAgeGroup = group;
        Debug.Log($"[AppState] SelectedAgeGroup = {group}");
    }
}

