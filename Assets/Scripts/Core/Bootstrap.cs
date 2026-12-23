using UnityEngine;

namespace WarHeroes
{
    /// <summary>场景入口：由编辑器生成的场景中唯一的物体。</summary>
    public class Bootstrap : MonoBehaviour
    {
        void Awake()
        {
            if (GameManager.I == null)
            {
                var go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
            }

            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autotest")
                {
                    AutoTest.Enabled = true;
                    gameObject.AddComponent<AutoTest>();
                    break;
                }
            }
        }
    }
}