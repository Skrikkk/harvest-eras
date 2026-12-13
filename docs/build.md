# 拾穗纪 · Windows 桌面 Demo

261213 AMD#4 · 0.3.1

解压试玩包后运行 HarvestEras.exe，请保留同目录的资源与 DLL。窗口内可用空格或点击按钮做工。可启用窗口置顶、紧凑模式和办公时自动做工。后台做工只使用系统空闲时长，以电脑活跃度推进农活。游戏进度保存在本机。

试玩从拾贝壳和种植开始。首次收获后解锁属性和人工授粉，再穿越至古代，完成三系制种与两系季节试验。生产田可播种杂交种并卖粮。两系允许换地点或快进到下一季。操作时间为 Demo 的缩短设置。

点击顶部「稻田试排」，可独立安排春夏两季的凉谷与暖岸。试排只用模拟库存，关闭后返回主线。沿用 v0.2.0 存档键，旧批次缺少来源时仍可播种，但不补发无法核实的印章。切换解压路径可能影响本机存档可见性，请保留旧版目录。

## 从源码运行

在 Windows 使用 Node.js 和 npm。运行 `npm ci` 安装依赖，`npm start` 启动，`npm run package:win` 打包。运行 `node docs/check.cjs` 检查批次、委托和两季试排。目标目录为 dist/HarvestEras-win32-x64。

## Steamworks 构建交接

将 dist/HarvestEras-win32-x64 的目录内容作为 Windows 64 位 depot 内容。Steamworks 启动文件填 HarvestEras.exe，启动目录为 depot 根。需要在 Steamworks 创建关联正式游戏的 Demo App，配置实际 App ID、depot ID 和启动选项，再使用 SteamPipe 上传，先在测试分支下载并复测存档、退出和重启。准备商店素材与构建审核，审核后执行发布。

- [Steamworks Demo 文档](https://partner.steamgames.com/doc/store/application/demos)
- [SteamPipe 上传文档](https://partner.steamgames.com/doc/sdk/upload)

当前 Windows 构建采用 Electron，存档为本机数据。Demo 尚处于 Steam 提交前阶段。
