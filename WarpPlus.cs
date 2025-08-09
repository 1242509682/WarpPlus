using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using Terraria.Net;
using Terraria.Chat;
using Microsoft.Xna.Framework;
using Terraria.GameContent.NetModules;
using On.OTAPI;
using TShockAPI.Hooks;
using System.Text;
using Terraria.Chat.Commands;
using System.Text.RegularExpressions;

namespace Plugin;

[ApiVersion(2, 1)]
public class WarpPlus : TerrariaPlugin
{
    #region 插件信息
    public override string Name => "地标传送加强版";
    public override string Author => "羽学";
    public override Version Version => new Version(1, 0, 0);
    public override string Description => "更好用的地标传送插件";
    #endregion

    #region 注册与释放
    public WarpPlus(Main game) : base(game) { }
    private readonly Command Command = new(Warp, "warp");
    public override void Initialize()
    {
        LoadConfig();
        GeneralHooks.ReloadEvent += ReloadConfig;
        ServerApi.Hooks.NetGreetPlayer.Register(this, this.OnGreetPlayer);
        Commands.ChatCommands.RemoveAll(x => x.Name == "warp");
        Commands.ChatCommands.Add(this.Command);
        Hooks.MessageBuffer.InvokeGetData += this.MessageBuffer_InvokeGetData;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            GeneralHooks.ReloadEvent -= ReloadConfig;
            ServerApi.Hooks.NetGreetPlayer.Deregister(this, this.OnGreetPlayer);
            Hooks.MessageBuffer.InvokeGetData -= this.MessageBuffer_InvokeGetData;
        }
        base.Dispose(disposing);
    }
    #endregion

    #region 配置重载读取与写入方法
    internal static Configuration Config = new();
    private static void ReloadConfig(ReloadEventArgs args = null!)
    {
        LoadConfig();
        args.Player.SendInfoMessage("[地标传送加强版]重新加载配置完毕。");
    }

    private static void LoadConfig()
    {
        Config = Configuration.Read();
        Config.Write();
    }
    #endregion

    #region 玩家进服自动建内存数据
    private void OnGreetPlayer(GreetPlayerEventArgs args)
    {
        var plr = TShock.Players[args.Who];
        if (!Config.Enabled || !plr.RealPlayer) return;

        var data = Config.MyData.FirstOrDefault(d => d != null && d.Name == plr.Name);
        if (data == null)
        {
            data = new PlayerData()
            {
                Name = plr.Name,
                MaxCount = Config.Count,
                Hide = false,
                Warps = new List<Warp>()
            };

            Config.MyData.Add(data);
            Config.Write();
        }
    }
    #endregion

    #region 拦截Warp指令方法
    private bool MessageBuffer_InvokeGetData(Hooks.MessageBuffer.orig_InvokeGetData orig, MessageBuffer instance,
    ref byte packetId, ref int readOffset, ref int start, ref int length, ref int messageType, int maxPackets)
    {
        if (messageType == 82)
        {
            instance.ResetReader();
            instance.reader.BaseStream.Position = start + 1;

            var moduleId = instance.reader.ReadUInt16();
            if (moduleId == NetManager.Instance.GetId<NetTextModule>())
            {
                var msg = ChatMessage.Deserialize(instance.reader);
                switch (msg.CommandId._name)
                {
                    case "warp":
                        var player = TShock.Players[instance.whoAmI];
                        var text = "/warp " + msg.Text;
                        var cmdText = text.Remove(0, 1);
                        var index = -1;
                        for (var i = 0; i < cmdText.Length; i++)
                        {
                            if (IsWhiteSpace(cmdText[i]))
                            {
                                index = i;
                                break;
                            }
                        }

                        string cmdName;
                        cmdName = index < 0 ? cmdText.ToLower() : cmdText[..index].ToLower();

                        List<string> args;
                        args = index < 0 ? new List<string>() : ParseParameters(cmdText[index..]);

                        if (cmdName == "warp")
                        {
                            Warp(new CommandArgs(null, false, player, args));
                            TShock.Utils.SendLogs($"{player.Name}执行了/{cmdText}。", Color.PaleVioletRed, player);
                            return false;
                        }
                        break;
                    case "AllDeath":
                        var allDeathCommand = new AllDeathCommand();
                        allDeathCommand.ProcessIncomingMessage("", (byte)instance.whoAmI);
                        return false;
                    case "AllPVPDeath":
                        var allPvpDeathCommand = new AllPVPDeathCommand();
                        allPvpDeathCommand.ProcessIncomingMessage("", (byte)instance.whoAmI);
                        return false;
                    case "Death":
                        var deathCommand = new DeathCommand();
                        deathCommand.ProcessIncomingMessage("", (byte)instance.whoAmI);
                        return false;
                    case "PVPDeath":
                        var pvpDeathCommand = new PVPDeathCommand();
                        pvpDeathCommand.ProcessIncomingMessage("", (byte)instance.whoAmI);
                        return false;
                    case "Roll":
                        var rollCommand = new RollCommand();
                        rollCommand.ProcessIncomingMessage("", (byte)instance.whoAmI);
                        return false;
                    default:
                        return orig(instance, ref packetId, ref readOffset, ref start, ref length, ref messageType,
                            maxPackets);
                }
            }
        }


        return orig(instance, ref packetId, ref readOffset, ref start, ref length, ref messageType, maxPackets);
    }

    private static bool IsWhiteSpace(char c)
    {
        return c == ' ' || c == '\t' || c == '\n';
    }

    private static List<string> ParseParameters(string str)
    {
        var ret = new List<string>();
        var sb = new StringBuilder();
        var instr = false;
        for (var i = 0; i < str.Length; i++)
        {
            var c = str[i];

            if (c == '\\' && ++i < str.Length)
            {
                if (str[i] != '"' && str[i] != ' ' && str[i] != '\\')
                {
                    sb.Append('\\');
                }

                sb.Append(str[i]);
            }
            else if (c == '"')
            {
                instr = !instr;
                if (!instr)
                {
                    ret.Add(sb.ToString());
                    sb.Clear();
                }
                else if (sb.Length > 0)
                {
                    ret.Add(sb.ToString());
                    sb.Clear();
                }
            }
            else if (IsWhiteSpace(c) && !instr)
            {
                if (sb.Length > 0)
                {
                    ret.Add(sb.ToString());
                    sb.Clear();
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        if (sb.Length > 0)
        {
            ret.Add(sb.ToString());
        }

        return ret;
    }

    public static string Specifier
    {
        get { return string.IsNullOrWhiteSpace(TShock.Config.Settings.CommandSpecifier) ? "/" : TShock.Config.Settings.CommandSpecifier; }
    }
    #endregion

    #region Warp指令方法
    private static void Warp(CommandArgs args)
    {
        string cmd = args.Parameters.Count > 0 ? args.Parameters[0].ToLower() : "";
        if (cmd == "reset")
        {
            // 重置所有玩家数据
            Config.MyData.Clear();
            Config.Write();
            TShock.Utils.Broadcast("已重置所有玩家的传送点数据。", 250, 240, 150);
            return;
        }

        var plr = args.Player;
        if (plr == null || !plr.Active || !plr.IsLoggedIn) return;

        var data = Config.MyData.FirstOrDefault(d => d != null && d.Name == plr.Name);
        if (data == null)
        {
            if (plr.RealPlayer)
            {
                data = new PlayerData()
                {
                    Name = plr.Name,
                    MaxCount = Config.Count,
                    Hide = false,
                    Warps = new List<Warp>()
                };

                Config.MyData.Add(data);
                Config.Write();
            }
            return;
        }

        if (!Config.Enabled)
        {
            plr.SendErrorMessage("地标传送插件已被禁用。请联系管理员。");
            return;
        }

        // 检查玩家是否是管理员
        bool isAdmin = plr.HasPermission(Permissions.managewarp);
        data.IsAdmin = isAdmin; // 更新玩家数据中的管理员状态

        if (!plr.HasPermission(Permissions.warp) && !isAdmin && !plr.HasPermission(Permissions.tpothers))
        {
            plr.SendErrorMessage("您没有权限使用地标传送。");
            return;
        }

        if (args.Parameters.Count == 0)
        {
            HelpCmd(plr, data);
        }

        if (args.Parameters.Count >= 1)
        {
            switch (args.Parameters[0].ToLower())
            {
                case "l":
                case "list":
                    {
                        if (!PaginationTools.TryParsePageNumber(args.Parameters, 1, plr, out int pageNumber))
                            return;

                        var visibleWarps = new List<(Warp warp, bool isOwner, bool isOwnerAdmin)>();

                        foreach (var playerData in Config.MyData)
                        {
                            if (playerData.Warps == null) continue;

                            foreach (var warps in playerData.Warps)
                            {
                                bool isPrivate = warps.IsPrivate;
                                bool isOwner = string.Equals(warps.Owner, plr.Name, StringComparison.OrdinalIgnoreCase);
                                bool canSeePrivate = isOwner || isAdmin;

                                if (!isPrivate || canSeePrivate)
                                {
                                    bool isOwnerAdmin = playerData.IsAdmin;
                                    visibleWarps.Add((warps, isOwner, isOwnerAdmin));
                                }
                            }
                        }

                        // 生成带索引的显示名称列表
                        IEnumerable<string> warpNames;

                        if (isAdmin)
                        {
                            warpNames = visibleWarps
                                .Select((x, index) =>
                                {
                                    var w = x.warp;
                                    string baseText = $"{w.Name} - by:{w.Owner}[{(w.IsPrivate ? "私" : "公")}]";
                                    string displayText = x.isOwnerAdmin ? Utils.TextGradient(baseText) : baseText;
                                    return $"{index + 1}. {displayText}";
                                });
                        }
                        else
                        {
                            warpNames = visibleWarps
                                .Where(x => !x.warp.IsPrivate)
                                .Select((x, index) =>
                                {
                                    string text = $"{x.warp.Name} - by:{x.warp.Owner}";
                                    if (x.isOwnerAdmin)
                                        text = Utils.TextGradient(text);
                                    return $"{index + 1}. {text}";
                                });
                        }

                        // 保存当前可见的传送点列表
                        data.LastWarpList = visibleWarps
                            .Where(x => isAdmin || !x.warp.IsPrivate) // 普通玩家只保存公开传送点
                            .Select(x => x.warp)
                            .ToList();

                        // 分页发送
                        PaginationTools.SendPage(
                            plr,
                            pageNumber,
                            PaginationTools.BuildLinesFromTerms(warpNames),
                            new PaginationTools.Settings
                            {
                                HeaderFormat = "传送点列表 ({0}/{1}):",
                                FooterFormat = "输入 /warp L {0} 查看更多",
                                NothingToDisplayString = "当前没有可用的传送点",
                                MaxLinesPerPage = Config.PageLimit,
                            });

                        if (visibleWarps.Count > 0)
                        {
                            plr.SendMessage("使用 /warp L 查看传送点后，可直接输入索引传送", 240, 250, 150);
                        }

                        break;
                    }

                case "add":
                    {
                        // 次数检查
                        if (!isAdmin && data.MaxCount <= 0)
                        {
                            plr.SendErrorMessage("您的传送点创建次数已用完！");
                            return;
                        }

                        if (args.Parameters.Count != 2)
                        {
                            plr.SendErrorMessage("语法错误。正确语法: {0}warp add [名称]", Specifier);
                            break;
                        }

                        string warpName = args.Parameters[1];

                        // ===== 名称合法性检查 =====

                        // 1. 检查是否为空或空白
                        if (string.IsNullOrWhiteSpace(warpName))
                        {
                            plr.SendErrorMessage("传送点名称不能为空！");
                            break;
                        }

                        // 2. 检查长度
                        if (warpName.Length < 2 || warpName.Length > 20)
                        {
                            plr.SendErrorMessage("传送点名称长度必须在 2 到 20 个字符之间。");
                            break;
                        }

                        // 3. 检查是否为纯数字
                        if (long.TryParse(warpName, out _))
                        {
                            plr.SendErrorMessage("传送点名称不能是纯数字！");
                            break;
                        }

                        // 4. 检查是否包含非法字符（只允许：汉字、字母、数字、下划线、短横线）
                        if (!Regex.IsMatch(warpName, @"^[a-zA-Z0-9\u4e00-\u9fa5_\-]+$"))
                        {
                            plr.SendErrorMessage("传送点名称只能包含：汉字、字母、数字、下划线(_)、短横线(-)！");
                            break;
                        }

                        // 5. 检查是否为保留关键字
                        if (new[] { "list", "hide", "del", "add", "l", "d", "h" }.Contains(warpName, StringComparer.OrdinalIgnoreCase))
                        {
                            plr.SendErrorMessage("该名称是系统保留关键字，无法使用。");
                            break;
                        }

                        // ===== 检查名称是否已存在（全局） =====
                        bool nameExists = Config.MyData
                            .SelectMany(pd => pd.Warps ?? Enumerable.Empty<Warp>())
                            .Any(w => w.Name.Equals(warpName, StringComparison.OrdinalIgnoreCase));

                        if (nameExists)
                        {
                            plr.SendErrorMessage($"传送点 '{warpName}' 已存在，请换一个名称。");
                            break;
                        }

                        // ===== 创建传送点 =====
                        var newWarp = new Warp(plr.Name, warpName, false, new Point(plr.TileX, plr.TileY));
                        data.Warps.Add(newWarp);

                        if (!isAdmin)
                        {
                            data.MaxCount--;
                            plr.SendSuccessMessage($"已添加传送点 '{warpName}' (剩余创建次数: {data.MaxCount})");
                        }
                        else
                        {
                            plr.SendSuccessMessage($"[管理员] 已添加传送点: {warpName}");
                        }

                        Config.Write();
                        break;
                    }

                case "del":
                    if (args.Parameters.Count != 2)
                    {
                        plr.SendErrorMessage("语法错误。正确语法: {0}warp del [玩家名/地标名]", Specifier);
                        break;
                    }

                    string targetName = args.Parameters[1];

                    // ===== 1. 检查是否是删除整个玩家数据 =====
                    var playerDataToDelete = Config.MyData.FirstOrDefault(d =>
                        d.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));

                    if (playerDataToDelete != null)
                    {
                        if (!isAdmin)
                        {
                            plr.SendErrorMessage("只有管理员可以删除玩家数据！");
                            break;
                        }

                        // 删除前：不需要恢复次数，因为是删除全部
                        Config.MyData.Remove(playerDataToDelete);
                        plr.SendSuccessMessage($"已删除玩家 {targetName} 的所有传送点数据");
                        Config.Write();
                        break;
                    }

                    // ===== 2. 尝试删除单个传送点 =====
                    Warp warpToDelete = null!;
                    PlayerData ownerData = null!;

                    // 先在当前玩家数据中找
                    var localWarp = data.Warps?.FirstOrDefault(w =>
                        w.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));
                    if (localWarp != null)
                    {
                        warpToDelete = localWarp;
                        ownerData = data;
                    }
                    else if (isAdmin)
                    {
                        // 管理员：全局查找
                        foreach (var pd in Config.MyData)
                        {
                            var w = pd.Warps?.FirstOrDefault(x =>
                                x.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));
                            if (w != null)
                            {
                                warpToDelete = w;
                                ownerData = pd;
                                break;
                            }
                        }
                    }

                    if (warpToDelete == null)
                    {
                        plr.SendErrorMessage($"找不到传送点: {targetName}");
                        break;
                    }

                    // 权限检查
                    if (!isAdmin && warpToDelete.Owner != plr.Name)
                    {
                        plr.SendErrorMessage("您只能删除自己的传送点！");
                        break;
                    }

                    // ===== 执行删除并恢复创建次数 =====
                    if (ownerData!.Warps!.Remove(warpToDelete))
                    {
                        // 给传送点所属玩家恢复 1 次创建机会
                        if (ownerData.MaxCount < Config.Count)
                        {
                            ownerData.MaxCount++;
                        }

                        plr.SendSuccessMessage($"已移除传送点: {targetName}");
                        Config.Write();
                    }
                    else
                    {
                        plr.SendErrorMessage($"删除传送点失败: {targetName}");
                    }

                    break;

                case "hd":
                case "hide":
                    if (!plr.HasPermission(Permissions.managewarp))
                    {
                        plr.SendErrorMessage("你没有权限使用此命令。");
                        break;
                    }

                    if (args.Parameters.Count != 3)
                    {
                        plr.SendErrorMessage("语法错误。正确语法: {0}warp hide [玩家名/地标名] <0/1>", Specifier);
                        plr.SendInfoMessage("0 = 隐藏/私有，1 = 显示/公开", Color.Yellow);
                        break;
                    }

                    string hideTarget = args.Parameters[1];
                    string hideState = args.Parameters[2];

                    bool state;
                    if (hideState == "0")
                    {
                        state = true; // 0 = 隐藏/私有
                    }
                    else if (hideState == "1")
                    {
                        state = false; // 1 = 显示/公开
                    }
                    else
                    {
                        plr.SendErrorMessage("状态必须是 0（隐藏） 或 1（公开）");
                        plr.SendInfoMessage("正确语法: {0}warp hide [玩家名/地标名] <0/1>", Specifier);
                        break;
                    }

                    // 尝试查找玩家
                    var playerDataForHide = Config.MyData.FirstOrDefault(pd =>
                        pd.Name.Equals(hideTarget, StringComparison.OrdinalIgnoreCase));

                    if (playerDataForHide != null)
                    {
                        // 修改该玩家所有传送点的可见性
                        int warpCount = 0;
                        foreach (var warp2 in playerDataForHide.Warps)
                        {
                            warp2.IsPrivate = state;
                            warpCount++;
                        }

                        plr.SendSuccessMessage($"已将玩家 {hideTarget} 的所有传送点设置为 {(state ? "私有" : "公开")} (共 {warpCount} 个)");
                        Config.Write();
                        break;
                    }

                    // 如果找不到玩家，尝试查找传送点
                    Warp warpToHide = Config.MyData
                        .SelectMany(pd => pd.Warps ?? Enumerable.Empty<Warp>())
                        .FirstOrDefault(w => w.Name.Equals(hideTarget, StringComparison.OrdinalIgnoreCase))!;

                    if (warpToHide != null)
                    {
                        // 修改单个传送点的私有状态
                        warpToHide.IsPrivate = state;
                        plr.SendSuccessMessage($"传送点 '{hideTarget}' 已设置为 {(state ? "私有" : "公开")}");
                        Config.Write();
                        break;
                    }

                    // 如果既找不到玩家也找不到传送点
                    plr.SendErrorMessage($"找不到玩家或传送点: {hideTarget}");
                    break;

                case "s":
                case "set":
                    {
                        // 权限检查
                        if (!isAdmin)
                        {
                            plr.SendErrorMessage("只有管理员可以使用此命令。");
                            return;
                        }

                        // 参数检查
                        if (args.Parameters.Count != 2)
                        {
                            plr.SendErrorMessage("语法错误。正确语法: {0}warp set [新数量]", Specifier);
                            return;
                        }

                        // 解析新数量
                        if (!int.TryParse(args.Parameters[1], out int newCount) || newCount < 0)
                        {
                            plr.SendErrorMessage("请输入有效的正整数！");
                            return;
                        }

                        // 记录旧值
                        int oldCount = Config.Count;
                        Config.Count = newCount;

                        // 处理所有玩家数据
                        int playersAffected = 0;
                        int warpsRemoved = 0;

                        foreach (var playerData in Config.MyData)
                        {
                            // 更新最大点数
                            playerData.MaxCount = newCount;

                            // 如果新限制小于当前传送点数量
                            if (playerData.Warps.Count > newCount)
                            {
                                // 计算需要移除的数量
                                int excess = playerData.Warps.Count - newCount;
                                // 移除最早的传送点（列表前面的）
                                playerData.Warps.RemoveRange(0, excess);
                                warpsRemoved += excess;
                            }

                            playersAffected++;
                        }

                        // 保存配置
                        Config.Write();

                        plr.SendSuccessMessage($"已将最大传送点数从 {oldCount} 设置为 {newCount}");
                        plr.SendInfoMessage($"影响玩家数: {playersAffected}, 移除传送点数: {warpsRemoved}");
                        break;
                    }

                case "sd":
                case "send":
                    if (!plr.HasPermission(Permissions.tpothers))
                    {
                        plr.SendErrorMessage("你没有权限传送其他玩家。");
                        break;
                    }

                    if (args.Parameters.Count < 3)
                    {
                        plr.SendErrorMessage("语法错误。正确语法: {0}warp send [玩家] [传送点]", Specifier);
                        break;
                    }

                    var found = TSPlayer.FindByNameOrID(args.Parameters[1]);
                    if (found.Count == 0)
                    {
                        plr.SendErrorMessage("找不到指定玩家");
                        break;
                    }
                    if (found.Count > 1)
                    {
                        plr.SendMultipleMatchError(found.Select(p => p.Name));
                        break;
                    }

                    string sendWarp = args.Parameters[2];
                    // 在所有玩家数据中查找传送点
                    Warp warp = Config.MyData.SelectMany(pd => pd.Warps).FirstOrDefault(w => w.Name.Equals(sendWarp, StringComparison.OrdinalIgnoreCase))!;

                    var target = found[0];
                    if (warp == null)
                    {
                        plr.SendErrorMessage($"目标传送点 {sendWarp} 不存在");
                        break;
                    }

                    // 使用自定义传送点位置
                    if (target.Teleport(warp.Position.X * 16, warp.Position.Y * 16))
                    {
                        target.SendSuccessMessage("{0} 已将你传送到 {1}", plr.Name, sendWarp);
                        plr.SendSuccessMessage("已将 {0} 传送到 {1}", target.Name, sendWarp);
                    }
                    else
                    {
                        plr.SendErrorMessage("传送失败");
                    }
                    break;

                case "rs":
                case "reset":
                    if (!plr.HasPermission(Permissions.managewarp))
                    {
                        plr.SendErrorMessage("你没有权限重置所有玩家数据。");
                        break;
                    }

                    if (args.Parameters.Count < 2 || args.Parameters[1].ToLower() != "yes")
                    {
                        plr.SendErrorMessage("此操作将删除所有玩家的传送点数据！");
                        plr.SendErrorMessage("如果你确定要执行，请输入: {0}warp reset yes", Specifier);
                        break;
                    }

                    // 重置所有玩家数据
                    Config.MyData.Clear();
                    Config.Write();
                    plr.SendSuccessMessage("已重置所有玩家的传送点数据。");
                    break;
                default:
                    {
                        string defaultWarp = string.Join(" ", args.Parameters);
                        Warp targetWarp = null!;

                        // 尝试解析为数字索引
                        if (int.TryParse(defaultWarp, out int index))
                        {
                            // 使用索引传送
                            if (data.LastWarpList == null || data.LastWarpList.Count == 0)
                            {
                                plr.SendErrorMessage("没有可用的传送点列表记录，请先使用 /warp list 查看传送点。");
                                break;
                            }

                            // 将玩家输入的索引（1-based）转换为0-based
                            int idx = index - 1;
                            if (idx < 0 || idx >= data.LastWarpList.Count)
                            {
                                plr.SendErrorMessage($"索引 {index} 超出范围。有效范围: 1 到 {data.LastWarpList.Count}");
                                break;
                            }

                            targetWarp = data.LastWarpList[idx];
                        }
                        else
                        {
                            // 按名称查找传送点
                            targetWarp = Config.MyData
                                .SelectMany(pd => pd.Warps)
                                .FirstOrDefault(w => w.Name.Equals(defaultWarp, StringComparison.OrdinalIgnoreCase))!;
                        }

                        if (targetWarp == null)
                        {
                            plr.SendErrorMessage($"目标传送点 {defaultWarp} 不存在");
                            break;
                        }

                        // 权限检查：私有传送点只能由所有者或管理员使用
                        if (targetWarp.IsPrivate && targetWarp.Owner != plr.Name && !isAdmin)
                        {
                            plr.SendErrorMessage($"您没有权限使用私有传送点: {targetWarp.Name}");
                            break;
                        }

                        if (plr.Teleport(targetWarp.Position.X * 16, targetWarp.Position.Y * 16))
                        {
                            plr.SendSuccessMessage($"已传送到 {targetWarp.Name}");
                        }
                        break;
                    }
            }
        }
    }
    #endregion

    #region 菜单方法
    private static void HelpCmd(TSPlayer plr, PlayerData? data)
    {
        if (plr == null) return;

        if (plr.HasPermission(Permissions.managewarp))
        {
            plr.SendMessage("《地标传送》 [i:50][C/F2F2C7:插件开发] [C/BFDFEA:by] [c/00FFFF:羽学][i:3459]\n" +
            "/warp —— 显示本帮助信息\n" +
            "/warp add 名称 —— 在当前位置[c/77D1B2:创建]新传送点\n" +
            "/warp del 名称 —— [c/DB4057:删除]指定传送点\n" +
            "/warp del 玩家名 —— [c/DB4057:删除]玩家所有传送点\n" +
            "/warp list 页码 —— [c/AEEBE9:列出]所有可用传送点\n" +
            "/warp set 数量 —— [c/FFD700:设置]所有玩家创建传送点数\n" + // 新增的set命令
            "/warp hd 玩家/地标 0/1 —— 设置传送点[c/76A4CF:隐藏/公开]\n" +
            "/warp sd 玩家名 地标名 —— [c/8AD278:传送]其他玩家到指定位置\n" +
            "/warp rs —— [c/85CEDF:重置]所有玩家数据\n" +
            "/warp 名称/索引 —— [c/F2F292:传送]到指定位置", 240, 250, 150);
        }
        else
        {
            plr.SendMessage("《地标传送》 [i:50][C/F2F2C7:基础功能]\n" +
            "/warp —— 显示本帮助信息\n" +
            "/warp add 名称 —— 在当前位置[c/77D1B2:创建]新传送点\n" +
            "/warp del 名称 —— [c/DB4057:删除]自己的传送点\n" +
            "/warp list 页码 —— [c/AEEBE9:列出]所有公开传送点\n" +
            "/warp 名称/索引 —— [c/F2F292:传送]到指定位置\n", 240, 250, 150);

            if (data != null)
            {
                plr.SendMessage($"剩余可创建传送点: [c/F8F057:{data.MaxCount}]", Color.LightBlue);
            }
        }

        if (!Config.Enabled)
        {
            plr.SendErrorMessage("地标传送插件当前已被禁用", Color.Red);
        }
    }
    #endregion
}