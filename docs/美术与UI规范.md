# 美术与 UI 规范（青松峡谷）

这份文档收了三段内容：

- 技术美术与 UI 规范
- 战士角色的出图提示词
- 战场地图的出图提示词

每段后面写明三件事：现在游戏里做到了哪一步，哪些能用代码实现，哪些要先出图。

---

## 一、技术美术与 UI 规范

### 1. 整体基调与镜头

- **风格**：偏 Q 版的欧美卡通休闲策略风，参考《Kingshot》的守护大作战。要求色块分层干净，倒角和圆角柔和，轮廓光和接触阴影清楚，不要写实噪点。
- **视角**：斜俯视 2.5D，约 45°。屏幕中间留出战场，UI 贴边摆放，给刘海、灵动岛和底部手势区留出 Safe Area。
- **色彩分层**：
  - 地面和草地用低饱和的灰绿或暖沙色，减少高频噪点，让角色和塔跳出来。
  - 进攻路线和地块要比周围地面更好认，可以用暖土色、石板边或高亮路径框，让人一眼看清出怪路线和可建点位。
  - 我方（防御塔、友军）用冷亮色：宝蓝、青金、暖金。敌方用对比强的暖暗色：暗红、紫黑，弱点提示用亮橙。这样小屏混战时不会糊成一团。

### 2. 光影、材质与细腻度

- **主光源**：方向光固定从左上方斜射。
- **接触阴影**：每个角色、塔、树和障碍物脚下都要有柔和的半透明阴影。
- **轮廓**：无论 2D Sprite 还是 3D 占位模型，都保留清楚的边缘区分（描边、轮廓光或高光边），别让深色单位融进深色背景。
- **程序化动效（Juice）**：

| 状态 | 表现 |
|---|---|
| 待机 | 轻微呼吸缩放，1.0 到 1.03 平缓循环 |
| 移动 | 有节奏的轻快弹跳或晃动，不要死板平移 |
| 受击 | 闪白 0.07 到 0.1 秒，加轻微击退回弹，血条清楚 |
| 攻击 | 发射前蓄力微缩，发射或命中后回弹 |
| 建造、升级 | 短暂的缩放弹出，加少量粒子 |

### 3. 手机 UI 规范（Design Tokens）

全局颜色和样式统一复用，不准在各个面板里另起一套配色。

| Token | 值 |
|---|---|
| 主面板底色 | `#141A24`，不透明度 85% 到 90% |
| 圆角 | 大面板 12px，按钮和卡片 8px |
| 边框 | 1 到 2px，`#334155`，或暖金、亮蓝的高亮边 |
| 金币、资源 | `#F5C542` |
| 生命、危险 | `#EF5350` |
| 可建造、可升级 | `#22C55E` |
| 选中高亮 | `#38BDF8` |
| 禁用、不足 | `#475569` |
| 触控热区 | 不小于 48dp，推荐 56dp 以上 |

- **按钮**：Q 版按钮要有底部厚度和阴影边。按下时向下位移、底边压扁。要有 Normal、Highlight、Pressed、Disabled 四种状态。
- **数字**：数字显示要稳定，不要抖动。

### 4. 要搭的框架

1. **战场和单位的通用视觉反馈**：接触阴影管理、受击闪白，以及缩放和弹跳动效的 helper。
2. **HUD**：
   - 顶部放波次、生命、金币、倍速和暂停。
   - 底部放防御塔建造卡片，以及选中塔的升级和出售面板。
3. **代码结构**：视图层和战斗、经济逻辑解耦，通过事件或接口驱动更新。

### 现在的游戏做到哪一步

**已经有的**

- 45° 正交相机，跟着英雄走。
- 屏幕 Safe Area 已经处理。
- 单位和塔脚下有阴影。
- 敌人移动时有上下颠动。
- 塔建好和升级时有粒子。
- 顶部有暂停、×2 倍速、波次进度和金币。
- 城池血条挂在城堡头上。
- 建造卡片在屏幕底部。
- 升级是在塔上方弹出选择框，有两个升级方向。

**和规范的差距**

| 项目 | 现状 | 怎么补 |
|---|---|---|
| 受击闪白 | 现在是变红，靠 `Cutout.shader` 的 `_Tint` 相乘，乘法变不成白色 | 给 shader 加 `_Flash`（向白色插值），用 MaterialPropertyBlock 按单位设置 |
| 击退回弹 | 没有 | 按单位记录受击时间和方向，画的时候加偏移曲线 |
| 呼吸、蓄力、建造弹出 | 塔是静止的卡片 | 写一套纯函数动效曲线（Breathe、Hop、Flash、Knock、Pop、Charge），画的时候套到缩放和位移上 |
| 描边和轮廓光 | 卡片没有描边，3D 模型没有轮廓光 | `Cutout.shader` 加按 alpha 邻域采样的描边，敌我两种颜色；`Facets.shader` 加 rim light |
| 主光方向 | `Facets.shader` 的光向量是 (-.55,.84,-.38)，阴影偏移各处手写，方向不完全统一 | 光向量和阴影偏移收成一个常量，统一成从左上方来 |
| 配色 | `Hud.cs` 里是深蓝底加金边（`0x13264A` 和 `0xC98A2E`），没用规范色 | 新建 Tokens 静态类，`Panel`、`Chip`、`Button`、`Bar` 全部改读 Tokens |
| 按钮四态和厚度 | 没有按下态 | 按钮加底边厚度，点击后约 0.12 秒显示按下态 |
| 触控热区 | 暂停和倍速是 64×60 画布单位。在 1080 宽、约 420dpi 的屏上大约 37dp，不够 48dp | 视觉大小可以不变，点击区按 `Screen.dpi` 换算，扩到至少 56dp |
| 出售 | 没有 | `Siege` 记录每座塔花掉的总金币，加 `Sell()` 返还一部分；出售要点两下确认，防止误触 |
| 逻辑和视图解耦 | `Hud.cs` 直接读 `Siege` 的字段 | `Siege` 发事件（受击、击杀、建造、升级、出售、城池受损、新波次），HUD 只读每帧生成的 HudModel，操作走命令接口 |
| 数字抖动 | 金币数字直接显示 | 固定宽度、右对齐，数值平滑滚动 |

**和之前定下的冲突**

规范要求升级和出售面板放在屏幕底部。之前已经定了升级选择框弹在塔的上方。我建议保持在塔上方，出售按钮也放进这个弹框；底部只放建造卡片。

全部差距都能用代码补，不用等图。

---

## 二、战士角色出图提示词

给 Midjourney 这类绘图工具用，原文保留：

```
3D stylized casual mobile tower defense character asset, chunky Q-version medieval guardian warrior, inspired by Kingshot and Clash Royale art style, 1:2.3 head-to-body ratio, oversized shield and polearm weapon for clear small-screen mobile readability, royal blue armor with clean leather straps and matte gold trim, chunky rounded bevels, hand-painted stylized PBR texture, soft matte finish, crisp rim light, soft contact shadow underneath, 3/4 isometric top-down game angle, isolated on clean solid light gray background, sharp edges, vibrant yet balanced colors, no realistic skin pores, no gritty noise, game-ready sprite asset
```

### 代码能做的和要出图的

**代码能做**：按这段描述的配色和比例，调整现在用代码生成的低多边形英雄：

- 宝蓝盔甲、哑光金边、皮带
- 圆润倒角
- 头身比约 1:2.3
- 轮廓光
- 脚下的接触阴影

**要出图**：手绘 PBR 贴图那种质感，代码生成的顶点色模型做不出来。

**已定**：英雄保留射手，玩法还是自动射箭。这段提示词只借配色和比例，不用盾和长柄武器。具体做法：

- 3D 射手模型继续用代码生成。
- 盔甲改成宝蓝，配哑光金边和皮带，倒角更圆润。
- 头身比向 1:2.3 靠拢。
- 加上轮廓光和接触阴影。

如果出了图，它只作为配色和比例参考，不替换进游戏。

### 交图要求（如果出了图，供参考）

- **格式**：PNG，最好是透明背景。如果是纯色背景也行，但背景上不要带阴影，阴影由代码加，否则抠图会留一圈灰边。
- **尺寸**：角色高度不少于 1024 像素。
- **数量**：
  - 至少要一张 3/4 视角的站立图。现在敌人卡片就是一张图，左右翻转，英雄也可以这样用。
  - 最好再有一张侧面或背面图，以及一两张走路姿势，这样转身和走动才不像纸片。
- **注意**：英雄现在是能 360° 转身的 3D 模型。换成图片以后会变成朝向镜头的卡片，只能左右翻转，转身的立体感会差一些。

---

## 三、战场地图出图提示词

原文保留：

```
Isometric 2.5D stylized mobile tower defense battlefield environment map, 45-degree top-down camera angle, inspired by Kingshot survival strategy game art style. Clear winding packed-dirt and cobblestone enemy path with rounded stone borders and distinct tower build pads, surrounded by low-noise soft sage-green grass, small clusters of stylized chunky pine trees, low wooden fences, and warm cliff edges along the borders. Warm sunlight from top-left casting soft rounded shadows and subtle ambient occlusion along path edges, hand-painted casual game art, clean walkable path readability, vibrant and harmonious colors, no UI, no HUD, no text, no characters
```

### 代码能做的和要出图的

现在的底图是一张画好的图，路径坐标是对着这张图量出来的：

- 底图文件是 `Assets/Resources/Valley.png`，941×1672，竖屏。
- 横向 1 个战场单位约 78.4 像素，纵向约 64.4 像素。
- 换算函数是 `Siege.Art()` 和 `Frontier.Art()`。

**代码能做**：在现有底图上叠加程序化效果：

- 路边的石头描边和环境光遮蔽（AO）
- 塔位底座
- 降低草地噪点的调色

手绘质感还是靠出图。

### 交图要求

- **方向和比例**：竖屏，宽高比尽量接近 941:1672（约 9:16）。
- **尺寸**：不小于 1080×1920，能给 2 倍图更好。
- **视角**：45° 斜俯视，和游戏相机一致。光从左上方来。
- **画面内容**：不要 UI、文字和角色。
- **布局**：
  - 怪从上方的洞口出来，往下走到城堡，城堡在画面下部偏中间。
  - 要能看出 4 个塔位和 3 处可以放金矿的空地。
  - 塔位和金矿位置不必和现在一样。拿到图以后我会重新量出洞口、路径、塔位、金矿和城堡的像素坐标，再换算进游戏。第二关赤枫双隘当初就是这么接的。
- **弯曲路径要改出怪逻辑**：提示词写的是蜿蜒小路。现在第一关的敌人是沿直线峡谷往下走，按车道展开。如果新图的路是弯的，第一关要改成沿路径点行进（第二关已经是这种写法），工作量不大。

---

## 接图以后的顺序

1. 地图：替换 `Valley.png`，重新量坐标，按需要把出怪改成沿路径走。
2. 角色：保留射手，按战士提示词的配色和比例改代码生成的 3D 模型，不依赖出图。
3. 第一节里的代码改动（动效、描边、Tokens、热区、出售、事件解耦）可以和接图并行，不依赖图。
