# 封舱期：医疗短缺（0.5.0）

《深空当铺：可能是偷的》疫情主题 Mod 首版。

## 内容

- 新增“赤脚医生”职业开局，带基础医疗包、两只过滤口罩和一盒筛查耗材。
- 只有赤脚医生职业存档会启用新增医疗物品掉落、隔离医疗点和疫情事件。
- 三种事件每日出现概率提高到 15%–25%；隔离医疗点每次夜间出行都可访问，三位人物都会出现。
- 六件新增物品都添加了原版 `MEDICAL` 类型标签，可被游戏按医疗品分类识别。
- 医疗舱段封存、冷链故障和紧急医疗补给使用原版补货机制影响空间站商店进货。
- 开局第 2 天及后续每周二固定有封控医疗品商人到白天柜台，六种医疗物品各上柜一件，按基础估值原价出售。
- 六个物品图标改为最终尺寸直接绘制，放大主体图案以贴合背包占格。

物品的完整属性、事件说明以及人物介绍和逐句对话见 [`CONTENT_DESIGN.md`](CONTENT_DESIGN.md)。

## 构建

需要安装 .NET SDK 6.0 或更高版本，并有游戏本地文件。项目当前默认读取：

`F:\SteamLibrary\steamapps\common\Probably Stolen`

在此目录运行：

```powershell
dotnet build .\QuarantineProtocol.csproj -c Release
```

若游戏装在别处：

```powershell
dotnet build .\QuarantineProtocol.csproj -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Probably Stolen"
```

构建会把完整可安装文件夹放到 `dist\QuarantineProtocol`。将该文件夹复制到游戏安装目录的 `Mods` 文件夹，然后在游戏的模组菜单启用。

## 当前实现边界

官方 API 目前支持新职业开局、新物品、掉落表、夜间地点和地点事件；但不支持注册全新顾客头像或派系。因此三位新人物放在医疗点剧情里。药品物品使用基础物品目录注册，未加入医疗效果或诊断模拟。

模组修改存档中的地点访问/事件状态。卸载前建议先在未启用该模组的独立存档中确认兼容性。
