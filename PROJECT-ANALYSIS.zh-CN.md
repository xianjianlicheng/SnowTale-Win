# SnowTale 项目解读与 Windows 实现对照

## 原项目是怎样工作的

这不是网页或 Electron 应用。`package.json` 只提供 macOS 命令行启动/分发入口；主要程序由 Swift 编写，使用 Cocoa 管理窗口和菜单，使用 SpriteKit 绘图与动画。

| 源码 | 作用 | Windows 实现 |
|---|---|---|
| `Sources/main.swift`、`AppDelegate.swift` | 单实例、菜单、生命周期、设置控制、自启 | `Program.cs`、`SnowTaleApplicationContext.cs` |
| `ConfigAndStats.swift` | 参数、统计、Dock 几何追踪 | `SnowSettings.cs`、`DesktopNative.cs` |
| `SnowPhysics.swift`、`SnowScene.swift` | 雪粒、积雪高度图、窗口碰撞、雪球雪人物理 | `SnowOverlayForm.cs` |
| `SnowScene+Buddies.swift` | 六种伙伴绘图、行动状态与拖拽 | `SnowOverlayForm.Interactions.cs` |
| `SnowScene+Festive.swift` | 彩灯、树、清雪车、雪橇、礼物 | 两个 `SnowOverlayForm` partial 文件 |
| `Audio.swift` | 内置/本地音乐及合成铃声 | `HolidayAudio.cs` |
| `Screensaver.swift` | 透明窗口和木屋屏保 | `DesktopNative.cs`、`CabinScreensaver.cs` |
| `PanelUI.swift` | 设置界面 | `SettingsForm.cs` |

原版通过窗口/Dock 位置构建碰撞表，每一段积雪使用列高度图存储。雪片接触表面后增加对应列的雪量；雪球、伙伴、车和礼物使用独立状态和逐帧更新。节庆物体大多是程序化图形，不是现成 PNG 素材。

## Windows 路线

采用 C#/.NET 8、WinForms、GDI+ 和 Win32。每个显示器创建一个不抢焦点的置顶分层窗口。32 位预乘透明位图通过 `UpdateLayeredWindow` 合成，避免旧颜色键透明产生紫边。默认鼠标穿透，命中可交互对象时临时取消穿透。

Windows 任务栏代替 Dock；`EnumWindows` 和 DWM 可见框用于扫描应用窗口，过滤隐藏、最小化、cloaked、Shell 和自身窗口。顶部雪列具有遮挡掩码。移动窗口会平移附着雪球，快速移动触发散雪。

音乐使用 WPF `MediaPlayer`（在 WinForms 程序中运行），部署包携带 Windows Desktop Runtime。设置原子替换 JSON，单实例使用命名 Mutex，登录自启使用当前用户 Run 注册表键。

## 已修正的旧版问题

- 风速被错误乘以 150，导致正常滑块值就把雪吹走。
- 落地雪粒一直保持静止，运行久后不再产生新雪。
- 改音量等设置会清空积雪与摆件。
- 窗口调整大小后高度图列数不随之调整。
- 颜色键透明边缘不自然。
- 文档仍称 SDK 不存在，与当前环境不符。

## 验证边界

构建通过、零警告。发布目录中 `verification/results.txt` 记录 58 项自检，包括输入归一化、资源存在、伙伴数量同步、积雪保持、三雪球合成、硬着陆碎裂、碰撞/遮挡、清雪、礼物、降落伞、雪片重生、暂停，以及真实窗口渲染和 5 秒消息循环。

截图由真实表单/场景绘制输出；并非鼠标手工操作录像。桌面自动化插件连接失败，所以未声称完成鼠标拖抛、实际音频听感、多屏 DPI 或长期稳定性验收。功能实现覆盖不等于与 macOS 的行为完全相同。

## 第二轮源码对齐

新增 `BuddyArtwork.cs`、`PlowArtwork.cs`：逐项移植原 `makeBuddyNode` / `makeSnowplow` 的主体几何、颜色与装饰，保留原向上的局部坐标，通过绘图矩阵转成 Windows 坐标。`SnowOverlayForm.Stacks.cs` 实现上下球关系，采用原版 `stackTarget` 的横向容差与垂直范围、0.82 层间距系数；三层装饰保留真实球尺寸，支持拖底座和拆上层。

`SnowOverlayForm.Atmosphere.cs` 对齐彩灯配色、摆动关键帧与频率参数，并加入 18 秒首次 / 后续 20–36 秒间隔的流星。`GoldenSleigh.cs` 移植屏保金色雪橇几何，屏保加入 11 秒飞越和 15–22 秒后续间隔。统计增加日期和 2.5 秒保存周期，兼容上一版数组文件。

原 README 所称“窗口侧壁攀爬”与实际代码不一致：`attachBuddyToWall`、`stepBuddies` 使用 `size.width` 和屏幕边缘坐标。Windows v2 以实际源码为准，吸附在屏幕两侧，5.5–9.5 秒后跳离。

## 第三轮源码对齐（v3）

- `SantaArtwork.cs`：按 `makeReindeer(withSanta: true)` 移植圣诞老人毛皮外套、腰带金扣、脸与胡须、挥手、礼物袋、红金曲面雪橇、缰绳和四匹不同位置/缩放的驯鹿。加入双向 9 秒缓入缓出飞行，飞行高度为屏幕上方 10%–22%；礼物生成绑定飞行位置，按原公式随登场次数降低掉礼概率。
- `SnowOverlayForm.Events.cs`：红金大炮、0.50 秒装填、10.5 半径炮弹及按目标计算的抛物线。记录射手、避免自伤，使用线段距离避免高速穿过伙伴；命中树触发晃动，命中雪人拆散三层，命中伙伴惊跳。
- 圣诞树：每轮雪橇最多挂 3 件，9 件满载，0.65 秒后抖落；树随礼物平滑增长。连续三次点击产生扩散光环。掉落礼物标记为不可立即重新挂树，避免递归循环。
- `PrizeArtwork.cs`：伙伴开箱后展示泰迪熊、拐杖糖、金星或铃铛，并欢呼；奖励按时间清理。
- 雪球按拾取面积增长，连续推动前面的雪球，越过窗口边缘落下；球增长后重新计算接触间距，避免重叠。保留三层雪球关系。
- 改音量等无关设置不再重置雪粒位置；暂停、屏保/全屏避让或鼠标进入设置面板时释放拖动状态与鼠标捕获；窗口平移不再重复移动雪人上层，伙伴随承载窗口移动。
- 程序内部版本为 `3.0.0`，发布到独立 v3 目录。v1/v2 包保留。

## 尚未达到一模一样的地方

- 几何和主要行为以仓库 Swift 源码为依据，但 GDI+ 与 SpriteKit 的混色、柔光、抗锯齿和动作插值并不完全一致。雪橇和树的辉光、伙伴局部动作、炮口余烟、礼物造型仍存在简化。
- 玻璃后方铲雪车模糊遮挡、跨屏边界与混合 DPI、地面和任务栏间的独立积雪层尚未完全适配。
- 部分伙伴 AI、原版完整碰撞分支、粒子沉积和屏保室内光影尚未逐分支移植；设置面板仍为 Windows 选项卡布局，并非原 Bento 面板复刻。
- Windows 安全桌面、独占全屏和 macOS Dock 材质没有直接对应能力。
- 已验证的是 49 项模拟/渲染检查及完整程序启动退出，未做长时间稳定性、多屏混合 DPI、鼠标端到端操作及 macOS 对照录屏验收；无像素级完全一致的证据。

当前交付为“按源码继续对齐的 Windows v4 测试版”，不能标注 100% 等价。验证结果与绘图预览随发布包附带。

## 开发命令

```powershell
dotnet build .\WindowsApp\SnowTale.Windows.csproj -c Release
dotnet publish .\WindowsApp\SnowTale.Windows.csproj -c Release -r win-x64 --self-contained true -o .\dist\SnowTale-Windows-x64-v3
.\dist\SnowTale-Windows-x64-v3\SnowTale.Windows.exe --self-test
```

自检不写用户设置；完整程序烟雾测试会走正常统计保存路径。音乐本地导入和登录自启只在用户操作对应选项后生效。

## 第四轮：屏保视觉与生命周期

`CabinScreensaver.Atmosphere.cs` 对照 `Screensaver.swift` 的 buildWarmBokehAndFireGlow、buildCozySnowAndMotes 和 AuroraClockOverlayView，移植粒子数量、尺寸/速度区间、火光位置、九个光斑位置、时间频率、日期与倒计时规则。`WinterVisuals.cs` 提供径向光晕、六瓣雪晶、胶囊路径和可测试的时间函数。屏保音乐标题通过播放器只读回调获取。

新增暂停/恢复生命周期：屏保可停止桌面计时器，修改设置不再重启被挂起的动画；退出屏保不覆盖用户主动暂停状态。全屏隐藏时降频检查。原生计时器回调增加销毁状态保护。

验证：发布包 58 项自检及完整启动退出验证。屏保真实消息循环在当前环境 2 秒仅 15–18 次计时更新，说明视觉效果的 GDI+ 开销仍明显；未获得稳定高帧率证据。桌面测试 5 秒约 182 次更新。此为该环境短时测量，不能推广为其他硬件的性能保证。

视觉限制：径向渐变不是 SpriteKit 加法混合；Windows 胶囊仅半透明，无 macOS 背景模糊；字体、阴影、取色及动画插值不完全一致。保留前面列出的跨屏、任务栏独立积雪、伙伴 AI 与设置面板差异。

## 第五轮：参考双项目修正积雪动力学

参考源码：
- SnowTale `Sources/SnowScene.swift` 的 release（约 414 行）、surfaceUnderMouse/updateRolling（约 928 行）、roll/push（约 1020 行）、pollWindows（约 1425 行）。
- `D:/Downloads/WINTER_IS_COMING-main/WinterIsComing.swift` 的 release（约 581 行）、updateRolling（约 884 行）、roll/push（约 920 行）和 pollWindows（约 1084 行）。

新增 `SnowOverlayForm.SnowDynamics.cs`，将窗口生命周期变化与真实下落雪团连接。雪团记录来源句柄、释放高度、面积和速度；每帧按重力推进，碰撞使用跨帧高度判断及可见列掩码。来源窗口不接回自身释放的雪；目标窗口必须低于释放高度。释放面积在落地厚度上限和屏幕外清理之前保留。不同于原源码随机稀疏取样，此实现采用分层取样和面积权重，限制视觉粒子数同时保留雪量。容量耗尽时，移除/缩放窗口的旧雪堆排队，不合并到不相关位置。

滚球直接消费鼠标坐标差，匹配薄雪带和大球命中范围，持续选中活动球，按源码面积公式增长。窗口边缘将球置为 falling；底座和上层球关系继续保留。移除原先固定 22 像素才震落的门槛，以扫描时间间隔推导速度。

发布版本 5.0.0，75 项自检通过，17 项新增涵盖连续滚动、无雪不生成、停止不增长、球顶命中、边缘惯性、窗口移除释放、面积保持、下层堆积、微小移动释放、快速拖动惯性、缩放、雪人掉落、来源忽略及粒子容量排队。完整应用启动退出也通过。未声称实际鼠标操作外部应用窗口、多屏混合 DPI 或 macOS 逐帧完全等价已验收。

## V5.1：雪球渲染修复

新增 SnowballArtwork.cs，对照本地 WINTER_IS_COMING-main/WinterIsComing.swift 139–178 行的两张 128 像素纹理：圆形球体 + 独立雪点。此前 Windows 以四边形 PathGradientBrush 填充椭圆，渐变域与椭圆不一致，且缺少旋转纹理，无法表现滚动。现使用圆形 alpha 与两中心径向渐变，雪点层单独变换。每个球记录 RollAngle，滚动/拖动/飞行均按位移除以半径更新，堆叠雪人保持装饰方向。79 项自检通过；未声明跨平台像素完全一致。

## V5.2：铲雪逻辑与跳跃避让

新增 SnowOverlayForm.Plow.cs：移植右向左清扫、跨帧铲刃区间、waveMass 衰减/增长及宽高公式、边缘雪浪限制和倾泻；FallingSnow 新增 Discard 标志区分清扫粉雪与可沉积边缘雪团。伙伴避让依据源码的 62/24 阈值和 280 初速度，并适配 Windows 向下为正坐标及伙伴脚底坐标。新增同表面与腾空判定，避免上下不同窗口的伙伴误跳及逐帧重置跳跃。

90 项自检通过。关键行为测试包含清扫方向、跨过列而非邻域清除、雪浪质量增长、向前喷雪、落地不回填、同表面跳跃、腾空不重复跳、异表面不跳、边缘沉积雪团及车辆 0.72 秒离场。已看实际绘图预览；未声称 macOS 玻璃遮挡/淡出和鼠标端到端体验完全一致。

## V5.3：按用户反馈改为中性白雪

移除 SnowballArtwork 的原版蓝灰渐变，改为白 → 0.985 中性白 → 0.92 中性亮灰；独立雪点改浅灰。窗口/底部雪堆改不透明白色与 RGB 246 底色，铲前波浪白色、飞散雪团接近不透明白色，飘雪光晕和雪晶也去除偏色。保留透明抗锯齿/柔光，非纯色遮盖。91 项自检通过，新增像素级 RGB 相等和最低亮度断言；原有滚动帧差检查继续通过。此为有意遵循用户反馈的配色调整，不宣称与参考程序蓝灰光照像素一致。
