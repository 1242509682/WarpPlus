# WarpPlus 地标传送加强版插件

- 作者: 羽学
- 出处: 无
- 这是一个Tshock服务器插件，主要用于：拦截TShock原版warp指令并进行二次修改增强

## 更新日志

```
v1.0.2
优化/warp list指令的显示效果(传送点为自己的时候也会显示渐变色同时后面加个[自])
修复了/warp list显示换行不正确的问题

v1.0.1
重构代码
修复普通玩家del指令无法删除以玩家名命名的warp地标的问题
add指令禁止以玩家名命名warp地标
修复set指令设置次数后，菜单显示次数未更新的问题
给del指令加入了-p参数来确认删除指定玩家数据
普通玩家的指令菜单可显示剩余创建次数

v1.0.0
帮dlw定制的插件（QQ1741225010）
重构Warp指令，优化了warp指令的功能与排版
支持使用索引传送，限制单玩家创建warp数量，
管理员可隐藏指定地标与单独玩家创建的地标(这个隐藏仅对普通玩家有效)
管理员创建的地标不受数量限制，且其创建的传送点支持渐变色高亮显示。
普通玩家菜单页可显示剩余创建次数。
```

## 指令

| 语法                             | 别名  |       权限       |                   说明                   |
| -------------------------------- | :---: | :--------------: | :--------------------------------------: |
| /warp  | 无 |   tshock.warp    |    warp菜单指令    |
| /warp add 名称 | 无 |   tshock.warp    |    在当前位置创建新传送点    |
| /warp del 名称 | 无 |   tshock.warp   |    删除指定地标传送点    |
| /warp del 玩家名 -p | 无 |   tshock.admin.warp   |    删除指定玩家所有地标传送点    |
| /warp list 页码 | /warp L |   tshock.warp    |    列出所有可用传送点    |
| /warp set 数量 | /warp S |   tshock.admin.warp    |   设置所有玩家创建传送点数    |
| /warp hide 玩家/地标 0/1 | /warp hd |  tshock.admin.warp    |   设置单个传送点或玩家所有传送点隐藏/公开状态    |
| /warp send 玩家名 地标名 | /warp sd |   tshock.tp.others    |   传送其他玩家到指定位置    |
| /warp reset | /warp rs |   tshock.admin.warp    |   重置所有玩家数据    |
| /reload  | 无 |   tshock.cfg.reload    |    重载配置文件    |

## 配置
> 配置文件位置：tshock/地标传送加强版.json
```json
{
  "插件开关": true,
  "普通玩家创建地标次数": 5,
  "每页行数": 10,
  "玩家数据表": [
    {
      "玩家名称": "羽学",
      "是否管理": true,
      "是否隐藏": false,
      "最大次数": 5,
      "传送点表": [
        {
          "所有者": "羽学",
          "地标名称": "丛林",
          "是否私有": false,
          "坐标": {
            "X": 3183,
            "Y": 306
          }
        }
      ]
    }
  ]
}
```
## 反馈
- 优先发issued -> 共同维护的插件库：https://github.com/UnrealMultiple/TShockPlugin
- 次优先：TShock官方群：816771079
- 大概率看不到但是也可以：国内社区trhub.cn ，bbstr.net , tr.monika.love