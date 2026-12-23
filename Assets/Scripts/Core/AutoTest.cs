using System.Collections;
using UnityEngine;

namespace WarHeroes
{
    /// <summary>命令行 -autotest 时依次加载全部关卡做冒烟测试，随后自动退出。</summary>
    public class AutoTest : MonoBehaviour
    {
        public static bool Enabled;

        void Start()
        {
            if (!Enabled)
            {
                Destroy(this);
                return;
            }
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(0.4f);
            var gm = GameManager.I;
            if (gm == null)
            {
                Debug.LogError("[AutoTest] GameManager 未创建");
                Application.Quit();
                yield break;
            }

            Debug.Log("[AutoTest] 开始新游戏");
            gm.StartNewGame();
            yield return new WaitForSecondsRealtime(0.6f);
            gm.Dialogue.SkipAll();
            yield return new WaitForSecondsRealtime(0.8f);
            LogPlayer(gm, "初始");

            for (int i = 0; i < Levels.Count; i++)
            {
                gm.LoadLevel(i);
                yield return new WaitForSecondsRealtime(0.3f);
                gm.Dialogue.SkipAll();
                yield return new WaitForSecondsRealtime(0.9f);
                var def = Levels.Get(i);
                int enemies = Object.FindObjectsOfType<EnemyBase>().Length;
                Debug.Log("[AutoTest] 关卡 " + i + " [" + def.name + "] 敌人=" + enemies +
                          " Boss=" + (BossArcZero.I != null ? "有" : "无"));
                LogPlayer(gm, "关卡" + i);

                if (def.boss)
                {
                    yield return new WaitForSecondsRealtime(2.5f);
                    LogPlayer(gm, "Boss战");
                    if (BossArcZero.I != null)
                        Debug.Log("[AutoTest] 元枢主核 阶段=" + BossArcZero.I.Phase +
                                  " 剧情阶段=" + BossArcZero.I.StoryPhase);
                    gm.ChooseEnding(0);
                    yield return new WaitForSecondsRealtime(0.4f);
                    Debug.Log("[AutoTest] 结局界面已显示");
                }
            }

            Debug.Log("[AutoTest] 完成");
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }

        private void LogPlayer(GameManager gm, string tag)
        {
            if (gm.Player == null)
            {
                Debug.Log("[AutoTest] " + tag + " 玩家=无");
                return;
            }
            Vector3 p = gm.Player.transform.position;
            Debug.Log("[AutoTest] " + tag + " 玩家位置=(" + p.x.ToString("0.0") + "," + p.y.ToString("0.00") +
                      ") 着地=" + gm.Player.Grounded + " HP=" + gm.Player.health.Current.ToString("0"));
        }
    }
}