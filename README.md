# 砚舟 · AuthorDesk

在本机阅读和修改中英文 LaTeX 论文。作者、编辑器和写作助手共用同一个项目目录。无需注册 AuthorDesk 账号或配置 API 密钥。

## Windows 快速开始

1. 在仓库的 Releases 页面下载 AuthorDesk-Windows-0.5.0.zip，解压后双击 AuthorDesk.exe。
2. 选择可信的论文项目根目录，其中应包含 main.tex、thesis.tex 或 05_构建/thesis/main.tex。也可以把文件夹拖到启动器上。
3. 点正文段落直接修改。停笔约一秒或切换段落时自动写回，右侧在本地 XeLaTeX 编译完成后刷新。第一次试用建议先打开 example 的副本。
4. 下次启动时恢复上次目录和章节。切换项目可把新目录拖到启动器上。

启动器需要 64 位 Windows、.NET Framework 4.8 和 XeLaTeX。将 xelatex.exe 所在目录加入 PATH 或通过 AUTHORDESK_XELATEX 指定完整路径。缓存优先放在 D:\AuthorDesk\Live，无 D 盘时使用程序目录下的 Live。启动器未签名。

只想体验界面时，可用 Edge 或 Chrome 打开 AuthorDesk.html 并选择样稿。单独使用 HTML 不能运行 XeLaTeX，浏览器也可能要求重新授权文件夹。

## 修改对照

点“修改对照”查看批注、修改前原文与磁盘当前稿。相同位置的连续保存按 15 分钟间隔折叠，展开保存历史可读各次意见。浅红为旧文变化，浅绿为新文变化。有变化不代表意见已落实。按原行号定位时请核实段落。外部修改后点“刷新当前稿”。桌面版支持毕业论文项目 03_图表 下不超过 5.4 MB 的同名 PNG 预览，优先查找与原始 TeX 相符的改前备份。

## 与写作助手协作

选中段落后选择“交给 AI”，写下要求并保存。在“交接与审阅”复制交接内容，粘贴到能访问该工程的 Codex 会话。回到界面检查回稿，逐条接受或退回。切换会话可生成短摘要。应用不会自行调用云模型，交接给外部服务的内容按该服务的规则处理。

## 数据与限制

- 本地服务仅监听回环地址。仅打开自己信任的 TeX 工程。备份、手改记录和批注保存在工程的 AuthorDesk 或 06_过程记录/作者手改/AuthorDesk 目录。公开论文工程时请排除这些记录。
- 当前为预览版。支持 UTF-8 源文件、常见 input/include 和单行段落编辑。复杂宏可能无法完整还原。发现并发改动会停止写回，请避免多实例编辑。
- 本地预览仅执行一次 XeLaTeX，正式交付仍需使用原项目构建流程检查参考文献和交叉引用。尚不支持自动跳转 PDF 修改位置。

## 构建

在仓库根目录用 Windows PowerShell 运行以下命令。产物保存在 dist 目录。

~~~powershell
.\build.ps1
~~~

PDF 预览使用 Mozilla PDF.js，许可文件见 [PDFJS-LICENSE.txt](vendor/PDFJS-LICENSE.txt)。
