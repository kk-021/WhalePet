<div align="center">

# 大肥鱼 · WhalePet

<img src="docs/hello.png" alt="蓝发小鲸鱼挥手眨眼，被摸头后闭眼微笑，头顶飘出爱心" width="295">

**一只会在桌面上散步、打盹和追星星的小鲸鱼。**

[**下载 Windows x64 版**](https://github.com/kk-021/WhalePet/releases/latest/download/WhalePet-Windows-x64.zip)　·　[15 秒动作预览](docs/WhalePet.mp4)　·　[版本记录](https://github.com/kk-021/WhalePet/releases)

A little whale for your Windows desktop. Pet her head, drag her around, or pop a star bubble.

</div>

## 把她带到桌面上

1. 在 [Releases](https://github.com/kk-021/WhalePet/releases/latest) 下载 `WhalePet-Windows-x64.zip`。
2. 解压到一个可以写入的文件夹，双击 **大肥鱼.exe**。第一次见面，她会在主屏幕右下角招手。
3. 试试右键选「吹个星星泡泡」，等她看向小星星时，轻轻点破泡泡。

适用于 64 位 Windows 10 / 11，运行环境为 .NET Framework 4.8。桌宠可以离线运行，无需安装 Blender。预览视频中的海面仅用于演示，实际窗口背景透明。

<p align="center">
  <img src="docs/bubble.png" alt="她正看着泡泡里的星星" width="31%">
  <img src="docs/pat.png" alt="摸摸头就会冒出小爱心" width="31%">
  <img src="docs/sleep.png" alt="歪着脑袋打盹" width="31%">
</p>

## 和她相处

| 你的动作 | 她的反应 |
| --- | --- |
| 在她附近移动鼠标 | 空闲时转头看你 |
| 轻点头发或脸颊 | 闭眼微笑，冒出爱心 |
| 点一下裙子 | 挥手、眨眼 |
| 双击角色或点尾尖 | 原地跳起来 |
| 按住左键拖动 | 晃着脚丫跟你走，也可以跨屏 |
| 在她身上滚动滚轮 | 调整大小，右键菜单也有六档尺寸 |
| 右键选「睡一会儿」 | 一直睡到你轻点她。自己打盹时，她会自然醒来 |

**想专心工作**时，取消「自由走动」和「自主玩耍和打盹」，她就会安静地待在原地。打开「鼠标穿透」后，可以点击她身后的窗口。

**找不到她**时，点一下任务栏托盘里的小鲸鱼，或者再双击一次 EXE。她会回到主屏幕右下角，恢复鼠标互动。右键角色或托盘图标，选择「退出大肥鱼」即可关闭。

位置、大小和行为偏好保存在程序旁的 `大肥鱼.ini`。程序不添加开机启动项。[完整使用说明](docs/使用说明.txt)

## 从源码运行

在 Windows 下打开项目根目录，用 PowerShell 执行以下命令。构建使用 .NET Framework 自带的 C# 编译器和仓库内的 PNG，离线即可完成。

```powershell
.\build.ps1 -Test
.\Build\大肥鱼.exe
```

`-Test` 会检查动画解码、动作切换、鼠标命中区域、屏幕边界、缩放和模拟 50 分钟的自主活动。打包便携版时，在测试通过后运行 `python .\Tools\package.py`，生成的 ZIP 和 SHA-256 校验值位于 `Release` 目录。

| 文件 | 用途 |
| --- | --- |
| [Source/Life.cs](Source/Life.cs) | 管理动作、视线、步幅、入睡和唤醒时机 |
| [Source/Desktop.cs](Source/Desktop.cs) | 负责桌面窗口、托盘菜单、拖动和多显示器切换 |
| [Source/Art.cs](Source/Art.cs) 和 [Layer.cs](Source/Layer.cs) | 按需解码动作帧，绘制透明窗口、星星泡泡和爱心 |
| [Assets](Assets) 和 [Tools/pack.ps1](Tools/pack.ps1) | 把 316 帧角色动画、小星星和六种图标尺寸嵌入 EXE |
| [Source/Demo.cs](Source/Demo.cs) 和 [Tools/reel.py](Tools/reel.py) | 用同一套绘制代码导出预览动画，无需录制用户桌面 |

角色动作由 Blender 骨骼模型预先渲染。仓库包含编译所需的透明动画帧，原始 Blender 工程未随附。如需重新生成演示视频，可先运行 `.\build.ps1 -Reel`，再用 Blender 5.3 执行 `blender -b --factory-startup --python Tools/reel.py`。

## 反馈和使用范围

遇到问题可以[提交 Issue](https://github.com/kk-021/WhalePet/issues)，写明 Windows 版本、显示缩放比例和复现步骤。请先遮住截图里的私人信息。

当前版本未附开源许可证。如需在其他项目中使用代码、角色或动画，欢迎先通过 Issue 联系。
