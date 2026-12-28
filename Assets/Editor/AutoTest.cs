using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class AutoTest
{
    static double next;

    static AutoTest()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) =>
        {
            if (t == LogType.Log) return;
            Directory.CreateDirectory("Test");
            File.AppendAllText("Test/editor.log", t + ": " + m + "\n" + (t == LogType.Exception || t == LogType.Error ? s + "\n" : ""));
        };
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 1;
        if (Eat("Test/yenile")) { AssetDatabase.Refresh(); return; }
        if (Eat("Test/kur")) { Setup.Build(); return; }
        if (Eat("Test/dur")) { EditorApplication.isPlaying = false; return; }
        if (EditorApplication.isPlaying || EditorApplication.isCompiling || !File.Exists("Test/basla") && !File.Exists("Test/gosteri")) return;
        EditorSceneManager.OpenScene("Assets/Scenes/HarlowCreek.unity");
        EditorApplication.isPlaying = true;
    }

    static bool Eat(string p)
    {
        if (!File.Exists(p)) return false;
        File.Delete(p);
        return true;
    }
}
