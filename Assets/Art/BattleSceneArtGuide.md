# 战斗场景素材替换

当前左右及上方栅栏均已取消显示：运行时只创建不可见的反弹碰撞边界。Battle Scene Layout 的 Left Fence / Right Fence / Top Fence 节点禁用，素材库图片保留备用。下文栅栏调整说明为历史配置参考。

## 场景细节编辑入口（地砖预览修正）

选择 Mobile Bounce Game → Battle Scene Layout。Battle Background、Battle Grid、Left Fence、Right Fence 可在 Scene 中调整。Dark Grid Artwork / Light Grid Artwork 点击定位两种地砖素材；Artwork Library 定位所有角色、鸡蛋、特效、血条等素材；Canvas UI 定位界面配置。素材库 Battle Art 现在也会立即收录新建的血条残留层等子部件。

地砖预览与运行时共用图片矩形尺寸和中心点计算，不再自动旋转地砖，也不读取素材库的地砖预览缩放。整个棋盘的位置与尺寸仍在 Battle Grid 调整。如果此前移动过棋盘，右键 Battle Scene Layout 组件标题 → 将地砖布局对齐逻辑棋盘，可恢复与敌人出生格相同的棋盘范围。不要移动自动生成的 Cell / Preview Artwork，刷新会重新排列它们。

添加树、草、石头等细节：把带 Sprite Renderer 的对象放到 Battle Scene Layout → Battle Decorations 下，直接修改 Transform、Sprite、Color、Sorting Order。此处对象会预先显示在开始界面后方，随主界面渐隐自然露出，战斗结束画面仍保留装饰。子物体自行设置的启用状态保持不变。建议地表装饰 Sorting Order 为 -9（地砖为 -10），前景遮挡物按需要提高图层。所有修改请在停止运行后完成并保存场景。

上方可见栅栏已取消；Top Fence 为兼容旧布局保留的禁用节点，顶部反弹边界仍有效。

## 在 Scene 中直接拖动布局

展开 Mobile Bounce Game → Battle Scene Layout，选择 Battle Background（背景）、Battle Grid（整块棋盘）、Left Fence、Right Fence、Top Fence。按 W 移动、R 缩放，或修改该节点 Transform 的 Position / Scale。节点 Scale X/Y 表示可见图片的世界宽高，运行时读取这些场景节点；优先于自动匹配栅栏尺寸。不要修改 Preview Artwork 或 Cell 子节点，它们是自动生成的预览。

也可使用菜单 Tools → Breakout → 编辑战斗场景布局，定位并框选此区域。请停止游戏后调整，Ctrl+S 保存。布局只改变美术，不改变棋盘逻辑和反弹碰撞边界。动态狐狸/鸡蛋继续按游戏逻辑生成，外观偏移/倍率在素材库 Battle Art 调整，Canvas 界面继续直接编辑 UI Canvas。

停止游戏后修改，并保存场景（Ctrl+S）。运行期间的 Inspector 修改遵循 Unity 默认行为，停止后不会自动保存。

选择 Hierarchy 中的 Visual Asset Library，展开 Mobile Bounce Visual Library 的 Battle Art。列表引用现有素材节点，点击 Source 定位，在 Sprite Renderer 的 Sprite 中更换图片。包括角色、敌人、Boss、鸟巢、药水、鸡蛋、特效、血条、棋盘格、背景和左右栅栏。小鸡三种状态对应表仍在 Companion Art Rows 中。

Battle Art 每项新增 Visual Offset（视觉偏移，世界单位）和 Size Multiplier（尺寸倍率，X/Y 默认 1）。世界场景的背景、三边栅栏、棋盘、通过素材模板创建的角色/鸡蛋/特效、复制的血条部件与安全线读取这些设置。动态角色偏移相对于其游戏坐标，仅调整外观，碰撞箱与出生格不移动。背景相对于 Game Background Position 调整；栅栏相对于边界及 Visual Offset 调整。倍率 0.8 表示原尺寸的 80%，2 表示两倍。

素材库根节点 Transform 的 Position 用于素材排列预览，不作为游戏生成位置。请使用 Battle Art → Visual Offset 调整游戏中外观的位置。停止游戏后编辑并保存场景。随行小鸡的队形和尺寸仍由 Selected Egg Display 及 Companion States 控制；三选一卡片和 Canvas UI 的布局仍在 UI Canvas 编辑，素材索引不替代这些专用布局设置。

## 左右栅栏

选择 Mobile Bounce Game，在“战斗场景左右栅栏”中调整 Left Fence / Right Fence：

- Sprite：直接指定图片；留空时读取素材库的 Left Fence / Right Fence。
- Color：图片颜色乘数；使用原图颜色时设为白色。
- Visual Size：世界单位尺寸，Y=0 自动匹配棋盘高度。
- Visual Offset：图片相对于碰撞箱中心的偏移。
- Flip X / Sorting Order：水平翻转和图层。
- Side Wall Thickness：两侧碰撞箱厚度。碰撞箱中心跟随棋盘左右边界，高度跟随棋盘，图片尺寸不影响碰撞范围。

默认提供简易棕色栅栏占位图。碰撞体是静态 BoxCollider2D，摩擦为 0、反弹系数为 1。

上方栅栏在 Mobile Bounce Game 的“战斗场景上方栅栏”中配置 Top Fence，图片留空时读取素材库 Top Fence。Visual Size 的 X=0 自动匹配棋盘宽度，默认高度为 0.35；Top Wall Thickness 独立控制上方碰撞箱厚度。图片偏移、颜色、翻转和图层与左右栅栏用法一致。三个碰撞箱均使用单位缩放，替换图片不会改变反弹边界。

## 背景与棋盘

上方栅栏遁地动画：Mobile Bounce Game → 上方栅栏遁地动画。Animate Top Fence On Spawn 为开关；Top Fence Slide Speed 控制下沉和升起的统一速度（世界单位/秒，默认 4）。开局以及回合补充狐狸前，下沉隐藏上方栅栏，等待普通狐狸和 Boss 生成动画结束再升起。固定世界高度的 Shader 裁切让贴图逐渐没入地面；只移动图片，碰撞箱保持有效。左右两侧不参与动画。

侧边木桩尺寸：Mobile Bounce Game → 战斗场景上方栅栏 → 左右栅栏木桩尺寸倍率，默认 0.7。保留左右 Preserve Aspect 勾选。倍率同时缩小木桩宽高，缩小后重复栅栏图案覆盖整条侧边，末段在边界裁切，碰撞箱范围不变。在停止运行时修改并保存场景，下次运行应用。上方栅栏保持原尺寸。

栅栏适配更新：默认打开 Auto Orient Fences，按可见图案方向自动把顶部横放、左右竖放，此时旧的 Top Fence Rotation 不参与方向计算。每侧默认打开 Preserve Aspect，忽略透明留白并保持图案比例，长边匹配棋盘边界；侧边 Visual Size Y=0、顶部 Visual Size X=0 表示自动匹配。短边随素材比例自动计算，避免压扁木桩。需要单独拉伸宽高时关闭该侧 Preserve Aspect；偏移仍用 Visual Offset 调整。源图片像素和物理碰撞箱不受影响。

Mobile Bounce Game 的“游戏区域”提供背景 Sprite、Color、Size、Position、Sorting Order。背景 Sprite 有值时优先使用该图片；要从素材库 Game Background 读取，请清空这里的 Sprite。图片未指定时使用素材库节点的 Sprite 与颜色。

棋盘图片分别在素材库 Dark Grid Cell / Light Grid Cell 的 Sprite Renderer 中替换。大幅背景需要完整显示时，可将这两个节点的颜色 Alpha 调低或设为 0；不要禁用素材库节点来尝试隐藏棋盘。

Canvas 中的生命值、进度条、三选一、开始/胜负页面继续在 UI Canvas 编辑。新列表只索引世界场景素材，避免改变既有 UI 的布局与素材来源。

## 敌人血条

选择 Hierarchy 中的 Visual Asset Library，找到 Enemy Health Bar 或 Boss Health Bar 模板。模板上有 Enemy Health Bar Art 组件，并展开同名子节点：

- Background：血条底框图片。
- Fill：当前剩余血量图片。
- Damage Fill：扣血后短暂保留的残留血量图片。

也可以直接在 Enemy Health Bar Art 组件中替换 Background Sprite、Fill Sprite、Damage Sprite，并调整三个 Tint。Width Multiplier、Height、Position Offset 分别控制血条尺寸和位置；Show Damage Trail、Damage Delay、Damage Duration 控制扣血残留表现。Enemy Health Bar 会被普通狐狸、射手、冲刺、坦克和挖洞狐狸共用，Boss 使用 Boss Health Bar，运行时会从模板复制设置。只修改素材库中的血条模板，不会改变敌人的碰撞箱或最大生命值。
