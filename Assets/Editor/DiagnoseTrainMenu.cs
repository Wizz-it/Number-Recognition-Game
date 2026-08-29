#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

/// <summary>
/// DIAGNOSTIK SAJA — tidak mengubah apapun.
/// Cetak info lengkap Backgrounds hierarchy ke Console.
/// Akses: Tools > Diagnose TrainMenu Layout
/// </summary>
public class DiagnoseTrainMenu : Editor
{
    [MenuItem("Tools/Diagnose TrainMenu Layout")]
    public static void Run()
    {
        Debug.Log("====== DIAGNOSE TRAINMENU ======");

        // 1. Backgrounds
        var bgGO = GameObject.Find("Backgrounds");
        if (bgGO != null)
        {
            Debug.Log($"[DIAG] Backgrounds found: {bgGO.name}");
            PrintHierarchy(bgGO.transform, 1);
        }
        else
        {
            Debug.LogWarning("[DIAG] Backgrounds NOT FOUND!");
        }

        // 2. Station
        var stationGO = GameObject.Find("Station");
        if (stationGO != null)
        {
            Debug.Log($"[DIAG] Station found: {stationGO.name}");
            PrintRT(stationGO.transform, 1);
            PrintHierarchy(stationGO.transform, 1);
        }

        // 3. TrainScrollArea / TrainContainer
        var scrollArea = GameObject.Find("TrainScrollArea");
        if (scrollArea != null)
        {
            Debug.Log($"[DIAG] TrainScrollArea found");
            PrintRT(scrollArea.transform, 1);
        }

        var container = GameObject.Find("TrainContainer");
        if (container != null)
        {
            Debug.Log($"[DIAG] TrainContainer found");
            PrintRT(container.transform, 1);
            PrintHierarchy(container.transform, 1);
        }

        // 4. TrainCanvas
        var canvas = GameObject.Find("TrainCanvas");
        if (canvas != null)
        {
            Debug.Log($"[DIAG] TrainCanvas found");
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                Debug.Log($"  ScaleMode={scaler.uiScaleMode} RefRes={scaler.referenceResolution} Match={scaler.matchWidthOrHeight}");
            }
            // Print direct children
            for (int i = 0; i < canvas.transform.childCount; i++)
            {
                var c = canvas.transform.GetChild(i);
                Debug.Log($"  Canvas child[{i}]: {c.name}");
            }
        }

        // 5. BackgroundScrollers
        var scrollers = Object.FindObjectsOfType<BackgroundScroller>();
        Debug.Log($"[DIAG] BackgroundScroller count: {scrollers.Length}");
        foreach (var s in scrollers)
        {
            var rt = s.GetComponent<RectTransform>();
            string copyName = s.copyTransform != null ? s.copyTransform.gameObject.name : "NULL!";
            Debug.Log($"  Scroller: {s.gameObject.name} | copy={copyName} | idle={s.idleSpeed} play={s.playSpeed}");
            if (rt != null)
                Debug.Log($"    anchor=({rt.anchorMin.x},{rt.anchorMin.y})-({rt.anchorMax.x},{rt.anchorMax.y}) pos={rt.anchoredPosition} size={rt.sizeDelta}");
        }

        // 6. TrainMenuController
        var ctrl = Object.FindObjectOfType<TrainMenuController>();
        if (ctrl != null)
        {
            Debug.Log($"[DIAG] TrainMenuController:");
            Debug.Log($"  trainContainer={(ctrl.trainContainer != null ? "OK" : "NULL")}");
            Debug.Log($"  locomotive={(ctrl.locomotive != null ? "OK" : "NULL")}");
            Debug.Log($"  snapScroll={(ctrl.snapScroll != null ? "OK" : "NULL")}");
            Debug.Log($"  stationPlayButton={(ctrl.stationPlayButton != null ? ctrl.stationPlayButton.name : "NULL")}");
            Debug.Log($"  locoPlayButton={(ctrl.locoPlayButton != null ? ctrl.locoPlayButton.name : "NULL")}");
            Debug.Log($"  locoStartX={ctrl.locoStartX} screenCenterX={ctrl.screenCenterX}");
            Debug.Log($"  locoLocalX={ctrl.locoLocalX} locoWidth={ctrl.locoWidth}");
            Debug.Log($"  firstWagonLocalX={ctrl.firstWagonLocalX} wagonWidth={ctrl.wagonWidth} wagonSpacing={ctrl.wagonSpacing}");
            if (ctrl.wagonButtons != null)
            {
                Debug.Log($"  wagonButtons.Length={ctrl.wagonButtons.Length}");
                for (int i = 0; i < ctrl.wagonButtons.Length; i++)
                {
                    var wb = ctrl.wagonButtons[i];
                    if (wb != null)
                        Debug.Log($"    [{i}] {wb.name} scene='{wb.targetScene}'");
                }
            }
        }

        Debug.Log("====== END DIAGNOSE ======");
    }

    private static void PrintHierarchy(Transform t, int depth)
    {
        for (int i = 0; i < t.childCount; i++)
        {
            var child = t.GetChild(i);
            string indent = new string(' ', depth * 2);
            string extra = "";

            var img = child.GetComponent<Image>();
            if (img != null)
                extra += $" [Image sprite={(img.sprite != null ? img.sprite.name : "null")} color={img.color}]";

            var btn = child.GetComponent<Button>();
            if (btn != null) extra += " [Button]";

            var scr = child.GetComponent<BackgroundScroller>();
            if (scr != null) extra += $" [Scroller copy={(scr.copyTransform != null ? scr.copyTransform.name : "NULL!")}]";

            Debug.Log($"{indent}{child.name}{extra}");
            PrintRT(child, depth);

            if (child.childCount > 0 && child.childCount < 15)
                PrintHierarchy(child, depth + 1);
        }
    }

    private static void PrintRT(Transform t, int depth)
    {
        var rt = t.GetComponent<RectTransform>();
        if (rt == null) return;
        string indent = new string(' ', depth * 2);
        Debug.Log($"{indent}  RT: anchor=({rt.anchorMin.x:F2},{rt.anchorMin.y:F2})-({rt.anchorMax.x:F2},{rt.anchorMax.y:F2}) pivot=({rt.pivot.x:F2},{rt.pivot.y:F2}) pos={rt.anchoredPosition} size={rt.sizeDelta} scale={rt.localScale}");
    }
}
#endif
