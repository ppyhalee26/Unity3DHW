using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CourseGame.Editor
{
    public static class CourseDecember7Builder
    {
        public const string OrbitPath = CourseBuilder.Root + "/Rewards/OrbitAbility.asset";
        [MenuItem("Course Game/Apply December 7 abilities and weights")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            CourseBuilder.Open();
            var session = UnityEngine.Object.FindAnyObjectByType<CourseSession>();
            bool installed = session.player.GetComponent<PlayerAbilities>();
            if (!installed) session.player.gameObject.AddComponent<PlayerAbilities>();
            var controller = session.rewards;
            var orbit = AssetDatabase.LoadAssetAtPath<OrbitAbilityData>(OrbitPath);
            if (!orbit)
            {
                orbit = ScriptableObject.CreateInstance<OrbitAbilityData>();
                AssetDatabase.CreateAsset(orbit, OrbitPath);
                Set(orbit, "title", "環繞彈幕"); Set(orbit, "weight", 1);
                Set(orbit, "icon", CreateIcon());
            }
            var so = new SerializedObject(controller); var rewards = so.FindProperty("rewards");
            bool contains = false;
            for (int i = 0; i < rewards.arraySize; i++)
            {
                var reward = rewards.GetArrayElementAtIndex(i).objectReferenceValue as UpgradeReward;
                if (reward == orbit) contains = true;
                // One-time migration. Reapplying does not overwrite custom weights.
                if (reward && !installed) Set(reward, "weight", 10);
            }
            if (!contains) { rewards.arraySize++; rewards.GetArrayElementAtIndex(rewards.arraySize - 1).objectReferenceValue = orbit; }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller); EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
            if (!EditorSceneManager.SaveScene(session.gameObject.scene)) throw new IOException("Scene save failed.");
            AssetDatabase.SaveAssets();
        }
        public static void Demo()
        {
            var s = CourseSession.Instance;
            if (!s || s.State != CourseSession.Phase.Welcome) throw new InvalidOperationException("Restart to welcome before the ability demo.");
            s.VerificationRun = true; s.StartRun();
            var pool = s.rewards.RewardPool.ToList();
            var demo = pool.Where(r => r is OrbitAbilityData || r is StatUpgradeReward stat && (stat.Stat == UpgradeStat.MaxHealth || stat.Stat == UpgradeStat.Damage)).ToList();
            var field = typeof(LevelUpRewardController).GetField("rewards", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(s.rewards, demo); s.player.AddExperience(5); field.SetValue(s.rewards, pool);
        }
        static Sprite CreateIcon()
        {
            string path = CourseBuilder.Root + "/Rewards/Icons/OrbitAbility.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    var color = radius > 20 && radius < 25 ? new Color(.65f, .73f, 1) : new Color(.08f, .1f, .18f);
                    if (Vector2.Distance(new Vector2(x, y), new Vector2(50, 43)) < 7 || radius < 5) color = new Color(.98f, .46f, .24f);
                    texture.SetPixel(x, y, color);
                }
                texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single; importer.mipmapEnabled = false; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static void Set(UnityEngine.Object target, string field, object value)
        {
            var so = new SerializedObject(target); var property = so.FindProperty(field);
            if (value is UnityEngine.Object obj) property.objectReferenceValue = obj;
            else if (value is int number) property.intValue = number;
            else if (value is string text) property.stringValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
