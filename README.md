# PanelTheme Windows 2.0.1

给 Windows 11 x64 上的微软商店版 Codex 换浅色界面。双击启动，无控制台、无需选模式。通过商店入口保留程序包身份，兼容 Skydive。支持任务栏分组、托盘菜单和两类会话的模型别名。

独立的非官方本地主题。不会切换服务、账号、计费或模型。部分侧栏按钮仅作装饰。启动期间会开放随机的 127.0.0.1 调试端口，本机程序可能读取或控制会话。请只在可信电脑使用，保存工作后再退出。

## 安装或从 1.0 升级

1. 在商店版 Codex 完成登录。保存任务，从原生系统托盘完全退出 Codex 和旧启动器。
2. 在 [最新 Release](https://github.com/HEX919/PanelTheme-Windows/releases/latest) 下载 PanelTheme-Windows-v2.0.1-x64.zip，全部解压到本地可写目录。升级时将原来的 avatar.png 复制到新目录。
3. 双击 PanelTheme.exe。默认使用通用名称和渐变图标。只放头像也能用，改配置后需完全退出再启动。

## 如何改成豆包风格

1. 准备一张有权使用的正方形头像。可到[豆包官网](https://www.doubao.com/chat/)辨认图案。因版权和品牌授权限制，项目不提供或自动下载豆包头像。若素材是 WebP 或 JPG，用画图另存为 PNG，不能只改后缀。建议 512 × 512，最长边不超过 4096，文件不超过 3,000,000 字节。
2. 打开资源管理器的“查看 → 显示 → 文件扩展名”。把头像命名为 avatar.png，放在 PanelTheme.exe 旁边。
3. 在同目录复制 config.doubao.example.json，副本改名为 config.json。也可以用记事本按 UTF-8 保存以下内容，注意不要多出 .txt。

~~~json
{
  "appName": "豆包",
  "workName": "豆包工作",
  "assistantName": "豆宝",
  "modelPrefix": "豆包",
  "welcome": "豆包工作，让 AI 帮你干活",
  "avatar": "avatar.png"
}
~~~

4. 确认同一文件夹有 PanelTheme.exe、config.json、avatar.png。双击 EXE，左上角应显示“豆包工作”或“豆包”，dot 显示为“豆宝”。普通聊天的 6.3 Astra 和工作模式的 GPT-6.3 Astra 都应显示“豆包 6.3 群星”。首页、侧栏、浮动头像和系统图标共用一张图，窄窗口可能隐藏浮动头像。
5. 自定义时可省略任意字段。名称最长 24 字符，支持中文、字母、数字、空格和常用分隔符。头像只填同目录的 PNG 文件名。删掉 config.json 可恢复默认名称。

## 任务栏名称和开始菜单图标

任务栏预览中的默认 ChatGPT 或 Codex 窗口标题跟随 workName，示例中为“豆包工作”。自定义窗口标题会保留。已固定的旧快捷方式有独立的名称和图标。

需要带头像的快捷方式时，在 EXE 所在文件夹打开 PowerShell，执行：

~~~powershell
.\PanelTheme.exe --shortcut
~~~

程序只在当前目录创建带头像的快捷方式和配套 ICO，不会启动 Codex。请保留 ICO。将快捷方式复制到开始菜单（Win + R 输入 shell:programs），可自行重命名并固定。换头像后可移走旧的同名 LNK 和 ICO 再生成。已固定的旧磁贴可能需要取消固定后重新固定。

## 退出与排错

- 右键主题托盘图标选择关闭。正常退出失败会询问是否强制结束，默认选否。强制关闭可能丢失工作。选否只退出启动器，仍需从原生托盘完全退出 Codex 才会关闭调试端口。
- 从原入口重新打开即恢复原界面。完全退出后可删除解压文件夹。Windows 可能折叠托盘图标或缓存任务栏图标。
- 若启动失败，检查商店包、头像格式、文件扩展名和 JSON 逗号。商店更新可能改变界面结构或参数支持。遇到安全策略拦截请检查保护记录，不要关闭防护。
- 源码编译用 Windows x64 的 .NET Framework 4.x 编译器。在源码目录执行 build.cmd，输出 PanelTheme.exe。CSS 和 JS 编译进程序，修改它们后需要重新编译，换头像和配置不用重编。

原创代码与文档按 GPL-3.0-only 发布，见 COPYING 和 NOTICE.md。请勿将个人头像、配置或私有素材提交到仓库。
