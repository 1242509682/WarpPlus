using Newtonsoft.Json;
using TShockAPI;

namespace Plugin;

internal class Configuration
{
    #region 实例变量
    [JsonProperty("插件开关", Order = 0)]
    public bool Enabled { get; set; } = true;
    [JsonProperty("普通玩家创建地标次数", Order = 1)]
    public int Count { get; set; } = 5;
    [JsonProperty("每页行数", Order = 2)]
    public int PageLimit { get; set; } = 10;
    [JsonProperty("玩家数据表", Order = 3)]
    public List<PlayerData> MyData { get; set; } = new List<PlayerData>(); // 玩家数据表
    #endregion

    #region 预设参数方法
    public void SetDefault()
    {
    }
    #endregion

    #region 读取与创建配置文件方法
    public static readonly string FilePath = Path.Combine(TShock.SavePath, "地标传送加强版.json");
    public void Write()
    {
        var json = JsonConvert.SerializeObject(this, Formatting.Indented); 
        File.WriteAllText(FilePath, json);
    }

    public static Configuration Read()
    {
        if (!File.Exists(FilePath))
        {
            var NewConfig = new Configuration();
            NewConfig.SetDefault();
            new Configuration().Write();
            return NewConfig;
        }
        else
        {
            var jsonContent = File.ReadAllText(FilePath);
            return JsonConvert.DeserializeObject<Configuration>(jsonContent)!;
        }
    }
    #endregion
}