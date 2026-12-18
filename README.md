# ABYSS · 黑墙

**Liang × ChatGPT**　/　Windows x64　/　2560 × 1440 · 60 fps

从一道红色闪电，到一句「Hi Liang」。露西在数据流中逐渐显形，六段绳结逆时针收束，露出已经打开的客户端。

[观看或下载完整转场预览](https://github.com/L1ang-cc/ABYSS/releases/download/v3.5.0/ABYSS-Preview-2K60.mp4) · [下载 Windows 便携版](https://github.com/L1ang-cc/ABYSS/releases/download/v3.5.0/ABYSS-v3.5.0-win-x64.zip) · [版本与校验值](https://github.com/L1ang-cc/ABYSS/releases/tag/v3.5.0)

## 启动

1. 确认电脑上已安装兼容的 Windows 客户端。此版本针对应用标识 `OpenAI.Codex_2p2nqsd0c76g0!App` 和进程名 `ChatGPT` 制作。其他客户端版本可能无法自动对齐。
2. 在 Releases 下载便携版 ZIP，完整解压到可写目录。保留 `Abyss.exe` 和 `Abyss-Motion-2K.mp4` 在同一文件夹。
3. 运行 `Abyss.exe`。可以为它创建桌面快捷方式。播放时按住左键拖动，按 Esc、空格或回车跳过。卸载时关闭窗口并删除解压目录及自建快捷方式。

这是独立的 WPF 启动器，不修改官方客户端。主动画来自视频，结尾由程序实时绘制，随客户端加载速度调整等待时间。预览使用示意页面，实际运行时显示自己的客户端。包含闪烁画面，光敏感用户请谨慎观看。

## 窗口与隐私

启动器读取客户端保存的窗口尺寸和界面控件状态，尝试将窗口对齐到动画下方。启动后会有一个位置记录进程，窗口关闭或隐藏后退出。运行目录下的 `LastStartup.txt` 和 `LastWindow.txt` 保存启动耗时和窗口位置。它们不随发行包分发。最大化、不同缩放比例或应用更新可能影响对齐。

## 从源码编译

在 Windows x64 上使用 .NET Framework 4.8 和 Windows PowerShell 运行 `.\build.ps1`。将发行包中的 `Abyss-Motion-2K.mp4` 放在生成的可执行文件旁。运行 `.\Abyss.exe --check` 可测试本机视频播放与转场。源码覆盖启动器及实时转场，预渲染动画以成品形式提供。

## 致谢

个人非官方作品。动画参考《赛博朋克：边缘行者》中的露西，使用了 KoalaOK 的 Lucy 动态壁纸素材。相关角色、图像和商标归各自权利人所有。本项目与 OpenAI、CD PROJEKT RED 及动画制作方无隶属或赞助关系。
