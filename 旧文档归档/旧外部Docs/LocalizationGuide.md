# 中英文语言系统：文案修改与接手说明

## 修改已有文案

停止运行，打开菜单 **Tools → Breakout → 编辑中英文文案**，或在 Project 选择 **Assets/Resources/GameLocalization.asset**。

展开 Entries，找到要修改的条目：

| 字段 | 用途 |
| --- | --- |
| Key | 固定编号，代码通过它查找翻译；改文案时不要改 Key |
| Chinese | 中文文本 |
| English | 英文文本 |

改完按 Ctrl+S 保存。重新运行，主界面右上角点击“语言 / Language”，在中央面板选择“中文”或“English”。选择会立即生效并自动保存到本机，下次启动、返回主菜单时继续使用。首次启动默认中文。

常用 Key：

| Key | 对应位置 |
| --- | --- |
| ui.language / ui.language.title | 右上角按钮 / 选择语言窗口标题 |
| ui.start.hint | 点击任意位置开始游戏提示 |
| ui.artifact.title / ui.artifact.test | 三选一标题 / 开发者测试面板标题 |
| ui.win / ui.lose | 胜利 / 失败文本 |
| artifact.fire.name / .description | 故障鸡名称 / 简介 |
| artifact.snow.name / .description | 坤坤名称 / 简介 |
| artifact.iron.name / .description | 薄鸡名称 / 简介 |
| artifact.lightning.name / .description | 吮指原味鸡名称 / 简介 |
| artifact.sun.name / .description | MJ鸡名称 / 简介 |
| artifact.baby.name / .description | 奶鸡名称 / 简介 |
| artifact.split.name / .description | 生化危鸡名称 / 简介 |

每只小鸡的 .name 和 .description 是两个独立条目，例如 artifact.fire.description。英文缺失会回退中文；缺少 Key 会使用组件里的 Fallback。保留原有七只小鸡中文名、介绍和内部 Gameplay Key；语言不会改变技能或候选池。

已有的神器 Display Name / Description 现在作为缺少翻译时的备用文本。**正式中英文文案统一在翻译表里修改**，不要只改 Canvas 上显示出来的 Text，否则刷新或切换语言时会恢复翻译表内容。翻译表修改没有改字体库的 Override Content 优先级问题：接入翻译组件的文字由翻译表负责内容，字体库继续负责字体和字号。

## 修改语言窗口的外观

Hierarchy → UI Canvas → Start Screen → Language Button：调整右上角按钮的位置、尺寸、图片、颜色。

Hierarchy → UI Canvas → Language Selection Panel → Window：标题、Chinese、English、Close 都是可编辑 UI 节点。停止运行时可手动启用 Language Selection Panel 预览，编辑结束后关闭并保存。只移动这些 UI 节点即可，不需要改代码。按钮字体使用原有中文像素字体，支持中文与英文。

点击语言按钮、操作弹窗、关闭弹窗都不会触发“点击任意位置开始游戏”。弹窗有背景遮罩阻挡点击；选择语言后关闭，下一次点击空白处才开始游戏。

## 给新增 UI 文本增加翻译

1. 在翻译表 Entries 增加一条，填唯一 Key，例如 ui.pause.title，并填 Chinese / English。
2. 在对应的 Unity UI Text 对象上 Add Component → Game Localized Text。
3. Key 填 ui.pause.title；Fallback 填缺失翻译时显示的备用文字。
4. 保存。切换语言时该组件会自动刷新；打开之前隐藏的面板时也会刷新。

文本框过小时，可勾选组件的 Fit English To Rect，并设置 Minimum English Font Size。三选一名称和简介已启用此选项。字体仍在原有 Text / Font Library 中编辑；更换字体时应选择同时包含中英文字符的字体。

如果文字是画在 PNG 中（例如标题 Logo 或胜负图片），它属于图片而不是 Text，不会自动翻译。需要自行准备不同语言的图片，或把图片中的文字拆成可翻译的 Text。

## 程序入口

- GameLocalization.cs：加载 Resources 下的翻译表、查找翻译、切换语言、PlayerPrefs 保存。
- GameLocalizedText.cs：根据 Key 更新 Text、响应语言切换与面板启用。
- MobileBounceCanvasUI.Language.cs：右上角按钮、中央语言窗口、七种小鸡的翻译关联。
- MobileBounceCanvasUI.cs：三选一、开发者测试面板、胜负文案的接入。
- StartScreenClickAnywhere.cs：过滤语言按钮、弹窗操作产生的点击，避免误开始。
- GameFontLibrary.cs：保留字体/字号控制，避免覆盖翻译组件的内容。

存档 Key 为 Breakout.Language，0=中文，1=英文；不同电脑各自保存。新增更多语言时，需要扩展 GameLanguage、翻译条目字段和语言窗口按钮。
