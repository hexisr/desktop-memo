# 桌面备忘录挂件（DeskMemo）

一张**贴在桌面上的半透明备忘卡片**：后台常驻、不进任务栏、点它没反应、右键改内容。
不是普通窗口程序——开机后在桌面角落一直躺着，随时扫一眼就知道还差什么没做。

![界面示意（示例数据）](preview.png)

> 上图为界面示意，任务内容为示例数据。

> 系统要求：Windows 10 / 11。运行 `dist\DeskMemo.exe` 不需要装 .NET SDK；只有从源码重新编译时才用到系统自带的 .NET Framework 4.x `csc.exe`。

## 基于什么 / 实现了什么

**基于**：Windows Win32 API（`UpdateLayeredWindow`、`WS_EX_LAYERED`、`WS_EX_TOOLWINDOW`）和 .NET Framework 4.x WinForms；不依赖第三方 UI 库、NuGet 包或安装框架。

**实现**：

- 桌面层半透明卡片：逐像素 alpha、圆角、可拖动、位置记忆，点击不抢焦点；
- 待办模型：重要性 / 截止时间 / 完成状态，`memos.json` 本地持久化并保留 `.bak`；
- 右键菜单编辑、托盘图标、开机自启、单实例唤醒；
- 一键安装：复制到 `%LOCALAPPDATA%`、写注册表启动项、建桌面快捷方式；
- `build.ps1` 用系统 `csc.exe` 直接编译，不需要 Visual Studio。

## 安装

双击 **`一键安装并启动.cmd`**（它会调用同目录的 `install.ps1`），依次做五件事：

| 步骤 | 动作 |
| --- | --- |
| 1 | 结束正在运行的旧实例 |
| 2 | 复制到 `%LOCALAPPDATA%\Programs\DeskMemo\DeskMemo.exe` |
| 3 | 迁移旧数据（如果别处已有 `data\memos.json`） |
| 4 | 写开机启动项 `HKCU\...\Run\DeskNote` 并**读回校验** |
| 5 | 创建桌面「桌面备忘录」快捷方式，然后后台启动 |

> 首次运行如遇「Windows 已保护你的电脑」→ 点 **更多信息 → 仍要运行**（未做数字签名）。

安装必须**在文件资源管理器里双击**执行：如果从聊天窗口/受管环境里直接点开程序，进程会继承
**低完整性令牌**，写注册表和「启动」文件夹都会被系统拒绝（程序会检测并明确提示）。

只想试一下：直接双击 `dist\DeskMemo.exe`，同样是后台启动。

## 卡片长什么样

- 顶部：`11月16日 星期一` + 右侧 `3 项待办` / `1 项逾期`
- 每行：重要性色点（红=高 / 橙=中 / 绿=低）+ 内容 + 截止时间
  - 逾期标红；今天到期标橙；已完成整行变灰并加删除线
- 默认只显示**未完成**的，按「截止时间从近到远 → 重要性」排序，最多 8 条，多余显示「还有 N 项…」
- 高度随内容自动伸缩，宽度固定 320（逻辑像素），位置记忆

## 怎么操作

| 操作 | 效果 |
| --- | --- |
| 左键**按住拖动** | 移动卡片（位置会记住，并夹在屏幕内） |
| 左键单击 | 什么也不做，也不会抢走当前程序的焦点 |
| **右键卡片** | 打开菜单 |
| 双击托盘图标 | 显示 / 隐藏卡片 |
| 再次双击程序图标 | 把已运行的卡片唤到最前 2 秒 |

**右键菜单**

- `编辑「…」` —— 内容 / 类型 / 重要性 / 截止时间（可设「无截止时间」）/ 已完成
- `标记为已完成`、`删除这条`、`新建备忘…`
- `显示已完成`、`外观`（透明度 60% / 78% / 90%，字号 小 / 中 / 大）
- `始终置顶显示` —— 勾上后盖在所有窗口之上
- `开机自动启动`、`隐藏到托盘`、`退出`

编辑框内：`Esc` 取消，`Ctrl+Enter` 或 `Ctrl+S` 保存。

## 显示层级

- **默认（桌面层）**：跟壁纸同一层，其他窗口会盖住它；回到桌面就看见，不会挡你干活、也不吃点击。
- **勾「始终置顶显示」**：任何窗口之上都看得见（会占住那一小块屏幕，可拖到角落）。

## 数据

| 运行方式 | 数据目录 |
| --- | --- |
| 安装版 | `%LOCALAPPDATA%\Programs\DeskMemo\data\` |
| 绿色版 | 与 `DeskMemo.exe` 同目录的 `data\` |

`memos.json` 存备忘，`settings.json` 存位置/透明度/字号/置顶。每次改动立刻落盘并保留 `.bak`。
`widget.log` 是启动自检日志（记录窗口坐标与渲染模式），排查问题时可看。

## 卸载

1. 右键卡片 → `退出`
2. 删除注册表项 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\DeskNote`
   （或托盘右键取消「开机自动启动」）
3. 删除桌面快捷方式与 `%LOCALAPPDATA%\Programs\DeskMemo`

## 自己编译

需要 Windows 自带的 .NET Framework 4.x `csc.exe`，无需 SDK：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

产物 `dist\DeskMemo.exe`（约 80 KB，单文件，无第三方依赖）。

## 代码结构

```
desktop-memo/
├─ 一键安装并启动.cmd      # 调 install.ps1
├─ install.ps1             # 复制 / 迁移数据 / 写启动项 / 建快捷方式 / 启动
├─ dist\DeskMemo.exe       # 程序本体（绿色版）
├─ preview.png             # 界面示意（示例数据）
├─ build.ps1               # 编译脚本
├─ app.manifest            # DPI 感知 / 权限声明
├─ app.ico                 # 图标（程序自己生成）
└─ src/
   ├─ WidgetForm.cs        # 桌面卡片：分层透明渲染、命中测试、拖动、右键菜单、托盘、到期提醒
   ├─ EditorForm.cs        # 编辑弹窗
   ├─ Controls.cs          # 自绘控件：圆角按钮、输入框、类型下拉、重要性下拉
   ├─ Theme.cs             # 配色、字体、圆角路径、时间格式化
   ├─ Model.cs             # Memo / 设置模型、JSON 存储、开机自启
   ├─ Native.cs            # Win32：UpdateLayeredWindow、权限检测、SetWindowPos
   └─ IconWriter.cs        # 生成多尺寸 .ico
```

## 实现要点

- **半透明**：窗口加 `WS_EX_LAYERED`，每帧把卡片画进 32bpp 位图 → 预乘 alpha →
  `UpdateLayeredWindow`。圆角和文字保持清晰，背景逐像素透明（不是整窗 `Opacity`，那样字会发灰）。
  若 `UpdateLayeredWindow` 失败，自动降级为整窗半透明 + 普通绘制，保证看得见。
- **点它没反应**：`WM_MOUSEACTIVATE` 返回 `MA_NOACTIVATE`，点击不激活窗口，不抢焦点。
- **不进任务栏 / Alt+Tab**：`WS_EX_TOOLWINDOW` + `ShowInTaskbar=false`。
- **贴桌面**：`SetWindowPos(HWND_BOTTOM)`；勾选置顶时改走 `HWND_TOPMOST`。
- **单实例**：互斥量 + 命名事件；第二次启动会发信号唤醒第一个实例。

## 常见问题

**看不见卡片？**
挂件可能在别的窗口后面（桌面层被盖住）：最小化窗口，或右键勾「始终置顶显示」。
若托盘有图标但卡片不在，双击托盘图标；若任务管理器里没有 `DeskMemo.exe`，说明没在运行。

**开机没自动启动？**
任务管理器 →「启动应用」里看 `DeskNote` 是否被禁用；或托盘右键重新勾选「开机自动启动」。
注册表项应形如 `"C:\Users\<你>\AppData\Local\Programs\DeskMemo\DeskMemo.exe"`。

**点「开机自动启动」提示受限权限？**
说明程序是从受管/聊天环境里被点开的（低完整性令牌）。退出后从资源管理器重新双击即可，或直接跑
`一键安装并启动.cmd`。

**资源占用？**
后台常驻，内存约 20~30 MB；只在内容变化或 20 秒定时刷新时重绘一次卡片。

## 目录结构

```
src/                  C# 源码（WinForms + Win32 分层窗口）
build.ps1             用系统 csc.exe 编译到 dist\DeskMemo.exe
install.ps1           安装到 %LOCALAPPDATA%、写开机启动、建快捷方式
一键安装并启动.cmd     双击入口
dist/DeskMemo.exe     已编译版本
preview.png           界面示意（示例数据）
```

## 引用与第三方

- Win32 分层窗口 / `UpdateLayeredWindow`：Microsoft Win32 API 文档
  <https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-updatelayeredwindow>。
- .NET Framework 4.x：Windows 自带运行时；仓库不打包运行时。
- 其余代码为本项目独立实现；没有引入第三方 NuGet 包或 UI 库。

## License

MIT

