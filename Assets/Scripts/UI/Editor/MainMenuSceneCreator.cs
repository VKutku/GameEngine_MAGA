using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public static class MainMenuSceneCreator
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    private const string GameplayPath = "Assets/Scenes/City_Playtest.unity";

    [MenuItem("Tools/Main Menu/Create Main Menu Scene & Update Build Settings")]
    public static void CreateMainMenuAndConfigureBuildSettings()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.06f, 0.09f, 1f);
        camObj.AddComponent<AudioListener>();

        GameObject menuObj = new GameObject("MainMenuController");
        menuObj.AddComponent<MainMenuUI>();

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(menuScene, MainMenuPath);

        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuPath, true)
        };

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayPath) != null)
            buildScenes.Add(new EditorBuildSettingsScene(GameplayPath, true));

        EditorBuildSettings.scenes = buildScenes.ToArray();
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = menuObj;
        Debug.Log("[MainMenu] Created Assets/Scenes/MainMenu.unity and updated Build Settings (0: MainMenu, 1: City_Playtest).");
    }
}
