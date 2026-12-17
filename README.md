# 最后的领主 · 青松峡谷（单关试玩版）

Unity 6000.7.1f1，Android ARM64，最低 Android 8.0，OpenGL ES 3.1，内置渲染管线。场景在运行时由 Frontier 创建：在编辑器中打开 Assets/Frontier.unity 后按 Play。

美术按策划 PDF 的战斗图（Art/Concept.png）制作：
- Valley.png 是去掉角色和界面后的战场底图。
- Atlas.png 是 16 个角色、敌人和塔楼的透明图集。
- Ui.png 是从策划图裁出的建造锤、暂停键、矿石、盾牌和升级箭头。

战场在三维场景里用正交相机呈现：角色和塔楼是面向相机的插画卡片，矿晶和炮弹是实时光照的几何体。

两关版的完整源码保存在 Build/LastLord-TwoStages.zip，两关版安装包是 Build/LastLord.apk。docs/说明书.html 是两关版的图文说明书，单关版的玩法和操作以本文件为准。

## 怎么玩

- 敌军从上方山洞涌出，在空地上展开，经 Y 形岔口收拢后冲向城门。每局十波：第五波出现兽人精英，第十波末尾出现食人魔首领。城门耐久归零即失败。
- 在战场空地按住并滑动控制领主。靠近左侧矿车每秒获得 5 块矿石，右侧矿晶 10 块，洞口旁矿晶 20 块。狼骑兵靠近会打断采矿。
- 点场上的战马即可骑乘，移速翻倍；点领主下马。骑马不收费。
- 走到塔楼或城门旁，会弹出绿色升级气泡，点气泡或底栏的建造锤即可升级塔楼，或花 40 矿石把城门修复 130 点。离得远时点建造锤，会高亮所有可升级的位置。
- 底栏三张头像分别是骑士、法师、射手。
  - 拖动头像或场上英雄，可以把英雄放到地面或塔上。
  - 骑士阻拦近处敌人，法师打范围伤害，射手优先攻击狼骑兵。
  - 英雄驻塔后，分别强化塔的减速、燃烧和快速目标优先级。
  - 轻点头像释放大招。法师的火雨以法师为中心落下。
- 击杀积累经验，升级时三选一战技。寒冰和连射融合为冰爆箭雨。每次通关永久提升英雄伤害 5%，最多 50%。
- 顶栏可以切换倍速和暂停。编辑器中也可以用 WASD 移动，M 骑乘或下马，Esc 暂停。

## 构建

在仓库根目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File Tools/Build.ps1 -Editor E:\Apps\LastLordUnity\Portable\Editor\Unity.exe
```

也可以在 Unity 的 Last Lord 菜单中选 Build Android。构建产物为 Build/PinePass.apk，包名 game.lastlord.pine，可以和两关版共存。构建需要 Android Build Support、OpenJDK 17、Android SDK、NDK r27c 和有效的 Unity 许可。

## 源文件与检查

- Assets/Scripts 下的源文件：
  - Siege.cs 是战斗模拟。
  - Frontier.cs 负责绘制战场和坐标映射。底图按宽度或高度铺满屏幕，城门始终露在底栏上方。
  - Controls.cs 处理输入、流程和本地存档。
  - Hud.cs 绘制蓝金界面。
- Last Lord 菜单中的 Check balance 会模拟三种策略：不移动、步行升级和骑乘升级。
  - 当前难度下，挂机会在第 8 到 10 波失守，两种升级策略都能满血通关。
  - 挂机如果也能通关，会报 Idle strategy won 警告。
  - 在 Console 里搜索 BALANCE 可以看到每种策略的结局。
- Tools/Routes 是独立的 Godot 4 路线检查器，运行后查看 result.txt。routes.csv 是从 Siege.Road 导出的路径。
- Tools/LastLord.blend 和 Assets/Resources/Models.json 是两关版用的低多边形模型，单关版不再使用。
- 中文字体是 Noto Sans SC 的裁剪版，许可见 Assets/Noto-OFL.txt。新增文字后，用装了 fonttools 的 Python 运行 Tools/font.py，参数为完整的 Noto Sans SC 可变字体路径。
- 试玩包不接入任何付费服务。MCP 和其他编辑器只用于开发，不是玩家运行的依赖。
