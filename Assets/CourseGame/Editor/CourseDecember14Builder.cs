using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CourseGame.Editor
{
    public static class CourseDecember14Builder
    {
        public const string TitlePath = CourseBuilder.Root + "/Title.unity";
        const string Prefabs = CourseBuilder.Root + "/Prefabs/";
        [MenuItem("Course Game/Apply December 14 feedback and game flow")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            string fontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
            if (!AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath))
            {
                string package = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories).First();
                AssetDatabase.ImportPackage(package, false);
                AssetDatabase.Refresh();
            }
            CourseBuilder.Open();
            DamageNumber number = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "DamageNumber.prefab")?.GetComponent<DamageNumber>();
            if (!number)
            {
                var go = new GameObject("DamageNumber");
                var label = go.AddComponent<TextMeshPro>(); label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
                label.fontSize = 5; label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(1, .7f, .4f); label.text = "15";
                label.rectTransform.sizeDelta = new Vector2(3, 1); label.GetComponent<Renderer>().sortingOrder = 20;
                var value = go.AddComponent<DamageNumber>(); Set(value, "label", label);
                number = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "DamageNumber.prefab").GetComponent<DamageNumber>();
                UnityEngine.Object.DestroyImmediate(go);
            }
            // ImportPackage may finish after the first prefab was authored. Persist
            // the actual bundled font so runtime fallback/import windows are unnecessary.
            var numberContents = PrefabUtility.LoadPrefabContents(Prefabs + "DamageNumber.prefab");
            try
            {
                numberContents.GetComponent<TMP_Text>().font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
                PrefabUtility.SaveAsPrefabAsset(numberContents, Prefabs + "DamageNumber.prefab");
            }
            finally { PrefabUtility.UnloadPrefabContents(numberContents); }
            foreach (string name in new[] { "Enemy_v01", "EnemyFemale_v01" })
            {
                string path = Prefabs + name + ".prefab";
                var enemy = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var renderer = enemy.GetComponentsInChildren<SkinnedMeshRenderer>().First();
                    var death = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + "_Death.prefab")?.GetComponent<DeathVisual>();
                    if (!death)
                    {
                        var visual = UnityEngine.Object.Instantiate(enemy.transform.Find("VisualRoot").gameObject);
                        visual.name = name + "_Death"; visual.transform.position = Vector3.zero;
                        foreach (var animator in visual.GetComponentsInChildren<Animator>()) animator.enabled = false;
                        foreach (var c in visual.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
                        foreach (var body in visual.GetComponentsInChildren<Rigidbody>()) UnityEngine.Object.DestroyImmediate(body);
                        var target = visual.GetComponentsInChildren<SkinnedMeshRenderer>().First();
                        string materialPath = CourseBuilder.Root + "/Materials/" + name + "_Death.mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                        if (!material)
                        {
                            material = new Material(target.sharedMaterial); material.name = name + "_Death";
                            material.SetFloat("_Surface", 1); material.SetFloat("_Blend", 0);
                            material.SetFloat("_SrcBlend", 5); material.SetFloat("_DstBlend", 10); material.SetFloat("_ZWrite", 0);
                            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.SetOverrideTag("RenderType", "Transparent"); material.renderQueue = 3000;
                            AssetDatabase.CreateAsset(material, materialPath);
                        }
                        target.sharedMaterial = material;
                        var effect = visual.AddComponent<DeathVisual>(); Set(effect, "targetRenderer", target);
                        death = PrefabUtility.SaveAsPrefabAsset(visual, Prefabs + name + "_Death.prefab").GetComponent<DeathVisual>();
                        UnityEngine.Object.DestroyImmediate(visual);
                    }
                    var feedback = enemy.GetComponent<EnemyHitFeedback>(); if (!feedback) feedback = enemy.AddComponent<EnemyHitFeedback>();
                    Set(feedback, "targetRenderer", renderer); Set(feedback, "damageNumberPrefab", number); Set(feedback, "deathVisualPrefab", death);
                    PrefabUtility.SaveAsPrefabAsset(enemy, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(enemy); }
            }
            var session = UnityEngine.Object.FindAnyObjectByType<CourseSession>();
            var flow = UnityEngine.Object.FindAnyObjectByType<GameFlowController>();
            if (!flow) flow = new GameObject("GameFlow").AddComponent<GameFlowController>();
            var canvas = GameObject.Find("GameFlowCanvas");
            if (!canvas) canvas = Canvas("GameFlowCanvas", 30);
            var pause = canvas.transform.Find("PausePanel");
            if (!pause)
            {
                pause = Panel("PausePanel", canvas.transform, Vector2.zero, new Vector2(1440, 900));
                var card = Panel("PauseCard", pause, new Vector2(385, 170), new Vector2(670, 560));
                Text("Heading", card, new Vector2(35, 45), new Vector2(600, 65), "演練暫停", 38);
                Text("Hint", card, new Vector2(35, 120), new Vector2(600, 50), "戰鬥與計時已停止", 21);
                UnityEventTools.AddPersistentListener(Button("Resume", card, new Vector2(85, 220), "繼續演練").onClick, flow.Resume);
                UnityEventTools.AddPersistentListener(Button("Restart", card, new Vector2(85, 315), "重新開始").onClick, flow.Restart);
                UnityEventTools.AddPersistentListener(Button("ReturnTitle", card, new Vector2(85, 410), "返回標題").onClick, flow.ReturnToTitle);
            }
            var result = canvas.transform.Find("ResultPanel");
            if (!result)
            {
                result = Panel("ResultPanel", canvas.transform, Vector2.zero, new Vector2(1440, 900));
                var card = Panel("ResultCard", result, new Vector2(385, 170), new Vector2(670, 560));
                Text("ResultText", card, new Vector2(35, 35), new Vector2(600, 270), "演練結果", 28);
                UnityEventTools.AddPersistentListener(Button("Restart", card, new Vector2(85, 325), "再次挑戰").onClick, flow.Restart);
                UnityEventTools.AddPersistentListener(Button("ReturnTitle", card, new Vector2(85, 420), "返回標題").onClick, flow.ReturnToTitle);
            }
            Set(flow, "gameManager", UnityEngine.Object.FindAnyObjectByType<GameManager>()); Set(flow, "session", session);
            Set(flow, "pausePanel", pause.gameObject); Set(flow, "resultPanel", result.gameObject);
            Set(flow, "levelUpPanel", session.rewards.Panel); Set(flow, "resultText", result.Find("ResultCard/ResultText").GetComponent<Text>());
            session.flow = flow; pause.gameObject.SetActive(false); result.gameObject.SetActive(false);
            EditorUtility.SetDirty(session); EditorSceneManager.MarkSceneDirty(session.gameObject.scene); EditorSceneManager.SaveScene(session.gameObject.scene);

            var gameScene = SceneManager.GetActiveScene();
            if (!File.Exists(TitlePath))
            {
                var title = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(title);
                var camera = new GameObject("Main Camera", typeof(Camera)); camera.tag = "MainCamera";
                camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor; camera.GetComponent<Camera>().backgroundColor = new Color(.025f, .03f, .065f);
                var root = Canvas("TitleCanvas", 0);
                Panel("Background", root.transform, Vector2.zero, new Vector2(1440, 900));
                var accent = Panel("Accent", root.transform, new Vector2(470, 225), new Vector2(500, 5)); accent.GetComponent<Image>().color = new Color(.98f, .46f, .24f);
                Text("EnglishTitle", root.transform, new Vector2(300, 265), new Vector2(840, 55), "L A S T   S I G N A L", 30);
                Text("Title", root.transform, new Vector2(300, 335), new Vector2(840, 100), "最後訊號", 62);
                Text("Description", root.transform, new Vector2(300, 470), new Vector2(840, 70), "在無限基地中生存三分鐘，等待撤離訊號。", 25);
                var menu = new GameObject("TitleMenu").AddComponent<TitleMenu>();
                UnityEventTools.AddPersistentListener(Button("StartGame", root.transform, new Vector2(470, 590), "開始遊戲").onClick, menu.StartGame);
                Text("Controls", root.transform, new Vector2(300, 710), new Vector2(840, 60), "WASD 移動  ·  自動射擊  ·  ESC 暫停", 20);
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                EditorSceneManager.SaveScene(title, TitlePath); EditorSceneManager.CloseScene(title, true); SceneManager.SetActiveScene(gameScene);
            }
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != TitlePath && s.path != CourseBuilder.ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(CourseBuilder.ScenePath, true)); scenes.Insert(0, new EditorBuildSettingsScene(TitlePath, true));
            EditorBuildSettings.scenes = scenes.ToArray(); AssetDatabase.SaveAssets();
        }
        static GameObject Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; go.GetComponent<Canvas>().sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = .5f;
            return go;
        }
        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(position.x, -position.y); rect.sizeDelta = size; return rect;
        }
        static RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size)
        { var rect = Rect(name, parent, pos, size); var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.035f, .045f, .085f, .96f); return rect; }
        static Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, int fontSize)
        {
            var text = Rect(name, parent, pos, size).gameObject.AddComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize; text.color = new Color(.86f, .89f, 1); text.alignment = TextAnchor.MiddleCenter; text.text = value; text.raycastTarget = false; return text;
        }
        static Button Button(string name, Transform parent, Vector2 pos, string label)
        {
            var rect = Rect(name, parent, pos, new Vector2(500, 72)); var image = rect.gameObject.AddComponent<Image>(); image.color = new Color(.18f, .24f, .45f);
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var colors = button.colors; colors.highlightedColor = new Color(.7f, .77f, 1); colors.pressedColor = new Color(1, .58f, .3f); button.colors = colors;
            Text("Label", rect, Vector2.zero, new Vector2(500, 72), label, 25); return button;
        }
        static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
        { var so = new SerializedObject(target); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
