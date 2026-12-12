# ❄︎ SnowTale-Win

![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011-blue?logo=windows)
![Architecture](https://img.shields.io/badge/Arch-x64-brightgreen)
![Tech](https://img.shields.io/badge/Built%20With-C%23%20%2B%20.NET%208-purple?logo=dotnet)
![Version](https://img.shields.io/github/v/release/xianjianlicheng/SnowTale-Win)
![License](https://img.shields.io/badge/License-MIT-lightgrey)

为你的 Windows 桌面带来一场温暖、可交互、全年无休的冬日圣诞大雪。

无需复杂配置——雪花在桌面轻盈飘落，在应用窗口顶部与任务栏上缓缓堆积；你可以用鼠标滚雪球、堆雪人、拖拽抛起可爱的圣诞桌面伙伴，看圣诞老人乘驯鹿雪橇飞过夜空撒下礼物，再让四款不同涂装的铲雪车驶过屏幕、清理积雪。

---

## ⚠️ 测试说明

当前版本为 **v5.5.0 Windows x64 原生便携测试版**，面向 Windows 10 / 11。

已通过 96 项自检及完整程序启动、退出验证。多显示器、混合 DPI、不同任务栏布局、音频设备兼容和长期运行仍需更多实机测试。如遇问题，欢迎通过 [Issues](https://github.com/xianjianlicheng/SnowTale-Win/issues) 反馈系统版本、复现步骤与异常日志。

本项目为 Windows 原生重实现，主要功能已有可运行实现；部分物理系数、局部动画、界面与屏保光影仍有差异，尚未达到原版的逐像素或全部行为一致。当前测试环境中木屋屏保帧率较低，仍有性能优化空间。

---

## ✨ 核心特性

- **冬日飘雪与实时天气调节**
  - 柔光雪粒与六瓣雪晶交织，搭配桌面流星和节庆氛围。
  - 下雪强度（40–950）、雪花大小、左右风向与积雪厚度均可实时调节。
  - 积雪、雪球与清扫雪浪以白色为主，保留轻微中性阴影和滚动纹理。
- **物理积雪与多窗口交互**
  - 支持应用窗口顶部、任务栏与屏幕底部积雪，窗口和任务栏积雪可分别开关。
  - 鼠标横向划过积雪即可滚出圆形雪球；雪球随移动旋转，拾取沿途积雪逐渐长大。
  - 雪球与雪人支持拖拽、抛出和下落；三颗雪球从上方逐层叠放，可合成小雪人。
  - 拖动、关闭或最小化窗口时，顶部积雪会失去支撑、散落到更低的窗口或地面。
- **6 位圣诞桌面伙伴（Desktop Pets）**
  - 小狗、企鹅、麋鹿、姜饼人、北极熊、小精灵，每类可自由设置 0–3 只。
  - 支持拖拽抛出、降落伞、屏幕边缘攀爬、云梯和点击发射雪球大炮。
  - 铲雪车靠近同一表面的伙伴时，伙伴会跳起避让。
- **4 款涂装铲雪车**
  - 提供经典黄、圣诞红、姜饼糖、冰晶雪四种涂装。
  - 支持速度调节、手动出车、1 / 3 / 5 / 10 分钟定时与积雪满载自动出车。
  - 铲刃沿路清理积雪，形成逐渐增大的雪浪与飞溅雪粉；雪粉受重力、水平阻力和风影响，相对行进中的车辆呈现后飘效果。
- **驯鹿雪橇、圣诞树、彩灯与木屋屏保**
  - 四组配色的呼吸圣诞彩灯，支持呼吸速度调节。
  - 可拖动、增减的圣诞树，支持接收礼物、点击掉落礼物与满载抖落。
  - 圣诞老人与四只驯鹿雪橇可手动或定时出发，沿途抛撒礼物，并搭配铃声音效。
  - 内置圣诞八音盒：五首圣诞曲目，支持导入本地 MP3 / M4A / WAV、切歌、随机播放和音量调节。
  - 温馨木屋屏保包含动态雪、时钟与圣诞倒计时，支持手动或空闲触发。

---

## 📦 下载与安装

### 方式一：下载 Windows 便携包（推荐）

1. 前往 [Releases](https://github.com/xianjianlicheng/SnowTale-Win/releases/latest)，下载最新的 **SnowTale-Windows-x64-v5.5.zip**。
2. 将 ZIP **完整解压**到一个固定文件夹。
3. 双击 **SnowTale.Windows.exe** 即可运行。

无需另外安装 .NET，无需管理员权限。请保留解压后的资源文件及目录结构。

升级时，请先从系统托盘退出旧版本，再解压并运行新版本。设置会沿用原目录；如开启了登录自启，请在新版中关闭后重新启用，以更新程序路径。

### 方式二：从源码编译构建

需要安装 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)，在 Windows PowerShell 中运行：

```powershell
# 1. 获取源码
git clone https://github.com/xianjianlicheng/SnowTale-Win.git
cd SnowTale-Win

# 2. 编译
dotnet build SnowTale.Windows.csproj -c Release

# 3. 发布包含 .NET 运行时的 Windows x64 便携版
dotnet publish SnowTale.Windows.csproj -c Release -r win-x64 --self-contained true -o publish

# 4. 运行
.\publish\SnowTale.Windows.exe
```

---

## 🕹️ 使用说明

运行后，Windows 系统托盘会出现常驻雪花图标 **❄︎**：

- **点击雪花图标**：打开设置面板，调节天气、雪球、铲雪车、彩灯、圣诞树、桌面伙伴、音乐和屏保。
- **关闭设置面板**：程序仍在后台运行；托盘右键选择“退出 SnowTale”可完全退出。
- **滚雪球与堆雪人**：等待窗口上积雪后，沿窗口顶边横向划动鼠标；拖动雪球可抛出，从上方逐层摆放三颗雪球即可堆成雪人。拖动底座带动整体，拖上层可拆开；Shift 可辅助选中积雪。
- **登录自启**：在面板中开启，默认关闭。
- **全屏避让 / 省电模式**：可自动避让全屏窗口，或降低动画更新频率。
- **退出屏保**：移动鼠标或按键。
- **完全离线、零遥测**：应用不包含联网请求、账号注册或遥测功能。

设置与运行数据保存在：

```text
%LOCALAPPDATA%\SnowTale\settings.json   # 用户设置
%LOCALAPPDATA%\SnowTale\stats.json      # 每日落雪及累计雪人、清扫统计
%LOCALAPPDATA%\SnowTale\error.log       # 异常日志
```

移除程序时，先关闭登录自启并退出程序，再删除便携文件夹即可。本地导入音乐仅记录原文件路径，不复制音乐文件。

### 自检与启动参数

```powershell
# 执行自检，结果写入软件目录下的 verification 文件夹
.\SnowTale.Windows.exe --self-test

# 启动时打开设置面板
.\SnowTale.Windows.exe --settings

# 启动完整托盘程序与设置，约 6 秒后自动退出
.\SnowTale.Windows.exe --smoke-test
```

全屏避让依据前台窗口几何范围判断，无边框最大化窗口也可能触发；UAC 安全桌面与独占全屏不支持覆盖。

---

## 📁 目录结构

```text
.
├── Program.cs                         # 应用入口、单实例与启动参数
├── SnowTaleApplicationContext.cs       # 系统托盘与应用生命周期
├── SettingsForm.cs                     # 设置面板
├── SnowSettings.cs                     # 设置与统计
├── DesktopNative.cs                    # Windows 窗口与桌面接口
├── SnowOverlayForm.cs                  # 桌面覆盖层与动画循环
├── SnowOverlayForm.SnowDynamics.cs     # 雪球、重力雪团与窗口掉雪
├── SnowOverlayForm.Stacks.cs           # 雪球堆叠与雪人
├── SnowOverlayForm.Plow.cs             # 铲雪车、雪浪与清扫粒子
├── SnowOverlayForm.Interactions.cs     # 鼠标交互与伙伴互动
├── SnowOverlayForm.Events.cs           # 节庆事件
├── SnowOverlayForm.Atmosphere.cs       # 桌面氛围效果
├── *Artwork.cs / WinterVisuals.cs      # 伙伴、雪球、雪橇等程序化绘图
├── CabinScreensaver*.cs                # 木屋屏保与光影
├── HolidayAudio.cs                     # 内置音乐、本地音乐与铃声
├── SelfTest*.cs                        # 自检与验证
├── assets/
│   ├── screensaver_bg.jpg              # 木屋屏保背景
│   └── music/                          # 五首内置圣诞曲目
├── SnowTale.Windows.csproj             # .NET 8 Windows 项目
├── SnowTale.ico                        # 应用图标
├── app.manifest                        # Windows 应用清单
├── PROJECT-ANALYSIS.zh-CN.md            # 项目解读与功能对照
├── THIRD-PARTY-NOTICES.txt              # 第三方资源说明
├── LICENSE
└── README.md
```

---

## 📜 开源协议与鸣谢

- 本项目基于 [MIT License](LICENSE) 开源。
- 灵感来源于开源项目 [https://github.com/zeyu-snowtale/SnowTale](https://github.com/zeyu-snowtale/SnowTale)。
- 内置五首圣诞原声曲目（*We Wish You a Merry Christmas*、*Jingle Bells*、*Deck the Halls B*、*Silent Night*、*Dance of the Sugar Plum Fairies*）由 **Kevin MacLeod**（[incompetech.com](https://incompetech.com/)）创作，基于 **Creative Commons Attribution 4.0（CC BY 4.0）** 许可使用。
- 第三方资源与背景图片来源说明见 [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt)；木屋背景图片的独立作者与许可尚未在原项目中明确。
