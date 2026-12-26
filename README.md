# FengBox · 枫工具箱

[YizFFeng](https://github.com/YizFFeng)　/　[实用工具](https://github.com/YizFFeng#实用工具) · [仅限非商业使用](LICENSE)

拖入一批照片就能压缩、改名或转换格式。工具箱共收录 61 项工具，轻量版可直接使用其中 36 项，另有 25 项音视频工具需要 FFmpeg 和 ffprobe。

[下载 Windows x64 轻量版](https://github.com/YizFFeng/FengBox/releases/latest) · [工具清单](#工具) · [源码构建](#源码构建)

![枫工具箱首页，左侧按用途分类，右侧可拖放文件和打开常用工具](docs/preview.png)

## 安装与运行

1. 安装 .NET 8 Desktop Runtime x64，下载 `FengBox-Lite.zip`，完整解压到新目录。
2. 保留目录内的 DLL，双击 `FengBox.exe`。v1.1.0 公开发行版仅提供便携包，程序未签名。
3. 需要音视频功能时，将自行取得的 `ffmpeg.exe` 和 `ffprobe.exe` 放在主程序旁。

设置保存在 `%LOCALAPPDATA%\FengBox`，删除便携目录不会清除设置。

## 开始使用

在设置中填写首页称呼并点击「保存设置」。留空或点击「恢复默认」后保存，首页会显示「欢迎使用 FengBox」。称呼仅保存在当前 Windows 用户的本机配置中。

- 在首页拖放文件、文件夹，或按 Ctrl+V 识别剪贴板内容。搜索支持名称、关键词和拼音首字母。单击工具标题旁的星标可切换收藏。首页展示前八项。
- Ctrl+K 回到首页搜索。运行期间可用 Ctrl+Alt+F 从其他应用唤起搜索，在设置中可换键或关闭。Esc 返回首页。切换页面会丢弃当前输入，先复制或保存结果。
- 后台一次执行一个批次，允许切换页面，任务中心显示最近一批结果。取消会在处理边界生效，不删除已导出的文件。图片和转码支持重试失败项。错误详情仅保存在运行内存中。操作历史保留最近 100 个任务摘要。
- 默认不监听剪贴板。可在剪贴板页手动开启，保留最近 30 条不超过 5 万字符的文本，退出后清空。该开关状态会保留到下次启动。
- 只处理可信的本地文件。先用副本测试，特别是网络驱动器、同步目录或可移动盘。请保留原始文件备份。

## 工具

1. 文件。批量重命名、分类整理、重复文件、大文件、空文件和目录、校验、文件夹对比、分割合并。文件夹扫描跳过部分系统、链接和无权限目录。预览后手动执行改名或移动，不覆盖现有文件。开启历史时，上次改名或分类可按原位置、大小和修改时间尝试撤销，未比对内容，记录中会包含完整路径。查重按大小和 SHA256 分组，需手选清理项目。回收站支持取决于驱动器。分割合并时将清单 .parts 和所有分卷放在同一目录，选清单合并。
2. 图片。压缩、格式转换、调整尺寸、像素坐标或比例裁剪、文字和图片水印、拼接、旋转翻转、信息、去除元数据、屏幕取色。静态图使用 JPG、PNG、WebP、BMP 或 ICO，动画和多层图标只处理第一帧。大图、超大拼接受内存限制。缩略预览仅供对比，切换格式或设置后以导出文件为准。JPG 和 WebP 可尝试限制体积。元数据清除不会处理画面里能看到的隐私内容。ICC 也可能被删除，色彩可能改变。
3. 文本。并排对比、按行整理、统计、多规则替换、大小写转换、编码转换、二维码。批量转码前选源编码，无法转换的内容会报错。二维码支持粘贴或拖入图片。
4. 开发。JSON 格式化与树状预览、时间戳、Base64、URL、UUID、进制、正则表达式。正则高亮前 500 项，输入上限 10 万字符。
5. 截图标注。框选屏幕后用画笔、矩形、箭头或文字标注，支持撤销和保存 PNG。另提供文本剪贴板、PDF 合并或按固定页数拆分、全局搜索。PDF 仅处理未加密、可导入的文档页面，不保证保留书签、交互表单或签名。

## 源码构建

使用 Windows x64、.NET 8 SDK，在项目目录运行 dotnet restore 和 dotnet build -c Release。使用 --test 参数运行自动测试时请从隔离的可写工作目录启动，测试会在当前目录生成界面截图、图标、日志及 sandbox 子目录。打包使用 PowerShell 7 和 WiX 4，执行 package.ps1。第三方组件为 Magick.NET、DiffPlex、ZXing.Net（Apache 2.0），ImageMagick、PDFsharp 和 Microsoft 运行库组件。许可文件见 notices。

## 音视频中心

- 15 项视频工具包括提取音频、格式转换、压缩、剪切、合并、视频转 GIF、GIF 转 MP4、移除音轨、替换音轨、截图、旋转翻转、倍速、水印、媒体信息和字幕。10 项音频工具包括转格式、剪切、合并、压缩、音量、响度标准化、淡入淡出、倍速、标签及封面、静音片段处理。
- 添加文件后，左上方下拉菜单可切换工具并保留列表。切换会重置导出参数。单击列表选中预览对象，开始处理会处理整个列表，合并按列表顺序执行。可重复添加同一文件。默认输出到首个输入文件旁的 FengBox 文件夹，不覆盖原件。
- 剪切时可在预览区域横向拖选、拖动时间轴再点设为起点和终点，或手动输入秒数、时:分:秒。终点 0 表示文件末尾。设置作用于整批文件。系统自带播放器用于试听，预览显示原文件，不模拟导出效果；格式支持取决于 Windows 解码环境。长录音波形需要时间生成。
- 默认选第一条主视频或音频轨道，输出音频一般为双声道。常规视频操作重新编码到 H.264 MP4，转换也支持 MOV、MKV、WebM、AVI。可检测 NVIDIA NVENC，默认 CPU。目标大小是估算值，硬件编码和质量设置可能影响体积。合并视频统一画面大小和 30 fps。GIF 转换建议使用短片段。软字幕支持从文本字幕轨导出 SRT 或外挂 SRT / ASS / SSA 写入 MKV 并设置偏移；不对图像字幕做 OCR。
- 音频输出支持 MP3、WAV、FLAC、AAC、M4A、OGG。高码率和低采样率的某些组合可能不兼容。倍速保持音调，响度使用单遍 loudnorm。静音处理用阈值缩短间隔，不能区分轻声讲话和背景噪声。标签编辑输出 MP3，可附加新封面。请保留原件并试听成品。
- 仅处理你有权使用的可信本地文件。当前版本无在线下载、上传或云转码功能。任务中心可以取消处理，已经完成的输出将保留。FFmpeg 的诊断有时是英文。

### 自行构建完整版与组件来源

使用 PowerShell 7，先 dotnet restore，执行 `./package.ps1 -Output <新的输出目录> -Wix <wix.exe 路径> -MediaKit <解压后的 ffmpeg-9.1-essentials_build 根目录>`。不提供 MediaKit 时只构建轻量版。
Full 使用独立进程调用未经修改的 Gyan FFmpeg 9.1 essentials Windows x64 发行版。FFmpeg 和 ffprobe 适用 GPL v3。Full 内含 notices/FFmpeg-GPLv3.txt、notices/FFmpeg-build.txt 与构建参数。
发行站 https://www.gyan.dev/ffmpeg/builds/ ，源码 https://github.com/FFmpeg/FFmpeg/commit/74e4393595 ，发行压缩包 SHA-256 为 b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd。公开分发前需另行准备对应完整源码及依赖与构建脚本。

## 许可与第三方组件

**© 2026 [jufeng121](https://github.com/YizFFeng) · [Personal NC-SA 1.0](LICENSE) · 未经书面许可禁止商用**

原创部分可免费用于非商业用途，允许学习、修改和免费分享。分发改版须保留署名、标明修改、公开完整对应源码并沿用相同许可。商业授权可通过本仓库联系作者。

Non-commercial use only. Credit the author, identify changes and publish corresponding source under the same terms when sharing modifications.

PDFsharp 6.2.4 与所用 Microsoft NuGet 库适用 MIT。Magick.NET、DiffPlex、ZXing.Net 适用 Apache-2.0。ImageMagick 及其他声明见 notices/。轻量版不含 FFmpeg，另行取得的 FFmpeg 按其构建许可使用。
