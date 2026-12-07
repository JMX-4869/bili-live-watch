# B站开播监视器（小界面版）

填一个 UID，它就一直帮你盯着；**一旦开播，自动用哔哩哔哩电脑客户端打开他的直播间**（不是浏览器、不是网页），同时弹提示。

- 绿色免安装：单个 `BiliLiveWatch.exe`，双击就用，不需要 Python / Node / .NET 安装包
- 不需要登录、不需要 Cookie，只查公开的开播接口
- 已经在看这个直播间时不会重复打开
- 关窗口 = 收进托盘继续监视；要真正退出点界面右下角「退出」或托盘菜单

---

## 一、怎么用

1. 双击 **`BiliLiveWatch.exe`**
2. 「主播 UID」填他个人空间地址里的那串数字（例：`507316149`）
3. 点 **开始监视**

界面上的东西都在这：

| 位置 | 作用 |
| --- | --- |
| 主播 UID | 要盯的主播，支持直接粘贴空间/直播间链接（自动取数字） |
| 客户端路径 | `哔哩哔哩.exe` 的位置，默认 `D:\bilibili\哔哩哔哩.exe`，可点「浏览」改 |
| 查询间隔 | 默认 20 秒（最低 5 秒，别太频繁，容易被风控） |
| 开播弹提示 | 开播时弹系统气泡 |
| 只提示不打开 | 勾上就只提醒，不碰客户端 |
| 开机自启 | 勾上就注册登录自启（任务名 `BiliLiveWatch`） |
| 开始监视 / 停止监视 | 开关轮询 |
| 查一次 | 立刻查一次，用来确认 UID 填对没有 |
| 测试打开 | 验证「打开直播间」这条通道通不通 |
| 复制直播间链接 | 复制 `https://live.bilibili.com/房间号` |
| 运行日志 | 每一步都写在这，也存到 `watch.log` |

右下角：保存配置 / 打开配置文件 / 注册开机自启 / 退出。

---

## 二、配置存在哪

**不生成任何文件**，一个 EXE 就够了。设置存在注册表：

```
HKEY_CURRENT_USER\Software\BiliLiveWatch
  uid / interval / clientExe / debugPort
  toast / notifyOnly / autoStart / autoMonitor / logFile
```

界面改完自动写回。想备份或换机，点右下角 **导出配置**，存成 `.ini` 留档（
`config.example.ini` 就是导出格式的示例）。

运行日志**默认不落盘**，只在界面里显示；需要留证时点 **日志：关/开** 切到开，
写到 `%APPDATA%\BiliLiveWatch\watch.log`（512 KB 自动轮转，只留一份上一代）。

| 键 | 说明 |
| --- | --- |
| `uid` | 要监视的主播 UID |
| `interval` | 查询间隔秒数，最低 5 |
| `clientExe` | 客户端主程序路径 |
| `debugPort` | 本地调试端口，默认 9333 |
| `toast` / `notifyOnly` | 弹提示 / 只提示不打开 |
| `autoStart` / `autoMonitor` | 开机自启 / 启动后自动开始监视 |
| `logFile` | 是否写 watch.log（默认 0） |

---

## 三、几个必须知道的行为

**1. 客户端需要带调试端口启动。**
这个版本的电脑客户端**不认 `bilipc://live/<房间号>` 深链接**（实测只会跳到"直播分区首页"），所以程序走的是客户端自己的内部通道：让它自己调 `window/openLiveRoomWindow` 开直播间窗口。
因此客户端要以 `--remote-debugging-port=9333` 启动（端口只监听本机）。程序会自动这么启；**如果客户端已经在跑但没带这个参数，程序会先退出它再重新拉起一次**（登录、历史、收藏都在，只是窗口重开）。这是预期行为。

**2. 不会弹浏览器。**
只有你把 `openMode` 相关的行为改成别的才会用浏览器，本版本没有这个开关；想完全不碰客户端就勾「只提示不打开」。

**3. UID 和房间号不是一个东西。**
填错 UID 时「查一次」会直接告诉你"这个 UID 查不到直播间"。UID 是个人空间地址里的数字。

**4. 客户端大版本更新后可能失效。**
内部接口名来自当前版本客户端自己的代码。真失效了「测试打开」会失败，那时可以改用房间号到浏览器兜底，或者等程序适配。

**5. 关门不等于退出。**
点右上角 ✕ 只是收进托盘继续监视；真退出用界面右下角「退出」或托盘右键。

---

## 三·五、让它一直跑

| 场景 | 怎么做 |
| --- | --- |
| 开机自动运行 | 勾上「开机自启」（已注册任务 `BiliLiveWatch`，登录后以 `--minimized` 启动，进托盘） |
| 启动后自动开始监视 | `config.ini` 里 `autoMonitor=1`（默认开）。没有它，开机自启只会进托盘、不监视 |
| 崩溃自动拉起 | 任务已设 `RestartCount=3` / 每 1 分钟 |
| 手动启动 | 桌面「B站开播监视器」快捷方式 |
| 防重复 | 单实例锁：已经在跑时再双击只会提示，不会开第二个 |

`autoMonitor=0` 则每次启动都等你手动点「开始监视」。

---

## 四、文件说明

分发只需要 **`BiliLiveWatch.exe`** 一个文件 —— 配置在注册表，日志默认不写盘。

| 路径 | 说明 |
| --- | --- |
| `BiliLiveWatch.exe` | 主程序（双击运行，96 KB） |
| `src/Core.cs`、`src/Ui.cs` | 源码（用 Windows 自带 csc 编译，见下） |
| `app.ico` | 程序图标（16~256 九种尺寸，编译时打进 EXE） |
| `config.example.ini` | 导出格式示例 |
| `tools/make_icon.ps1` | 重新生成图标 |

运行时可选的落盘位置（默认关）：`%APPDATA%\BiliLiveWatch\watch.log`。

重新编译（可选，Windows 自带编译器，无需装 SDK）：

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ `
  /win32icon:app.ico /out:BiliLiveWatch.exe `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Core.cs src\Ui.cs
```

换图标：改 `tools\make_icon.ps1` 后重跑，再按上面命令带上 `/win32icon:app.ico` 编译。

命令行自检（不开界面）：

```powershell
.\BiliLiveWatch.exe --selftest     # 查配置、客户端、端口、开播状态
.\BiliLiveWatch.exe --open-test    # 再额外真的打开一次直播间，验证通道
```
