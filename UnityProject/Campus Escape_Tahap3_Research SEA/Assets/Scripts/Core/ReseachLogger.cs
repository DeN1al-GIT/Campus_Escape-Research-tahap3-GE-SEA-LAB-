using System;
using System.Globalization;
using System.IO;
using UnityEngine;

public class ResearchLogger : MonoBehaviour
{
    private float sessionStartTime;
    private float firstDetectionTime = -1f;
    private float accumulatedStuckTime = 0f;
    private int accumulatedStuckCount = 0;

    private float frameTimeSum = 0f;
    private int frameCount = 0;
    private bool sessionActive = false;

    public void StartNewSession()
    {
        sessionStartTime = Time.unscaledTime;
        firstDetectionTime = -1f;
        accumulatedStuckTime = 0f;
        accumulatedStuckCount = 0;
        frameTimeSum = 0f;
        frameCount = 0;
        sessionActive = true;
    }

    private void Update()
    {
        if (!sessionActive || Time.timeScale <= 0f) return;
        frameTimeSum += Time.unscaledDeltaTime * 1000f; // ms
        frameCount++;
    }

    public void SnapshotCurrentSceneMetrics()
    {
        SatpamFSM[] fsms = FindObjectsByType<SatpamFSM>(FindObjectsSortMode.None);
        foreach (var fsm in fsms)
        {
            if (!fsm.enabled) continue;
            accumulatedStuckTime += fsm.totalStuckTime;
            accumulatedStuckCount += fsm.stuckCount;
            if (fsm.firstDetectionTime >= 0f && firstDetectionTime < 0f)
                firstDetectionTime = Time.unscaledTime - sessionStartTime;
        }

        SatpamBT[] bts = FindObjectsByType<SatpamBT>(FindObjectsSortMode.None);
        foreach (var bt in bts)
        {
            if (!bt.enabled) continue;
            accumulatedStuckTime += bt.totalStuckTime;
            accumulatedStuckCount += bt.stuckCount;
            if (bt.firstDetectionTime >= 0f && firstDetectionTime < 0f)
                firstDetectionTime = Time.unscaledTime - sessionStartTime;
        }
    }

    public void LogSessionEnd(
        AIMode mode,
        string outcome,
        string escapePoint,
        string endingType = "None",
        bool sideQuestCompleted = false,
        int outdoorDetections = 0)
    {
        if (!sessionActive) return;
        SnapshotCurrentSceneMetrics();
        sessionActive = false;

        float duration = Time.unscaledTime - sessionStartTime;
        float avgFrameMs = frameCount > 0 ? (frameTimeSum / frameCount) : 0f;

        string csvPath = GetCsvPath();
        string dir = Path.GetDirectoryName(csvPath);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

        bool writeHeader = !File.Exists(csvPath);
        using (StreamWriter sw = new StreamWriter(csvPath, true))
        {
            if (writeHeader)
            {
                sw.WriteLine("Timestamp,AIMode,Outcome,EndingType,SideQuestCompleted,OutdoorDetections,EscapePoint,SessionDuration_s,FirstDetectionTime_s,TotalStuckTime_s,TotalStuckCount,AvgCpuFrameMs");
            }

            var inv = CultureInfo.InvariantCulture;
            string line = string.Join(",",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                mode.ToString(),
                outcome,
                endingType,
                sideQuestCompleted ? "1" : "0",
                outdoorDetections.ToString(inv),
                escapePoint,
                duration.ToString("F2", inv),
                firstDetectionTime.ToString("F2", inv),
                accumulatedStuckTime.ToString("F2", inv),
                accumulatedStuckCount.ToString(inv),
                avgFrameMs.ToString("F3", inv)
            );
            sw.WriteLine(line);
        }

        Debug.Log($"[CSV LOGGED] {mode} | {outcome} ({endingType}) | SideQuest: {sideQuestCompleted} | Stuck: {accumulatedStuckCount} ({accumulatedStuckTime:F2}s) | AvgCPU: {avgFrameMs:F2}ms -> {csvPath}");
    }

    private string GetCsvPath()
    {
#if UNITY_EDITOR
        DirectoryInfo projectDir = Directory.GetParent(Application.dataPath);
        DirectoryInfo unityProjParent = projectDir?.Parent;
        DirectoryInfo repoRoot = unityProjParent?.Parent;
        if (repoRoot != null)
            return Path.Combine(repoRoot.FullName, "Data", "experiment_results.csv");
#endif
        return Path.Combine(Application.persistentDataPath, "experiment_results.csv");
    }
}
