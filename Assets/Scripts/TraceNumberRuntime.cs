using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime helper yang dibawa oleh prefab trace angka.
/// Bisa auto ambil path collider/checkpoint jika belum diisi manual.
/// </summary>
public class TraceNumberRuntime : MonoBehaviour
{
    [SerializeField] private PolygonCollider2D pathCollider;
    [SerializeField] private List<TraceCheckpoint> checkpoints = new();

    public Collider2D PathCollider => pathCollider;
    public int CheckpointCount => checkpoints != null ? checkpoints.Count : 0;

    public void CacheReferences(float normalAlpha, float activeAlpha)
    {
        if (pathCollider == null)
            pathCollider = GetComponentInChildren<PolygonCollider2D>(true);

        // SELALU bangun ulang daftar checkpoint dari anak prefab, URUT berdasar nama
        // (point_1, point_2, ...). Supaya edit manual di Unity (tambah/geser/hapus
        // checkpoint) langsung terpakai dengan urutan benar — tanpa perlu mengatur
        // daftar di Inspector. Beri nama point_<angka> sesuai urutan tulisan.
        var found = new List<TraceCheckpoint>(GetComponentsInChildren<TraceCheckpoint>(true));
        found.Sort((a, b) => CheckpointOrder(a).CompareTo(CheckpointOrder(b)));
        checkpoints = found;

        if (pathCollider == null)
            Debug.LogWarning($"[TraceNumberRuntime] PolygonCollider2D path belum di-assign pada prefab {name}");

        SetPathHighlight(activeAlpha > 0f ? activeAlpha : normalAlpha);
    }

    public TraceCheckpoint GetCheckpoint(int index)
    {
        if (checkpoints == null || index < 0 || index >= checkpoints.Count)
            return null;

        return checkpoints[index];
    }

    // Ambil nomor urut dari akhir nama, mis. "point_3" → 3, "point_10" → 10.
    // Tanpa angka → ditaruh paling belakang.
    private static int CheckpointOrder(TraceCheckpoint c)
    {
        if (c == null) return int.MaxValue;
        string n = c.name;
        int end = n.Length;
        while (end > 0 && !char.IsDigit(n[end - 1])) end--;
        int start = end;
        while (start > 0 && char.IsDigit(n[start - 1])) start--;
        if (start >= end) return int.MaxValue;
        return int.TryParse(n.Substring(start, end - start), out int v) ? v : int.MaxValue;
    }

    public void ResetAllCheckpoints(Color idleColor)
    {
        if (checkpoints == null) return;
        for (int i = 0; i < checkpoints.Count; i++)
        {
            if (checkpoints[i] == null) continue;
            checkpoints[i].SetIdle(idleColor);
        }
    }

    private void SetPathHighlight(float alpha)
    {
        var renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            var c = renderers[i].color;
            c.a = alpha;
            renderers[i].color = c;
        }

        var graphics = GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            var c = graphics[i].color;
            c.a = alpha;
            graphics[i].color = c;
        }
    }
}
