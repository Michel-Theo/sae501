// Création de la scène de jeu et export WebGL (utilisable en ligne de commande : -executeMethod OrigamiSetup.BuildWebGL).
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OrigamiSetup {
  const string ScenePath = "Assets/Scenes/Course.unity";

  [MenuItem("Origami/Créer la scène de jeu")]
  public static void CreateScene() {
    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    var cam = new GameObject("Main Camera");
    cam.tag = "MainCamera";
    var c = cam.AddComponent<Camera>();
    c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.orthographic = true; c.cullingMask = 0;
    cam.AddComponent<AudioListener>();
    cam.AddComponent<Synth>();
    cam.AddComponent<Main>();
    // le prefab AnatidaeInterface doit être présent dans chaque scène (scores, retour au menu de la borne)
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Anatidae/Prefabs/AnatidaeInterface.prefab");
    if (prefab != null) PrefabUtility.InstantiatePrefab(prefab); else Debug.LogError("AnatidaeInterface.prefab introuvable");
    EditorSceneManager.SaveScene(scene, ScenePath);
    EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    ApplyPlayerSettings();
    AssetDatabase.SaveAssets();
    Debug.Log("Origami : scène créée");
  }

  static void ApplyPlayerSettings() {
    PlayerSettings.productName = "Course d'Origami";
    PlayerSettings.companyName = "Origami";
    PlayerSettings.runInBackground = true;
    PlayerSettings.defaultWebScreenWidth = 1280;
    PlayerSettings.defaultWebScreenHeight = 720;
    PlayerSettings.colorSpace = ColorSpace.Gamma;
    PlayerSettings.WebGL.template = "PROJECT:Origami";
    PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
    PlayerSettings.WebGL.decompressionFallback = true;
    PlayerSettings.WebGL.dataCaching = true;
    PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
  }

  static string Arg(string name, string def) {
    var a = System.Environment.GetCommandLineArgs();
    for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
    return def;
  }

  public static void BuildWebGL() {
    CreateScene();
    string outDir = Arg("-buildOutput", "Builds/" + Main.GAME_NAME);
    var opts = new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = outDir, target = BuildTarget.WebGL, options = BuildOptions.None };
    var r = BuildPipeline.BuildPlayer(opts);
    Debug.Log("Origami : build " + r.summary.result + " -> " + outDir + " (" + r.summary.totalSize / 1024 / 1024 + " Mo, " + r.summary.totalErrors + " erreurs)");
    if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
  }

  // vérification rapide de la compilation (ligne de commande)
  public static void Check() { CreateScene(); if (Application.isBatchMode) EditorApplication.Exit(0); }
}
