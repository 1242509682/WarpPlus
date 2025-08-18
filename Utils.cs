using System.Text;
using TShockAPI;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace Plugin;

internal class Utils
{
    #region 渐变着色方法 + 物品图标解析
    public static string TextGradient(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        // 先移除所有 [i:xxx] 图标标签（可选：替换成空或文字）
        var cleaned = System.Text.RegularExpressions.Regex.Replace(text, @"$i(:\d+|/\d+|\[\d+\])?$", "");

        // 如果移除后为空，直接返回
        if (string.IsNullOrWhiteSpace(cleaned))
            return cleaned;

        var name = new StringBuilder();
        int length = cleaned.Length;

        for (int i = 0; i < length; i++)
        {
            char c = cleaned[i];

            var start = new Color(166, 213, 234);
            var endColor = new Color(245, 247, 175);
            float ratio = (float)i / Math.Max(length - 1, 1);
            var color = Color.Lerp(start, endColor, ratio);

            name.Append($"[c/{color.Hex3()}:{c}]");
        }

        return name.ToString();
    }
    #endregion
}
