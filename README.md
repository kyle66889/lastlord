# 最后的领主 · 青松峡谷（单关试玩版）

Unity 6000.7.1f1，Android ARM64，最低 Android 8.0，OpenGL ES 3.1，内置渲染管线。场景在运行时由 Frontier 创建：在编辑器中打开 Assets/Frontier.unity 后按 Play。

美术按策划 PDF 的战斗图（Art/Concept.png）制作：
- Valley.png 是青松峡谷重绘后的战场底图，保留了原有的洞口、泥路和城前空地。Tools/ValleyArt/ground.py 仅生成布局参考图 Art/Valley-layout.png，原画保存在 Art/Valley-painted.png。
- Atlas.png 是 16 个角色、敌人和塔楼的透明图集。
- Ui.png 是从策划图裁出的暂停键、矿石、盾牌，以及射手的圆形头像（技能按钮）。

战场在三维场景里用正交相机呈现：
- 射手和城池是代码生成的低多边形立体模型（Assets/Scripts/Models.cs）。射手的腿、披风、双臂、弓和弓弦都会动。
- 敌人和塔楼仍是面向相机的插画卡片。
- 矿石、矿晶、炮弹和箭矢是实时光照的几何体。

地图放大 1.3 倍显示，镜头跟随射手移动。

界面参考 Kingshot 广告里的守城小玩法：信息尽量放回战场上，屏幕上只留矿石、波次与城门、暂停和倍速、一个技能按钮。

两关版的完整源码保存在 Build/LastLord-TwoStages.zip，两关版安装包是 Build/LastLord.apk。docs/说明书.html 是两关版的图文说明书，单关版的玩法和操作以本文件为准。

## 怎么玩

- 敌军从上方山洞涌出，沿泥土路冲向场内的城池，到达后围在城前持续攻击。
  - 城池头顶有血条，血条打空即失败。
  - 每局十波：第五波出现兽人精英，第十波末尾出现食人魔首领。
  - 开局有 15 秒准备时间，第一波只有 10 个敌人。
- 玩家只操控一名射手英雄：在屏幕任意位置按住并滑动即可移动。
  - 射手会自动射击射程内最近的敌人，射出的是看得见的 3D 箭。
  - 射手会平滑转身，面向移动方向或正在瞄准的敌人；奔跑时迈腿摆披风，射击时拉弓搭箭。
- 矿石：
  - 三个矿堆和箭塔差不多大，会定时把矿石块弹到地上。左下矿堆平均每秒 5 块，右侧 10 块，洞口旁 20 块；每个矿堆最多积攒 10 块。狼骑兵靠近矿堆时，矿堆停止产出。
  - 击败敌人会掉落矿石：普通敌人 1 块，精英 5 块，首领 9 块。
  - 矿石落地后会弹跳、滚动，射手走近就会自动吸过来捡起。背着的矿石会堆在射手背上，越多堆得越高。
- 建造：四个塔位开局都是空的。
  - 矿石够时，地上会出现虚线价格框；不在屏幕内的塔位会在屏幕边缘显示价格和方向箭头。
  - 走到空塔位上会弹出建造选单，可选箭塔 40、火炮 90、冰塔 55、火焰塔 70，点卡片即可建造。
  - 已建好的塔：走到框上停住约 1 秒就会升级，移动经过不会误升级。每级 80、130、180、230，最高 5 级。
  - 城池受损时，城池右侧也会出现框，花 40 修复 130 点。
- 右下角的射手头像是「齐射」：对全场敌人造成伤害，冷却 18 秒。
- 击杀积累经验（底部细条），满了三选一战技。寒冰和连射融合为冰爆箭雨。每次通关永久提升英雄伤害 5%，最多 50%。
- 左上角是暂停和倍速。编辑器中可以用 WASD 移动，空格放齐射，Esc 暂停。

## 构建

在仓库根目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File Tools/Build.ps1 -Editor E:\Apps\LastLordUnity\Portable\Editor\Unity.exe
```

也可以在 Unity 的 Last Lord 菜单中选 Build Android。构建产物为 Build/PinePass.apk，包名 game.lastlord.pine，可以和两关版共存。构建需要 Android Build Support、OpenJDK 17、Android SDK、NDK r27c 和有效的 Unity 许可。

## 源文件与检查

- Assets/Scripts 下的源文件：
  - Siege.cs 是战斗模拟。
  - Frontier.cs 负责绘制战场、坐标映射、镜头跟随、地面上的建造框和 3D 箭矢。
  - Models.cs 生成射手、城池和矿石的立体模型，并负责射手的动作。
  - Controls.cs 处理输入、流程、新手提示和本地存档。
  - Hud.cs 绘制精简后的界面。
- Last Lord 菜单中的 Check balance 会模拟两种策略：站着不动，以及在富矿旁捡矿、捡附近的掉落、轮流建塔和升级。
  - 当前难度下，挂机会在第 2 波失守，建造策略能守住 10 波。
  - 挂机如果也能通关，会报 Idle strategy won 警告。
  - 用独立的 .NET 模拟各跑 20 个随机种子：
    - 勤快玩法 20/20 通关，最低剩 265 血。
    - 普通玩法（近矿）20/20，最低剩 365 血。
    - 只建 3 次塔且不放技能 0/20，挂机 0/20。
  - 在 Console 里搜索 BALANCE 可以看到每种策略的结局。
- Tools/Routes 是独立的 Godot 4 路线检查器，运行后查看 result.txt。routes.csv 是从 Siege.Road 导出的路径。
- Tools/LastLord.blend 和 Assets/Resources/Models.json 是两关版用的低多边形模型，单关版不再使用。
- 第二关「赤枫双隘」暂停制作：Siege.cs 里保留了 map 1 的双路线代码（当前不会被调用），秋景底图草稿 Tools/MapleArt/Maple.png 不在 Resources 里，不进安装包。
- 中文字体是 Noto Sans SC 的裁剪版，许可见 Assets/Noto-OFL.txt。新增文字后，用装了 fonttools 的 Python 运行 Tools/font.py，参数为完整的 Noto Sans SC 可变字体路径。
- 试玩包不接入任何付费服务。MCP 和其他编辑器只用于开发，不是玩家运行的依赖。
