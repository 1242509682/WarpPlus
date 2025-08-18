using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using On.OTAPI;
using Terraria;
using Terraria.Chat;
using Terraria.Chat.Commands;
using Terraria.GameContent.NetModules;
using Terraria.Net;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.Hooks;

namespace Plugin;

[ApiVersion(2, 1)]
public class WarpPlus : TerrariaPlugin
{
    #region 插件信息
    public override string Name => "地标传送加强版";
    public override string Author => "羽学";
    public override Version Version => new Version(1, 0, 2);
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
        args.Player?.SendInfoMessage("[地标传送加强版]重新加载配置完毕。");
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
        if (data is null)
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
        if (data is null)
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
            return;
        }

        // 根据子命令分发处理
        string CmdType = args.Parameters[0].ToLower();
        switch (CmdType)
        {
            case "l":
            case "list":
                ListCommand(args, data, isAdmin);
                break;
            case "add":
                AddCommand(args, data, isAdmin);
                break;
            case "del":
                DelCommand(args, data, isAdmin);
                break;
            case "hd":
            case "hide":
                HideCommand(args, data, isAdmin);
                break;
            case "s":
            case "set":
                SetCommand(args, data, isAdmin);
                break;
            case "sd":
            case "send":
                SendCommand(args, data, isAdmin);
                break;
            case "rs":
            case "reset":
                ResetCommand(args, data, isAdmin);
                break;
            default:
                DefaultCommand(args, data, isAdmin);
                break;
        }
    }
    #endregion

    #region 菜单方法
    private static void HelpCmd(TSPlayer plr, PlayerData? data)
    {
        if (plr is null) return;

        if (plr.HasPermission(Permissions.managewarp))
        {
            plr.SendMessage("《地标传送》 [i:50][C/F2F2C7:插件开发] [C/BFDFEA:by] [c/00FFFF:羽学][i:3459]\n" +
            "/warp —— 显示本帮助信息\n" +
            "/warp add 名称 —— 在当前位置[c/77D1B2:创建]新传送点\n" +
            "/warp del 名称 —— [c/DB4057:删除]指定传送点\n" +
            "/warp del 玩家名 -p —— [c/DB4057:删除]玩家所有传送点\n" +
            "/warp list 页码 —— [c/AEEBE9:列出]所有可用传送点\n" +
            "/warp set 数量 —— [c/FFD700:设置]所有玩家创建传送上限\n" +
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
            "/warp 名称/索引 —— [c/F2F292:传送]到指定位置", 240, 250, 150);

            if (data is not null)
            {
                // 计算玩家当前拥有的传送点数量
                int currentWarps = data.Warps?.Count ?? 0;

                // 显示更详细的状态信息
                plr.SendMessage($"传送点使用: [c/F8F057:{currentWarps}/{Config.Count}]", Color.LightBlue);
                plr.SendMessage($"剩余可创建: [c/F8F057:{data.MaxCount}]", Color.LightBlue);
            }
        }

        if (!Config.Enabled)
        {
            plr.SendErrorMessage("地标传送插件当前已被禁用", Color.Red);
        }
    }
    #endregion

    #region 查找相同名称的传送点
    private static Warp FindWarpByName(string name)
    {
        return Config.MyData
            .Where(pd => pd.Warps != null)
            .SelectMany(pd => pd.Warps)
            .FirstOrDefault(w => w.Name.Equals(name, StringComparison.OrdinalIgnoreCase))!;
    }
    #endregion

    #region 默认使用warp传送方法
    private static void DefaultCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;
        string warp = string.Join(" ", args.Parameters);
        Warp target = null!;

        // 尝试解析为数字索引
        if (int.TryParse(warp, out int index))
        {
            // 使用索引传送
            if (data.LastWarpList == null || data.LastWarpList.Count == 0)
            {
                plr.SendErrorMessage("没有可用的传送点列表记录，请先使用 /warp list 查看传送点。");
                return;
            }

            // 将玩家输入的索引（1-based）转换为0-based
            int idx = index - 1;
            if (idx < 0 || idx >= data.LastWarpList.Count)
            {
                plr.SendErrorMessage($"索引 {index} 超出范围。有效范围: 1 到 {data.LastWarpList.Count},请输入/warp list 查看");
                return;
            }

            target = data.LastWarpList[idx];
        }
        else
        {
            // 按名称查找传送点
            target = FindWarpByName(warp);
        }

        if (target is null)
        {
            plr.SendErrorMessage($"目标传送点 {warp} 不存在");
            return;
        }

        // 权限检查：私有传送点只能由所有者或管理员使用
        if (target.IsPrivate && target.Owner != plr.Name && !isAdmin)
        {
            plr.SendErrorMessage($"您没有权限使用私有传送点: {target.Name}");
            return;
        }

        if (plr.Teleport(target.Position.X * 16, target.Position.Y * 16))
        {
            plr.SendSuccessMessage($"已传送到 {target.Name}");
        }
    }
    #endregion

    #region List列出公开传送点指令方法
    private static void ListCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;
        if (!PaginationTools.TryParsePageNumber(args.Parameters, 1, plr, out int page))
            return;

        var visible = new List<(Warp warp, bool isOwner, bool isOwnerAdmin)>();

        foreach (var pData in Config.MyData)
        {
            if (pData.Warps is null) continue;

            foreach (var warps in pData.Warps)
            {
                bool Private = warps.IsPrivate;
                bool Owner = string.Equals(warps.Owner, plr.Name, StringComparison.OrdinalIgnoreCase);
                bool canSee = Owner || isAdmin;

                if (!Private || canSee)
                {
                    bool isOwnerAdmin = pData.IsAdmin;
                    visible.Add((warps, Owner, isOwnerAdmin));
                }
            }
        }

        // 生成带索引的显示名称列表
        IEnumerable<string> Names;

        if (isAdmin)
        {
            Names = visible
                .Select((x, index) =>
                {
                    string text = $"{x.warp.Name} - by:{x.warp.Owner}[{(x.warp.IsPrivate ? "私" : "公")}]";
                    string Text2 = x.isOwnerAdmin ? Utils.TextGradient(text) : text;
                    return $"{index + 1}. {Text2}";
                });
        }
        else
        {
            Names = visible
                .Where(x => !x.warp.IsPrivate)  // 只显示公开传送点
                .Select((x, index) =>
                {
                    string text = $"{x.warp.Name} - by:{x.warp.Owner}";

                    // 如果是自己创建的，或者创建者是管理员，都高亮显示
                    if (x.isOwnerAdmin)
                    {
                        text = Utils.TextGradient(text) + "[管]";
                    }
                    else if (x.isOwner)
                    {
                        text = Utils.TextGradient(text) + "[自]";
                    }

                    return $"{index + 1}. {text}";
                });
        }

        // 保存当前可见的传送点列表
        data.LastWarpList = visible
            .Where(x => isAdmin || !x.warp.IsPrivate) // 普通玩家只保存公开传送点
            .Select(x => x.warp)
            .ToList();

        // 分页发送
        PaginationTools.SendPage(plr, page, PaginationTools.BuildLinesFromTerms(Names, separator: "\n"),
            new PaginationTools.Settings
            {
                HeaderFormat = "传送点列表 ({0}/{1}):",
                FooterFormat = "输入 /warp L {0} 查看更多",
                NothingToDisplayString = "当前没有可用的传送点",
                MaxLinesPerPage = Config.PageLimit,
            });

        if (visible.Count > 0)
        {
            plr.SendMessage("使用 /warp L 查看传送点后，可直接输入索引传送", 240, 250, 150);
        }
    }
    #endregion

    #region Add添加传送点指令方法
    private static void AddCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;
        // 次数检查
        if (!isAdmin && data.MaxCount <= 0)
        {
            plr.SendErrorMessage("您的传送点创建次数已用完！");
            return;
        }

        if (args.Parameters.Count != 2)
        {
            plr.SendErrorMessage("语法错误。正确语法: {0}warp add [名称]", Specifier);
            return;
        }

        string name = args.Parameters[1];

        // ===== 名称合法性检查 =====

        // 1. 检查是否为空或空白
        if (string.IsNullOrWhiteSpace(name))
        {
            plr.SendErrorMessage("传送点名称不能为空！");
            return;
        }

        // 2. 检查长度
        if (name.Length < 2 || name.Length > 20)
        {
            plr.SendErrorMessage("传送点名称长度必须在 2 到 20 个字符之间。");
            return;
        }

        // 3. 检查是否为纯数字
        if (long.TryParse(name, out _))
        {
            plr.SendErrorMessage("传送点名称不能是纯数字！");
            return;
        }

        // 4. 检查是否包含非法字符（只允许：汉字、字母、数字、下划线、短横线）
        if (!Regex.IsMatch(name, @"^[a-zA-Z0-9\u4e00-\u9fa5_\-]+$"))
        {
            plr.SendErrorMessage("传送点名称只能包含：汉字、字母、数字、下划线(_)、短横线(-)！");
            return;
        }

        // 5. 检查是否为子命令名称
        if (IsCmdName(name))
        {
            plr.SendErrorMessage("该名称是warp子命令关键字，无法使用。");
            return;
        }

        // 6. 检查是否是玩家名
        if (IsPlayerName(name))
        {
            plr.SendErrorMessage($"不能使用玩家名 '{name}' 作为传送点名称！");
            return;
        }

        // ===== 检查名称是否已存在（全局） =====
        bool Exists = FindWarpByName(name) is not null;

        if (Exists)
        {
            plr.SendErrorMessage($"传送点 '{name}' 已存在，请换一个名称。");
            return;
        }

        // ===== 创建传送点 =====
        var newWarp = new Warp(plr.Name, name, false, new Point(plr.TileX, plr.TileY));
        data.Warps.Add(newWarp);

        if (!isAdmin)
        {
            data.MaxCount--;
            plr.SendSuccessMessage($"已添加传送点 '{name}' (剩余创建次数: {data.MaxCount})");
        }
        else
        {
            plr.SendSuccessMessage($"[管理员] 已添加传送点: {name}");
        }

        Config.Write();
    }

    // 检查是否是指令子命令的名称
    private static bool IsCmdName(string name)
    {
        return new[]
        {
            "list",
            "hide",
            "del",
            "add",
            "set",
            "send",
            "reset",
            "s",
            "sd",
            "l",
            "d",
            "h",
            "rs"
        }.Contains(name, StringComparer.OrdinalIgnoreCase);
    }

    // 检查是否是玩家名
    private static bool IsPlayerName(string name)
    {
        return TShock.UserAccounts.GetUserAccountByName(name) != null;
    }
    #endregion

    #region Del指定地标或指定玩家数据指令方法
    private static void DelCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;
        string name;
        bool del = false;

        // 参数解析
        if (!TryParseDelArgs(args, out name, out del))
        {
            plr.SendErrorMessage("语法错误。正确语法: {0}warp del [地标名] 或 {0}warp del [玩家名] -p (管理员)", Specifier);
            return;
        }

        // 1. 优先处理玩家数据删除
        if (del)
        {
            PlayerDataDeletion(plr, name, isAdmin);
            return;
        }

        // 2. 统一传送点删除逻辑
        WarpDeletion(plr, name, isAdmin);
    }

    // 参数解析
    private static bool TryParseDelArgs(CommandArgs args, out string name, out bool del)
    {
        name = string.Empty;
        del = false;

        if (args.Parameters.Count == 3)
        {
            name = args.Parameters[1];
            del = args.Parameters[2].Equals("-p", StringComparison.OrdinalIgnoreCase);
            return del; // 仅当有-p标志时有效
        }

        if (args.Parameters.Count == 2)
        {
            name = args.Parameters[1];
            return true;
        }

        return false;
    }

    // 玩家数据删除
    private static void PlayerDataDeletion(TSPlayer plr, string name, bool isAdmin)
    {
        if (!isAdmin)
        {
            plr.SendErrorMessage("只有管理员才能使用 -p 参数删除玩家数据！");
            return;
        }

        if (TryDeletePlayerData(plr, name))
        {
            plr.SendSuccessMessage($"已删除玩家 {name} 的所有传送点数据");
        }
        else
        {
            plr.SendErrorMessage($"找不到玩家数据: {name}");
        }
    }

    // 管理员删除玩家数据
    private static bool TryDeletePlayerData(TSPlayer plr, string name)
    {
        var target = Config.MyData.FirstOrDefault(d =>
            d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (target == null)
            return false;

        Config.MyData.Remove(target);
        Config.Write();
        return true;
    }

    // 传送点删除
    private static void WarpDeletion(TSPlayer plr, string warpName, bool isAdmin)
    {
        // 统一查找逻辑：优先查自己，管理员查全局
        Warp? target = FindWarpForDeletion(warpName, plr.Name);

        if (isAdmin && target == null)
        {
            target = FindWarpForDeletion(warpName, null); // 全局搜索
        }

        // 验证存在性
        if (target == null)
        {
            plr.SendErrorMessage($"找不到传送点: {warpName}");
            return;
        }

        // 统一权限验证
        if (!isAdmin && !IsOwner(target, plr.Name))
        {
            plr.SendErrorMessage("您只能删除自己的传送点！");
            return;
        }

        // 执行删除
        if (DeleteWarpPoint(target))
        {
            RestoreCreationSlot(target.Owner);
            plr.SendSuccessMessage($"已移除传送点: {warpName}");
            Config.Write();
        }
        else
        {
            plr.SendErrorMessage($"删除传送点失败: {warpName}");
        }
    }

    // 查找方法
    private static Warp? FindWarpForDeletion(string targetName, string? playerName)
    {
        var datasets = playerName != null
            ? Config.MyData.Where(d => d.Name.Equals(playerName, StringComparison.OrdinalIgnoreCase))
            : Config.MyData;

        foreach (var data in datasets)
        {
            var warp = data.Warps?.FirstOrDefault(w =>
                w.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));

            if (warp != null) return warp;
        }
        return null;
    }

    // 传送点的所有权检查
    private static bool IsOwner(Warp warp, string playerName)
    {
        return string.Equals(warp.Owner, playerName, StringComparison.OrdinalIgnoreCase);
    }

    // 执行传送点删除
    private static bool DeleteWarpPoint(Warp warp)
    {
        var ownerData = Config.MyData.FirstOrDefault(pd =>
            pd.Name.Equals(warp.Owner, StringComparison.OrdinalIgnoreCase));

        return ownerData?.Warps?.Remove(warp) == true;
    }

    // 恢复创建次数
    private static void RestoreCreationSlot(string name)
    {
        var ownerData = Config.MyData.FirstOrDefault(pd =>
            pd.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (ownerData != null)
        {
            ownerData.MaxCount = Math.Min(ownerData.MaxCount + 1, Config.Count);
        }
    }
    #endregion

    #region Hide隐藏传送点指令
    private static void HideCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;
        if (!isAdmin)
        {
            plr.SendErrorMessage("你没有权限使用此命令。");
            return;
        }

        if (args.Parameters.Count != 3)
        {
            plr.SendErrorMessage("语法错误。正确语法: {0}warp hide [玩家名/地标名] <0/1>", Specifier);
            plr.SendInfoMessage("0 = 隐藏/私有，1 = 显示/公开", Color.Yellow);
            return;
        }

        string target = args.Parameters[1];
        string States = args.Parameters[2];

        bool state;
        if (States == "0")
        {
            state = true; // 0 = 隐藏/私有
        }
        else if (States == "1")
        {
            state = false; // 1 = 显示/公开
        }
        else
        {
            plr.SendErrorMessage("状态必须是 0（隐藏） 或 1（公开）");
            plr.SendInfoMessage("正确语法: {0}warp hide [玩家名/地标名] <0/1>", Specifier);
            return;
        }

        // 尝试查找玩家
        var PHide = Config.MyData.FirstOrDefault(pd =>
            pd.Name.Equals(target, StringComparison.OrdinalIgnoreCase));

        if (PHide is not null)
        {
            // 修改该玩家所有传送点的可见性
            int warpCount = 0;
            foreach (var warp2 in PHide.Warps)
            {
                warp2.IsPrivate = state;
                warpCount++;
            }

            plr.SendSuccessMessage($"已将玩家 {target} 的所有传送点设置为 {(state ? "私有" : "公开")} (共 {warpCount} 个)");
            Config.Write();
            return;
        }

        // 如果找不到玩家，尝试查找传送点  
        Warp WHide = FindWarpByName(target);

        if (WHide is not null)
        {
            // 修改单个传送点的私有状态
            WHide.IsPrivate = state;
            plr.SendSuccessMessage($"传送点 '{target}' 已设置为 {(state ? "私有" : "公开")}");
            Config.Write();
            return;
        }

        // 如果既找不到玩家也找不到传送点
        plr.SendErrorMessage($"找不到玩家或传送点: {target}");
    }
    #endregion

    #region Set设置创建数量上限指令
    private static void SetCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;

        // 权限验证
        if (!isAdmin)
        {
            plr.SendErrorMessage("只有管理员可以使用此命令。");
            return;
        }

        // 参数验证
        if (args.Parameters.Count != 2)
        {
            plr.SendErrorMessage($"语法错误。正确语法: {Specifier}warp set [新数量]");
            return;
        }

        // 解析新上限值
        if (!int.TryParse(args.Parameters[1], out int newCount) || newCount < 0)
        {
            plr.SendErrorMessage("请输入有效的正整数！");
            return;
        }

        // 保存旧值并更新全局配置
        int oldCount = Config.Count;
        Config.Count = newCount;

        // 处理玩家数据
        int Affected = 0;
        int Removed = 0;
        int Slots = 0;

        foreach (var pData in Config.MyData)
        {
            Affected++;

            int current = pData.Warps?.Count ?? 0;

            // 情况1: 当前传送点超过新上限
            if (current > newCount)
            {
                // 移除多余的传送点
                int excess = current - newCount;
                pData.Warps?.RemoveRange(0, excess); // 移除最早的
                Removed += excess;

                // 设置剩余创建次数为0
                pData.MaxCount = newCount - newCount; // 0
            }
            // 情况2: 当前传送点未超过上限
            else
            {
                // 计算剩余可创建次数 = 新上限 - 当前传送点数
                int NewSlots = newCount - current;

                // 记录增加的创建次数
                int oldSlots = pData.MaxCount - current;
                Slots += (NewSlots - oldSlots);

                // 更新剩余创建次数
                pData.MaxCount = NewSlots;
            }
        }

        // 保存配置
        Config.Write();

        // 结果反馈
        plr.SendSuccessMessage($"已设置最大传送点数: {oldCount} → {newCount}");

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"影响玩家: {Affected}");
        if (Removed > 0) sb.AppendLine($"移除传送点: {Removed}");
        if (Slots > 0) sb.AppendLine($"新增可创建次数: {Slots}");

        plr.SendInfoMessage(sb.ToString());
    }
    #endregion

    #region Send发送玩家到指定传送点指令
    private static void SendCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;
        if (!plr.HasPermission(Permissions.tpothers))
        {
            plr.SendErrorMessage("你没有权限传送其他玩家。");
            return;
        }

        if (args.Parameters.Count < 3)
        {
            plr.SendErrorMessage("语法错误。正确语法: {0}warp send [玩家] [传送点]", Specifier);
            return;
        }

        var found = TSPlayer.FindByNameOrID(args.Parameters[1]);
        if (found.Count == 0)
        {
            plr.SendErrorMessage("找不到指定玩家");
            return;
        }
        if (found.Count > 1)
        {
            plr.SendMultipleMatchError(found.Select(p => p.Name));
            return;
        }

        string send = args.Parameters[2];
        // 在所有玩家数据中查找传送点
        Warp warp = FindWarpByName(send);

        var target = found[0];
        if (warp is null)
        {
            plr.SendErrorMessage($"目标传送点 {send} 不存在");
            return;
        }

        // 使用自定义传送点位置
        if (target.Teleport(warp.Position.X * 16, warp.Position.Y * 16))
        {
            target.SendSuccessMessage("{0} 已将你传送到 {1}", plr.Name, send);
            plr.SendSuccessMessage("已将 {0} 传送到 {1}", target.Name, send);
        }
        else
        {
            plr.SendErrorMessage("传送失败");
        }
    }
    #endregion

    #region Reset重置数据指令
    private static void ResetCommand(CommandArgs args, PlayerData data, bool isAdmin)
    {
        var plr = args.Player;
        if (!isAdmin)
        {
            plr.SendErrorMessage("你没有权限重置所有玩家数据。");
            return;
        }

        if (args.Parameters.Count < 2 || args.Parameters[1].ToLower() != "yes")
        {
            plr.SendErrorMessage("此操作将删除所有玩家的传送点数据！");
            plr.SendErrorMessage("如果你确定要执行，请输入: {0}warp reset yes", Specifier);
            return;
        }

        // 重置所有玩家数据
        Config.MyData.Clear();
        Config.Write();
        plr.SendSuccessMessage("已重置所有玩家的传送点数据。");
    }
    #endregion

}