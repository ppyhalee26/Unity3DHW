using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CourseGame.Editor
{
    public static class CourseNovember30Builder
    {
        const string Root = CourseBuilder.Root + "/Rewards";
        [MenuItem("Course Game/Apply November 30 expandable rewards")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            CourseBuilder.ApplyNovember23();
            Directory.CreateDirectory(Root + "/Icons"); AssetDatabase.Refresh();
            var session = UnityEngine.Object.FindAnyObjectByType<CourseSession>();
            var slots = session.player.GetComponentInChildren<WeaponSlotController>();
            var prefabPath = CourseBuilder.Root + "/Prefabs/WeaponSlotReward.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab) prefab = PrefabUtility.SaveAsPrefabAsset(session.weapons[0].gameObject, prefabPath);
            Set(slots, "slotPrefab", prefab.GetComponent<WeaponSlot>()); Set(slots, "maxSlots", 8);
            Set(session.player.GetComponent<PlayerUpgradeStats>(), "weaponSlots", slots);
            string[] names = { "MaxHealth", "Heal", "Damage", "MoveSpeed", "AttackSpeed", "AttackRange", "ProjectileSpeed", "ProjectileLifetime", "WeaponSlot" };
            string[] titles = { "生命強化", "立即回血", "傷害強化", "移動強化", "攻速強化", "射程強化", "彈速強化", "子彈存活時間", "武器槽位" };
            float[] deltas = { 20, 30, 2, .5f, 10, 1, 20, 20 };
            string[] patterns = {
                "00000000/01100110/11111111/11111111/01111110/00111100/00011000/00000000",
                "00011000/00011000/00011000/11111111/11111111/00011000/00011000/00011000",
                "00011000/00111100/00111100/00111100/00111100/00111100/01111110/01111110",
                "00100100/00010010/11111111/00010010/00100100/00000000/01111100/11111110",
                "00011100/00111000/01110000/11111110/00011100/00111000/01110000/00100000",
                "00011000/00111100/01011010/11111111/11111111/01011010/00111100/00011000",
                "00000100/11000010/00111111/11000010/00000100/00000000/11111000/00111100",
                "00111100/01000010/10010001/10010001/10011101/10000001/01000010/00111100",
                "11000011/11000011/00011000/00111100/00111100/00011000/11000011/11000011"
            };
            var rewards = new UpgradeReward[9];
            for (int i = 0; i < 9; i++)
            {
                string path = Root + "/" + names[i] + ".asset";
                var reward = AssetDatabase.LoadAssetAtPath<UpgradeReward>(path);
                bool created = !reward;
                if (created)
                {
                    reward = i == 8 ? (UpgradeReward)ScriptableObject.CreateInstance<WeaponSlotUpgradeReward>() : ScriptableObject.CreateInstance<StatUpgradeReward>();
                    AssetDatabase.CreateAsset(reward, path);
                    Set(reward, "title", titles[i]);
                    if (i < 8) { Set(reward, "stat", i); Set(reward, "delta", deltas[i]); }
                }
                if (!reward.Icon) Set(reward, "icon", Icon(names[i], patterns[i], i));
                rewards[i] = reward;
            }
            var controller = session.rewards;
            var cardRoot = controller.Panel.transform.Find("UpgradeCard");
            cardRoot.Find("Title").GetComponent<Text>().text = "升級強化 · 隨機三選一";
            string[] buttons = { "Button_Health", "Button_Damage", "Button_MoveSpeed" };
            var cards = new UpgradeRewardCard[3];
            for (int i = 0; i < 3; i++)
            {
                var button = cardRoot.Find(buttons[i]);
                var label = button.Find("Text_Effort") ?? button.Find("Label");
                label.name = "Text_Effort";
                var lr = (RectTransform)label; lr.anchoredPosition = new Vector2(94, -5); lr.sizeDelta = new Vector2(485, 68);
                label.GetComponent<Text>().alignment = TextAnchor.MiddleLeft;
                var icon = button.Find("Img_Icon");
                if (!icon)
                {
                    var go = new GameObject("Img_Icon", typeof(RectTransform), typeof(Image));
                    go.transform.SetParent(button, false); icon = go.transform;
                }
                var rect = (RectTransform)icon; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(14, -11); rect.sizeDelta = new Vector2(56, 56);
                icon.GetComponent<Image>().raycastTarget = false;
                var card = button.GetComponent<UpgradeRewardCard>(); if (!card) card = button.gameObject.AddComponent<UpgradeRewardCard>();
                Set(card, "iconImage", icon.GetComponent<Image>()); Set(card, "effortText", label.GetComponent<Text>());
                card.Bind(rewards[i]); button.gameObject.SetActive(true); cards[i] = card;
            }
            var so = new SerializedObject(controller);
            Array(so.FindProperty("choiceCards"), cards); Array(so.FindProperty("rewards"), rewards.Concat(controller.RewardPool.Where(r => r && !rewards.Contains(r))).ToArray()); so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller); EditorUtility.SetDirty(slots);
            EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
            if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new IOException("Scene save failed.");
            AssetDatabase.SaveAssets();
        }
        static Sprite Icon(string name, string pattern, int index)
        {
            string path = Root + "/Icons/" + name + ".png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                var rows = pattern.Split('/');
                var ink = index == 1 || index == 8 ? new Color(.98f, .46f, .24f) : new Color(.65f, .73f, 1);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                    texture.SetPixel(x, y, rows[7 - y / 8][x / 8] == '1' ? ink : new Color(.08f, .1f, .18f, 1));
                texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single; importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static void Array(SerializedProperty p, UnityEngine.Object[] values)
        { p.arraySize = values.Length; for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; }
        static void Set(UnityEngine.Object target, string field, object value)
        {
            var so = new SerializedObject(target); var p = so.FindProperty(field);
            if (value is UnityEngine.Object obj) p.objectReferenceValue = obj;
            else if (value is int n) p.intValue = n;
            else if (value is float f) p.floatValue = f;
            else if (value is string text) p.stringValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
