using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;

public class SceneSelectorTool : EditorWindow
{
    private Vector2 scrollPosition;
    private List<string> scenePaths = new List<string>();
    private string searchQuery = "";

    [MenuItem("Tools/Scene Selector")]
    public static void ShowWindow()
    {
        GetWindow<SceneSelectorTool>("Scene Selector");
    }

    private void OnEnable()
    {
        RefreshSceneList();
    }

    private void OnGUI()
    {
        GUILayout.Label("Project Scenes", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        searchQuery = EditorGUILayout.TextField("Search", searchQuery);
        if (GUILayout.Button("Refresh", GUILayout.Width(60)))
        {
            RefreshSceneList();
        }
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(10);

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        foreach (string path in scenePaths)
        {
            string sceneName = Path.GetFileNameWithoutExtension(path);

            if (!string.IsNullOrEmpty(searchQuery) && 
                !sceneName.ToLower().Contains(searchQuery.ToLower()))
            {
                continue;
            }

            if (GUILayout.Button(sceneName))
            {
                OpenScene(path);
            }
        }

        EditorGUILayout.EndScrollView();
    }

    private void RefreshSceneList()
    {
        scenePaths.Clear();
        string[] guids = AssetDatabase.FindAssets("t:Scene");
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            scenePaths.Add(path);
        }

        // Sort using Natural Sort Order
        scenePaths.Sort(NaturalSortCompare);
    }

    private void OpenScene(string path)
    {
        if (EditorApplication.isPlaying)
        {
            if (EditorUtility.DisplayDialog("Scene Selector", 
                "Cannot switch scenes while in Play Mode. Stop playing and open scene?", 
                "Yes", "Cancel"))
            {
                SessionState.SetString("SceneSelector_PendingScene", path);
                EditorApplication.playModeStateChanged += OpenPendingSceneAfterStop;
                EditorApplication.isPlaying = false;
            }
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(path);
        }
    }

    private static void OpenPendingSceneAfterStop(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged -= OpenPendingSceneAfterStop;
            
            string path = SessionState.GetString("SceneSelector_PendingScene", "");
            if (!string.IsNullOrEmpty(path))
            {
                SessionState.EraseString("SceneSelector_PendingScene");
                
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(path);
                }
            }
        }
    }

    // Natural Sort Algorithm to handle numbers correctly (e.g. Map2 before Map10)
    private static int NaturalSortCompare(string s1, string s2)
    {
        if (s1 == null || s2 == null) return 0;

        string name1 = Path.GetFileNameWithoutExtension(s1);
        string name2 = Path.GetFileNameWithoutExtension(s2);

        // Split into chunks of digits and non-digits
        var regex = new Regex("([0-9]+)|([^0-9]+)");
        var chunks1 = regex.Matches(name1).Cast<Match>().Select(m => m.Value).ToList();
        var chunks2 = regex.Matches(name2).Cast<Match>().Select(m => m.Value).ToList();

        int minCount = Mathf.Min(chunks1.Count, chunks2.Count);

        for (int i = 0; i < minCount; i++)
        {
            string chunk1 = chunks1[i];
            string chunk2 = chunks2[i];

            // If both chunks are numeric, compare them as numbers
            if (char.IsDigit(chunk1[0]) && char.IsDigit(chunk2[0]))
            {
                int num1 = int.Parse(chunk1);
                int num2 = int.Parse(chunk2);
                int result = num1.CompareTo(num2);
                if (result != 0) return result;
            }
            else
            {
                // Otherwise compare as strings (case-insensitive for better UX)
                int result = string.Compare(chunk1, chunk2, System.StringComparison.OrdinalIgnoreCase);
                if (result != 0) return result;
            }
        }

        // If one is a prefix of the other, the shorter one comes first
        return chunks1.Count.CompareTo(chunks2.Count);
    }
}
//written by aybars barut