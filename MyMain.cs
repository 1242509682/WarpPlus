using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using TShockAPI;

namespace Plugin;

public class PlayerData
{
    [JsonProperty("玩家名称", Order = 0)]
    public string Name { get; set; } = "";
    [JsonProperty("是否管理", Order = 1)]
    public bool IsAdmin { get; set; } = false;
    [JsonProperty("是否隐藏", Order = 2)]
    public bool Hide { get; set; } = false;
    [JsonProperty("最大次数", Order = 3)]
    public int MaxCount { get; set; } = 5;
    [JsonProperty("传送点表", Order = 4)]
    public List<Warp> Warps { get; set; } = new List<Warp>();

    [JsonIgnore] // 不保存到配置文件
    public List<Warp> LastWarpList { get; set; } = new List<Warp>();

    public PlayerData(string name = "", int count = 5, bool hide = false, List<Warp> warps = null)
    {
        this.Name = name ?? "";
        this.MaxCount = count;
        this.Hide = hide;
        this.Warps = warps ?? new List<Warp>();
    }
}

public class Warp
{
    [JsonProperty("所有者", Order = 0)]
    public string Owner { get; set; }
    [JsonProperty("地标名称", Order = 1)]
    public string Name { get; set; }
    [JsonProperty("是否私有", Order = 2)]
    public bool IsPrivate { get; set; }
    [JsonProperty("坐标", Order = 3)]
    public Point Position { get; set; }

    public Warp(string owner, string name, bool isPrivate, Point position)
    {
        Name = name;
        Owner = owner;
        Position = position;
        IsPrivate = isPrivate;
    }

    public Warp()
    {
        Position = Point.Zero;
        Name = "";
        Owner = "";
        IsPrivate = false;
    }
}
