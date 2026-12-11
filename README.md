# PTAPaste

PTAPaste 是一个 Windows 桌面工具，通过 Selenium 模拟键盘输入，把本地代码逐行写入 PTA 在线评测平台的答题编辑器，从而绕过网页的粘贴限制。

## 构建与运行

安装 .NET 9 SDK 和 Google Chrome，然后在项目根目录打开 PowerShell，运行以下命令构建并启动桌面版。

```powershell
dotnet run --project PTAPaste.Desktop -c Release
```

只需构建时，运行 `dotnet build PTAPaste.Desktop -c Release`。

## 使用

1. 启动带调试端口的 Chrome。Chrome 136 及以上版本需要专用数据目录，可在 PowerShell 中运行以下命令（按实际安装位置调整路径）。较早版本可直接点击工具中的「启动Chrome」。

   ```powershell
   & "$env:ProgramFiles\Google\Chrome\Application\chrome.exe" --remote-debugging-port=1234 --user-data-dir="$env:LOCALAPPDATA\PTAPaste\Chrome"
   ```

2. 在新打开的 Chrome 窗口中登录 PTA，打开目标题目的答题页，然后回到 PTAPaste 点击「连接」。
3. 将代码粘贴到工具的编辑区，点击「输入（代码框）」；也可以点击「输入（文件）」直接选择源文件。两种方式都会**清空网页编辑器已有内容**，再逐行输入代码。
4. 回到 PTA 核对代码和缩进，确认后手动提交。

## 注意

本项目创建于 2025 年 11 月，PTA 可能在未来更新中改变网页结构或限制，导致本工具失效。

## 许可证

PTAPaste 遵循 MIT 许可证，详情请参阅 [LICENSE](LICENSE) 文件。使用本工具时请遵守 PTA 的使用条款和相关法律法规，本项目不对因使用本工具而产生的任何后果负责。