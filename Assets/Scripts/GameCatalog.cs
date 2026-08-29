using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "TrialGameTA/Game Catalog", fileName = "GameCatalog")]
public class GameCatalog : ScriptableObject
{
    public List<GameDefinition> games = new List<GameDefinition>();
}

[Serializable]
public class GameDefinition
{
    [Tooltip("ID internal, mis: voice_numbers")]
    public string id;

    [Tooltip("Judul yang tampil di kartu (tanpa label level angka).")]
    public string title;

    [TextArea]
    public string subtitle;

    public Sprite icon;

    [Tooltip("Scene yang akan dibuka saat kartu ditekan.")]
    public string sceneName;

    [Tooltip("Game ini tersedia untuk kelompok usia mana?")]
    public AgeGroupAvailability availability = AgeGroupAvailability.Both;
}

public enum AgeGroupAvailability
{
    PaudOnly = 0,
    TkOnly = 1,
    Both = 2
}

