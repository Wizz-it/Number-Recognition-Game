using System.Collections;
using UnityEngine;

namespace MonkeyWalkGame
{
    /// <summary>
    /// Menghasilkan kupu-kupu yang melintas layar secara periodik.
    ///
    /// SETUP:
    ///   Pasang ke GameObject "ButterflySpawner".
    ///   Assign "butterflyPrefab" (sprite kupu-kupu simpel) di Inspector.
    ///   Jika prefab null, kupu-kupu berwarna kuning placeholder akan di-spawn
    ///   menggunakan primitive sprite sebagai fallback.
    ///
    /// CARA KERJA:
    ///   Kupu-kupu muncul dari kanan layar, melayang ke kiri dengan
    ///   gerakan sinusoidal naik-turun, lalu menghilang setelah keluar layar.
    ///   Interval kemunculan acak dalam rentang [minInterval, maxInterval].
    /// </summary>
    public class ButterflyAmbient : MonoBehaviour
    {
        [Header("Prefab")]
        [Tooltip("Prefab kupu-kupu (SpriteRenderer). Jika null, pakai placeholder warna kuning.")]
        [SerializeField] private GameObject butterflyPrefab;

        [Header("Spawn Settings")]
        [Tooltip("Interval minimum kemunculan kupu-kupu (detik)")]
        [SerializeField] private float minInterval = 5f;

        [Tooltip("Interval maksimum kemunculan kupu-kupu (detik)")]
        [SerializeField] private float maxInterval = 12f;

        [Tooltip("Maksimum kupu-kupu aktif bersamaan")]
        [SerializeField] private int maxActive = 3;

        [Header("Flight Config")]
        [Tooltip("Kecepatan melayang kupu-kupu (unit world / detik)")]
        [SerializeField] private float flightSpeed = 2f;

        [Tooltip("Amplitudo gerakan naik-turun")]
        [SerializeField] private float wobbleAmplitude = 0.5f;

        [Tooltip("Frekuensi gerakan naik-turun")]
        [SerializeField] private float wobbleFrequency = 2f;

        [Tooltip("Rentang posisi Y spawn")]
        [SerializeField] private float minY = -0.5f;
        [SerializeField] private float maxY = 3f;

        private int   _activeCount = 0;
        private Camera _cam;

        private void Start()
        {
            _cam = Camera.main;
            StartCoroutine(SpawnLoop());
        }

        private IEnumerator SpawnLoop()
        {
            while (true)
            {
                float waitTime = Random.Range(minInterval, maxInterval);
                yield return new WaitForSeconds(waitTime);

                if (_activeCount < maxActive)
                    StartCoroutine(FlyAcross());
            }
        }

        private IEnumerator FlyAcross()
        {
            _activeCount++;

            // Tentukan spawn pos dari kanan kamera
            float camX   = _cam != null ? _cam.transform.position.x : 0f;
            float startX = camX + (_cam != null ? _cam.orthographicSize * _cam.aspect + 2f : 12f);
            float startY = Random.Range(minY, maxY);
            float endX   = camX - (_cam != null ? _cam.orthographicSize * _cam.aspect + 2f : 12f);

            // Spawn atau buat placeholder
            GameObject butterfly = butterflyPrefab != null
                ? Instantiate(butterflyPrefab, new Vector3(startX, startY, -0.5f), Quaternion.identity)
                : CreatePlaceholder(startX, startY);

            butterfly.transform.SetParent(transform);

            // Hadap kiri (flip X)
            var sr = butterfly.GetComponent<SpriteRenderer>();
            if (sr != null) sr.flipX = true;

            float phase = Random.Range(0f, Mathf.PI * 2f);
            float baseY = startY;

            // Terbang ke kiri
            while (butterfly != null && butterfly.transform.position.x > endX)
            {
                float t = Time.time * wobbleFrequency + phase;
                float y = baseY + Mathf.Sin(t) * wobbleAmplitude;

                butterfly.transform.position = new Vector3(
                    butterfly.transform.position.x - flightSpeed * Time.deltaTime,
                    y,
                    butterfly.transform.position.z);

                yield return null;
            }

            if (butterfly != null)
                Destroy(butterfly);

            _activeCount--;
        }

        private static GameObject CreatePlaceholder(float x, float y)
        {
            var go = new GameObject("Butterfly_Placeholder");
            go.transform.position   = new Vector3(x, y, -0.5f);
            go.transform.localScale = Vector3.one * 0.4f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color        = new Color(1f, 0.92f, 0.1f); // Kuning
            sr.sortingOrder = 3;
            return go;
        }
    }
}
