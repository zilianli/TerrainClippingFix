# Terrain Clipping Fix · 地形穿模修复

[Paradox Mods](https://mods.paradoxplaza.com/mods/175619/Windows) · [GitHub Releases](https://github.com/zilianli/TerrainClippingFix/releases/latest)

<img src="media/cover.png" width="350" alt="戴安全帽的小老鼠指向隧道口的穿模区域">

[English](README.md) · **《城市：天际线 II》1.7.0f1 · Windows / Direct3D 11**

镜头沿着下沉道路靠近隧道口时，草地可能突然横穿车道，挡墙外的地面也跟着消失。开启修复后，已有道路就能显示出来，无需拆路或重新平整地形。

| 关闭修复 | 开启修复 |
| --- | --- |
| ![草地横穿车道，两侧地面消失](media/01-plain-off.png) | ![路面与两侧草地恢复，车道线延伸至洞内](media/02-plain-on.png) |
| ![山地洞口前方被草地遮挡](media/03-hill-off.png) | ![山地路面露出，右侧挡墙与边坡之间仍有空隙](media/04-hill-on.png) |

两组均为相近视角的游戏实拍。平原组可观察车道线和两侧地面。山地组的进洞路面恢复可见，右侧挡墙与岩坡之间仍有空隙。封面为示意插画。

## 安装与验证

在 Paradox Mods 的播放集中启用，或退出游戏，将发行包里的 TerrainClippingFix 文件夹复制到 `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods`。二选一即可。无需其他前置 MOD。

修复默认开启。载入已有城市，在隧道前暂停，打开 **选项 → 地形穿模修复 → 修复地形穿模**，切换后返回相同视角比较。卸载时可停用订阅，或退出游戏后移走本地 MOD 文件夹。

## 怎样确认修复生效

1. 在当前播放集启用模组后重启游戏。手动安装时请下载 [TerrainClippingFix-1.0.0.zip](https://github.com/zilianli/TerrainClippingFix/releases/download/v1.0.0/TerrainClippingFix-1.0.0.zip)，避免同时启用订阅版。
2. 载入城市后，在选项页确认状态为 **修复正在生效**。若显示 **等待进入城市**，先进入地图再查看。
3. 把镜头降到挡墙附近，沿道路前后移动。先关闭修复，找到草地遮路的位置，再保持镜头不动，重新开启修复。观察路灯下方的车道线和两侧地面。无需调整裁切参数。
4. 若显示 **修复已暂停**，可在单独的播放集中仅启用本模组，重启后复测。若显示 **出错**，游戏会使用原版效果。日志位于 `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\TerrainClippingFix.log`。

## 原理与限制

镜头进入封闭裁切体时，原有的裁切结果可能反转。自定义着色器在模板缓冲中统计地形后方的裁切面，复用游戏道路数据和最后的深度绘制步骤。修复仅影响显示，不改动道路、地形高度图或城市模拟。道路和资产本身的几何缝隙仍可能存在。

需要 Direct3D 11、Shader Model 5 和 GPU 实例化。仅在 1.7.0f1 进行过本次测试。游戏更新或其他 MOD 接管地形裁切后，请查看选项页状态和游戏用户数据目录的 `TerrainClippingFix.log`。

测试城市中未察觉明显帧率变化，尚无受控性能基准。反馈问题时，请提供游戏版本、图形接口、相关日志片段和同一视角的开关截图。


