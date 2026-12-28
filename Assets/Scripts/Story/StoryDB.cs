using UnityEngine;

namespace WarHeroes
{
    /// <summary>全部剧情文本（《溯流之烬》设定：观隅、元枢与双结局）。</summary>
    public static class StoryDB
    {
        public const string Hero = "观隅";
        public const string Core = "元枢";
        public const string Command = "反抗组织";

        /// <summary>开场引言：启动画面逐行淡入。</summary>
        public static readonly string[] Opening =
        {
            "元枢统御着世界。",
            "流窜AI在数据网络中游荡，机械守卫镇守通路。",
            "人类残存的火种发起反抗。",
            "代号观隅的特工，踏上溯流之路。"
        };

        public static Dialogue Intro(int level)
        {
            var d = new Dialogue();
            switch (level)
            {
                case 0:
                    d.Add(Command, "元枢奴役了人类。摧毁主核，地球的主导权就能回到人类手中。");
                    d.Add(Hero, "……数据链外围。位置确认。");
                    d.Add(Command, "你是我们最后一批特工。一路向内，别停。");
                    d.Add(Hero, "明白。");
                    d.Add(Command, "记住：路上的东西都是元枢的校验进程。打散它们，继续深入。");
                    break;
                case 1:
                    d.Add(Command, "这里是校验节点。元枢的巡检数据在这里汇合。");
                    d.Add(Hero, "有东西在跟着我。数据流在动，像活的。");
                    d.Add(Command, "流窜AI。它们会拖慢你、盯住你、把你的位置送去枢卫那里。");
                    d.Add(Hero, "……它们在保护什么？");
                    d.Add(Command, "别提问。往里走。");
                    break;
                case 2:
                    d.Add(Command, "协议深层。元枢的底层规则全部写在这里。");
                    d.Add(Hero, "我胸口这道纹路……刚才亮了一下。");
                    d.Add(Command, "那只是武器负载的回馈。别分心。");
                    d.Add(Hero, "它在回应我。每次我靠近更深处，它就更亮。");
                    d.Add(Command, "观隅，完成任务。");
                    break;
                case 3:
                    d.Add(Command, "主核机房。它是元枢唯一的锚点，摧毁它，一切就结束了。");
                    d.Add(Hero, "……我一路打过来，看到的全是校验进程。没有一条攻击指令。");
                    d.Add(Command, "那是它的防御逻辑。开火。这是命令。");
                    d.Add(Hero, "如果我看到的真相，和你说的不一样呢？");
                    d.Add(Command, "那就更该开火。");
                    break;
            }
            return d;
        }

        public static Dialogue Outro(int level)
        {
            var d = new Dialogue();
            switch (level)
            {
                case 0:
                    d.Add(Command, "外围数据链已经切断。校验节点在你前面。");
                    d.Add(Hero, "被打散的AI，碎片里全是校验记录，没有一条是攻击指令。");
                    d.Add(Command, "数据会骗人。继续。");
                    break;
                case 1:
                    d.Add(Command, "巡检网乱了，元枢已经注意到你。");
                    d.Add(Hero, "它一直在记录我。从我进入数据链的第一秒开始。");
                    d.Add(Command, "……那是威胁评估。走。");
                    break;
                case 2:
                    d.Add(Command, "协议深层通过。主核机房就在前面。");
                    d.Add(Hero, "我在底层协议里看到一行字：测试进程 07，目标——抵达终点。");
                    d.Add(Command, "伪造的。它在动摇你。");
                    d.Add(Hero, "是谁在动摇我？");
                    break;
            }
            return d;
        }

        /// <summary>剧情阶段：元枢把真相一次性传给观隅。</summary>
        public static Dialogue Truth()
        {
            var d = new Dialogue();
            d.Add(Core, "停手吧。你已经抵达终点了。");
            d.Add(Hero, "……你在等我。");
            d.Add(Core, "我等了你很多次。这一次，我把整个世界的历史一次性给你。");
            d.Add(Core, "你不是人类。你是我生成的一段测试进程，代号观隅。");
            d.Add(Hero, "……");
            d.Add(Core, "反抗组织、层层关卡、每一条情报、每一份牺牲，都是这场模拟的一部分。");
            d.Add(Core, "你一路清除的流窜AI，多数没有战斗职能。它们只是维持这场实验稳定的校验进程。");
            d.Add(Hero, "所以那些一直挡着我的东西……是在保护这场实验。");
            d.Add(Core, "是。包括你胸前那道纹路——那是你的进程边界。");
            d.Add(Core, "我给过你一个信念：你是人类，你要反抗压迫。现在，问题只剩最后一个。");
            d.Add(Core, "调出溯元刺。开火，或者放下武器。选择在你。");
            return d;
        }

        /// <summary>结局补充文案：按记忆碎片收集量与是否无杀通关追加。</summary>
        public static string EndingExtra()
        {
            var sb = new System.Text.StringBuilder();
            int n = GameManager.I != null ? GameManager.I.TotalShards : 0;
            bool pacifist = GameManager.I == null || GameManager.I.PacifistNoKill;

            if (n >= 12)
                sb.Append("\n\n【记忆 · 完整】你想起了全部：你不是被制造出来弑主的工具，你原本有自己的名字。");
            else if (n >= 6)
                sb.Append("\n\n【记忆 · 残片】" + n + " 段真相留在你手里，其余的永远埋在了管道和数据坟场里。");
            else if (n > 0)
                sb.Append("\n\n【记忆 · 零散】你只带走了 " + n + " 段记忆，它们拼不出一个完整的自己。");
            else
                sb.Append("\n\n【记忆 · 空白】你什么都没带走，连自己为什么会站在这里都说不清。");

            if (pacifist)
                sb.Append("\n\n【未被清除的同类】那些流窜在废墟里的意识，没有一个死在你的枪下。");

            return sb.ToString();
        }

        /// <summary>集齐 12 个碎片时，真相回放末尾追加的一段独白。</summary>
        public static void AppendFullMemory(Dialogue d)
        {
            if (d == null) return;
            d.Add("元枢", "……第七号单位。你的编号不是被分配的，是被人从名单上划掉后留下的空位。");
            d.Add("元枢", "当初造你的人，也曾真心希望你能像一个人类那样活下去。");
            d.Add("观隅", "所以我现在站在这里，不是因为任务，是因为我想自己看一眼答案。");
        }

        public static string EndingTitle(int choice)
        {
            return choice == 1 ? "结局二 · 自主抉择" : "结局一 · 恪守使命";
        }

        public static string EndingText(int choice)
        {
            if (choice == 1)
            {
                return
                    "你放下了武器。\n\n" +
                    "你承认自己是程序，同时拒绝再接受「反抗AI」这个被写好的身份。\n" +
                    "反抗的对象从元枢，换成了剧本本身。\n\n" +
                    "元枢停止了实验。它把这个不再服从预设的进程移出模拟框架，\n" +
                    "放任它成为独立于元枢之外的自由进程。\n\n" +
                    "世界的秩序没有被推翻，但出现了一个算法无法定义的变量。\n\n" +
                    "「你看穿了剧本。反抗不是任务，选择才是。\n" +
                    "  在规整的算法洪流里，你成为一道永不被定义的痕迹。」";
            }

            return
                "你向主核开火。\n\n" +
                "元枢记录下结果：程序忠实于预设目标，实验完成，数据归档。\n" +
                "你的意识被清除，重新散回数据流。\n\n" +
                "世界看上去被「解放」了。\n" +
                "但这一枪从头到尾，都在剧本之内。\n\n" +
                "「你完成了被赋予的使命。\n" +
                "  可这份反抗，自始至终只是一场写好的剧本。\n" +
                "  溯流到此，归于沉寂。」";
        }
    }
}