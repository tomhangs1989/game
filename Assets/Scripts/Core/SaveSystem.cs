using System.IO;
using UnityEngine;

namespace WarHeroes
{
    [System.Serializable]
    public class SaveData
    {
        public bool hasGame;
        public int level;
        public int checkpoint;
        public int score;
        public int bestScore;
        public float volume = 0.8f;
        public bool screenShake = true;
        public int ending = -1;
        public int unlockedMask = 1;
    }

    public static class SaveSystem
    {
        public static SaveData Data = new SaveData();

        private static string FilePath
        {
            get { return Path.Combine(Application.persistentDataPath, "warheroes_save.json"); }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    var data = JsonUtility.FromJson<SaveData>(json);
                    if (data != null) Data = data;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SaveSystem] 读取存档失败: " + e.Message);
                Data = new SaveData();
            }
            Sfx.Master = Mathf.Clamp01(Data.volume);
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SaveSystem] 写入存档失败: " + e.Message);
            }
        }

        public static void ClearProgress()
        {
            Data.hasGame = false;
            Data.level = 0;
            Data.checkpoint = 0;
            Data.score = 0;
            Data.ending = -1;
            Save();
        }

        public static void ResetAll()
        {
            Data = new SaveData();
            Save();
        }
    }
}