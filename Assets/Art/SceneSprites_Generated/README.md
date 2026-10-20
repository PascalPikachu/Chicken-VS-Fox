# 重新生成的手绘场景精灵

这套素材参考 `Assets/Art/Backgrounds/battle-background-painterly-v1.png` 的风格，使用 **imagegen 内置工具逐张重新绘制**，不是从原场景抠出的图。所有物体都要求完整轮廓，不保留原场景中的遮挡和截边。

## 16 张独立 PNG

- Trees：高松树、宽松树、小松树。
- Buildings：完整风车房，四片叶片、屋顶、墙体与底座。
- Bushes：圆灌木、横向灌木。
- Stones：石块、三颗卵石组成的装饰。
- Fences：完整木栅栏段。
- Props：藤编篮子、园艺铲。
- Plants：完整胡萝卜植株。
- Grass：独立草丛。
- Terrain：空菜地、场地地面、弯曲小路。

场景里重复的树、栅栏和胡萝卜可以用同一张素材多次摆放，不需要为每次出现生成不同的残片。

## Unity 使用方式

1. 在 Project 打开 `Assets/Art/SceneSprites_Generated`，进入分类文件夹。
2. 将 PNG 拖入场景，或赋给 Sprite Renderer 的 Sprite。
3. 已配置为 Sprite (2D and UI) / Single、RGBA 透明、无压缩、关闭 Mip Maps、不进行 NPOT 缩放。
4. 默认 **512 Pixels Per Unit**。只调整显示尺寸时，改 Transform Scale 或 Pixels Per Unit，不必重采样 PNG。
5. 装饰物枢轴放在可见主体底部附近，地形使用中心枢轴。透明画布边缘不会被当成物体脚底。

全部交付 PNG 保留生成工具输出的原始像素和分辨率，没有再缩放或从参考场景中裁切。重新绘制的像素自然不同于原图。

`Preview/contact-sheet.png` 仅用于总览；预览缩略图有缩放，请勿作为游戏精灵使用。

`generation-manifest.json` 记录每张素材的提示词、参考图和生成原文件位置；`validation.json` 记录尺寸与透明通道检查结果。

之前的 `SceneSprites_Handpainted` 抠图目录与 `Tools/extract_handpainted_scene.py` 已按要求删除。它们没有另外备份；原始场景图和现有游戏引用未更改。
