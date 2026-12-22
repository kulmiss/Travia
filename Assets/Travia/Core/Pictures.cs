using System.Collections.Generic;

namespace Travia.Core
{
    /// <summary>The pictures that questions can show. Flags are drawn by the game; the rest are 3D models.</summary>
    public static class Pictures
    {
        /// <summary>Name in suaalo.txt, model, and size on the stage.</summary>
        public static readonly Dictionary<string, (string model, float size)> Models = new Dictionary<string, (string, float)> {
            ["aqal"] = ("aqal", 1.75f), ["laydh-badeed"] = ("light", .82f), ["doon"] = ("dhow", 1f), ["masjid"] = ("mosque", 1.05f), ["geed-timireed"] = ("palm", 1.35f), ["qansax"] = ("acacia", 1.6f), ["ido"] = ("sheep", 2.7f), ["baabuur"] = ("car", 2.6f), ["alaalaxay"] = ("shell", 11f), ["daruur"] = ("cloud2", 1.35f) };

        /// <summary>
        /// Flags as simple shapes on a field 30 wide and 20 high, painted in order:
        /// r x y w h = box, c x y r = disc, s x y r = five-pointed star, t = triangle at the pole with its point at x, m x y r cut = crescent.
        /// </summary>
        public static readonly Dictionary<string, string> Flags = new Dictionary<string, string> {
            ["calan-soomaaliya"] = "r 0 0 30 20 4189dd|s 15 10.4 5.2 ffffff", ["calan-jabuuti"] = "r 0 0 30 10 6ab2e7|r 0 10 30 10 12ad2b|t 17.3 ffffff|s 5.8 10.2 2.7 d7141a",
            ["calan-jabaan"] = "r 0 0 30 20 ffffff|c 15 10 6 bc002d", ["calan-faransiis"] = "r 0 0 10 20 0055a4|r 10 0 10 20 ffffff|r 20 0 10 20 ef4135", ["calan-talyaani"] = "r 0 0 10 20 009246|r 10 0 10 20 ffffff|r 20 0 10 20 ce2b37",
            ["calan-jarmal"] = "r 0 0 30 6.67 1a1a1a|r 0 6.67 30 6.67 dd0000|r 0 13.33 30 6.67 ffce00", ["calan-turki"] = "r 0 0 30 20 e30a17|c 11 10 5 ffffff|c 12.3 10 4 e30a17|s 17.4 10 2.5 ffffff",
            ["calan-yaman"] = "r 0 0 30 6.67 ce1126|r 0 6.67 30 6.67 ffffff|r 0 13.33 30 6.67 1a1a1a", ["calan-imaaraadka"] = "r 0 0 30 6.67 00732f|r 0 6.67 30 6.67 ffffff|r 0 13.33 30 6.67 1a1a1a|r 0 0 7.5 20 ff0000",
            ["calan-falastiin"] = "r 0 0 30 6.67 1a1a1a|r 0 6.67 30 6.67 ffffff|r 0 13.33 30 6.67 009736|t 10 ee2a35", ["calan-suudaan"] = "r 0 0 30 6.67 d21034|r 0 6.67 30 6.67 ffffff|r 0 13.33 30 6.67 1a1a1a|t 10 007229",
            ["calan-nayjeeriya"] = "r 0 0 10 20 008751|r 10 0 10 20 ffffff|r 20 0 10 20 008751", ["calan-ruushka"] = "r 0 0 30 6.67 ffffff|r 0 6.67 30 6.67 0039a6|r 0 13.33 30 6.67 d52b1e", ["calan-iswiidhan"] = "r 0 0 30 20 006aa7|r 9 0 4 20 fecc00|r 0 8 30 4 fecc00",
            ["calan-iswiserlaan"] = "r 0 0 30 20 da291c|r 12.8 4 4.4 12 ffffff|r 9 7.8 12 4.4 ffffff", ["calan-shiinaha"] = "r 0 0 30 20 ee1c25|s 5 5 3 ffff00|s 10 2 1 ffff00|s 12 4 1 ffff00|s 12 7 1 ffff00|s 10 9 1 ffff00",
            ["calan-bangladesh"] = "r 0 0 30 20 006a4e|c 13.5 10 6 f42a41", ["calan-indooneesiya"] = "r 0 0 30 10 ce1126|r 0 10 30 10 ffffff", ["calan-yukrayn"] = "r 0 0 30 10 0057b7|r 0 10 30 10 ffd700", ["calan-gana"] = "r 0 0 30 6.67 ce1126|r 0 6.67 30 6.67 fcd116|r 0 13.33 30 6.67 006b3f|s 15 10.2 3.3 1a1a1a" };

        public static HashSet<string> Names() { var h = new HashSet<string>(Models.Keys); h.UnionWith(Flags.Keys); return h; }
    }
}
