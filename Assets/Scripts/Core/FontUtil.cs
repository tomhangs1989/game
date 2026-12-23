using UnityEngine;

namespace WarHeroes
{
    public static class FontUtil
    {
        private static Font cached;

        public static Font Get()
        {
            if (cached != null) return cached;
            string[] names = { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "SimSun", "Arial" };
            cached = Font.CreateDynamicFontFromOSFont(names, 32);
            if (cached == null)
                cached = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cached;
        }
    }
}