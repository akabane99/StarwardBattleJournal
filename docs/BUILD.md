# 从源码构建

构建脚本以自身位置定位文件，可以在任意工作目录调用。输出保存在被 Git 忽略的 `artifacts/`，中间文件保存在 `.build/`。

## Windows

需要 Windows、PowerShell 和 .NET Framework 4.x 编译器。应用使用 Windows Forms 和系统程序集，无需下载 NuGet 包。

```powershell
pwsh -File ./desktop/build.ps1
pwsh -File ./tests/run-desktop.ps1
```

成品为 `artifacts/windows/starward-battle-journal/`。完整打包该文件夹；请保留avatars、backgrounds、weekly 静态资源目录及官网助手。构建脚本只复制静态资源，不读取运行目录的战绩或浏览器数据。

## 同步官网辅助脚本

修改 `tools/localization/ja-ui.json`、`tools/localization/export-ui-i18n.js`、`tools/official/latest-overlap.js` 或官网导出助手后，执行 `node tools/localization/sync.cjs` 同步两端脚本和中日文指南，再执行 `node tests/ui-localization.cjs` 与 `node tests/latest-overlap.cjs`。构建时无需另行复制模板。

## Android

需要 Windows、PowerShell、JDK 17 或更新版本、Android SDK Platform 35 和 SDK Build Tools。构建采用 `aapt2`、`javac`、D8、`zipalign` 与 `apksigner`，不依赖 Gradle。

设置 `JAVA_HOME` 和 `ANDROID_SDK_ROOT` 后执行：

```powershell
pwsh -File ./android/build.ps1
```

默认输出 `artifacts/android/starward-battle-journal-unsigned.apk`，需签名后才能安装。若工具不在常规 SDK 目录，可使用 `-JdkPath`、`-BuildToolsPath` 和 `-PlatformPath` 显式指定。

发布签名示例（文件保存在仓库外，示例路径需替换）：

```powershell
pwsh -File ./android/build.ps1 `
  -Keystore 'E:/private/starward/battle.jks' `
  -KeyAlias 'battle' `
  -StorePasswordFile 'E:/private/starward/store-password.txt'
```

密钥密码不同于仓库密码时，再指定 `-KeyPasswordFile`。脚本不将密码写入命令参数或构建日志。正式版升级必须继续使用原有签名密钥；不要把私钥和密码上传仓库。

## JavaScript 数据处理检查

需要 Node.js 18 或更新版本，不需要第三方 npm 依赖：

```powershell
node ./tests/core-smoke.cjs
node ./tests/deletion-localization.cjs
node ./tests/import-tests.cjs
node ./tests/leaderboard-tests.cjs
node ./tests/overview-metrics.cjs
node ./tests/native-fetch.cjs
pwsh -File ./tests/run-overview.ps1
pwsh -File ./tests/run-leaderboard.ps1
```

上列默认测试使用仓库内的合成演示数据和模拟接口，不调用官网、不需要登录。可选的 weekly-live.cjs 和 run-weekly-live.ps1 则会访问官网公开周榜，需联网，不要将它们算作离线测试。原开发目录中依赖真实战绩的测试、临时升级脚本及私有样本未加入仓库。

## 自动构建

`.github/workflows/windows.yml` 在推送或 Pull Request 时执行合成数据测试并生成 Windows 构建产物，可在 GitHub Actions 的对应运行中下载。工作流不自动上传 Release，也不访问任何个人账号。


账号删除与日文界面的 Windows 检查：`pwsh -File ./tests/run-accounts.ps1`。使用合成数据在独立临时目录测试删除、恢复、同名与跨区服隔离、空缓存、日文角色与头像。不会访问使用者的战绩目录。
 
后台获取的 JVM 检查需要 JDK 17，并设置 JAVA_HOME 或传入路径：node ./tests/native-fetch.cjs /path/to/jdk。测试使用仓库内小型 JSON 与 Android 类型替身、合成战绩和模拟接口，检查生产获取引擎／索引与生产解码器，未运行真实 Android Service 或调用官网。APK 构建仍编译真实 SDK 类型。

分数区间与日报测试：node ./tests/score-range.cjs；pwsh -File ./tests/run-score-range.ps1。覆盖战前分、边界、日期、模式、缺分对局、两端界面与字号。
Android 构建脚本在签名前统一 ZIP 内资源路径为正斜杠，处理 Windows aapt2 生成反斜杠目录的情况。

刷新方式检查：node ./tests/latest-overlap.cjs；pwsh -File ./tests/run-refresh.ps1；已有 native-fetch.cjs 同时检查原生快速获取引擎。测试覆盖独立模式、时间相同的跨页记录、空页边界、缺失／变化的边界、顺序异常回退与快速查询完成状态。

## 当前详情与周榜检查

- 数据与翻译：node ./tests/weekly-core.cjs；node ./tests/theme-transparency.cjs；node ./tests/ui-localization.cjs。
- Windows 详情：pwsh -File ./tests/run-settlement.ps1；周榜：pwsh -File ./tests/run-weekly.ps1。
- 浏览器界面：tests/settlement-ui.cjs、tests/record-toggle-ui.cjs 和 tests/weekly-ui.cjs 需要 Playwright，可用 PLAYWRIGHT_MODULE_PATH 指定模块位置、PC_TEST_BROWSER 指定浏览器可执行文件。该依赖不随源码包内置。
- tests/weekly-live.cjs 与 tests/run-weekly-live.ps1 为可选的官网公开接口检查，会联网，不需要个人登录。普通 Windows 环境中再执行原生 HTTPS 实测；此前受限测试环境的 TLS 初始化失败不能视为接口已经失效。

文档整理本身不重新签名 APK，不包含原发布密钥。
