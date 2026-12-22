# 星之翼战绩分析 / Starward Battle Journal

《星之翼》的非官方个人战绩分析工具，支持 **Windows 和 Android**。整理官网战绩，查看角色、队伍组合、队友与对手胜率，以及天梯分数变化。

**English:** An unofficial Starward match analysis tool for Windows and Android, with match imports and sync, multi-account and multi-season analysis, character and team statistics, score trends, and leaderboards.

**日本語:** Windows／Android 対応の『星之翼』非公式戦績分析ツール。戦績の取得・統合、複数アカウントとシーズン、キャラクター・編成・味方・対戦相手の分析、ポイント推移とランキングに対応します。

## 当前版本与下载

| 平台 | 最新源码版本 | 运行与构建 |
| --- | --- | --- |
| Windows | **v1.53.0** | Windows Forms／.NET Framework；官网账号网页需要 Edge 或 Chrome。 |
| Android | **v1.53.1**，versionCode **55** | Android 8.0 及以上；Java + WebView。 |

[Releases 下载与历史版本](https://github.com/akabane99/StarwardBattleJournal/releases) · [逐版本更新日志](CHANGELOG.md) · [源码构建](docs/BUILD.md) · [GitHub 上传说明](docs/PUBLISH.md)

源码包不包含可直接运行的 EXE 或 APK。成品请从 Releases 附件下载；若尚未发布对应版本附件，以实际可见的已发布版本为准。仓库的“Download ZIP”下载的是源码。当前没有已完成的微信小程序版本。

## 在设置中检查更新

Windows 和 Android 从 v1.53.0 起支持 **设置 → 软件更新 → 检查更新**。只有主动点击时才访问项目的 GitHub 公开发布列表，查询不需要登录，也不携带战绩或游戏账号信息。可查看当前平台的版本、发布日期、文件大小和发布说明。找到更高版本后，点击下载会通过系统浏览器直接请求对应附件。

Windows 请退出旧程序，将 ZIP 解压到新目录运行。Android 下载 APK 后按系统提示覆盖安装。若检查失败，可点“发布页”手动查看。早于 v1.53.0 的版本请先手动升级一次。

## v1.50 更新

在 **逐场记录 → 搜索昵称** 输入本人、队友或对手的部分昵称即可筛选。英文忽略大小写，安卓可以叠加角色筛选。

全部现存版本的功能变化、修复内容与平台差异见 [CHANGELOG.md](CHANGELOG.md)。历史记录按已留存的发布说明整理。

## 功能

| 功能 | 当前行为 |
| --- | --- |
| 战绩获取与合并 | 当前或历史赛季获取，多份 JSON 导入，按完整对局 ID 去重，保留旧记录并补齐缺失详情。 |
| 账号与赛季 | 支持多账号、多赛季独立查看或汇总；四种模式分别统计，也可查看全部模式合计。 |
| 赛季概览 | 当前天梯分、胜／负／胜率、MVP、角色表现及角色天梯分净增减。 |
| 分数分析 | 按日期查看天梯分数走势与每日场数／胜率；可按本人战前分区间统计。 |
| 角色与队伍 | 查看个人角色对位、我方组合，以及我方组合对敌方组合的场数和胜率。 |
| 队友与对手 | 按玩家汇总共同作战或交手记录。可搜索当前昵称或曾用名，队友名称选项按场次排序。 |
| 逐场记录 | 显示胜负、本人分差、各玩家分数和官网已提供的战后指标；可按参战玩家昵称搜索；安卓支持我方／队友／敌方角色组合筛选。 |
| 玩家排行榜 | 国服、亚服、日本服的 1v1／2v2 天梯榜，关联已导入的跨服务器对手交手场数与胜率。 |
| 角色每周胜率榜 | 获取国服官网最新周，选择未缓存历史期自动下载；分数段一行多选合并，点击胜率／登场率／Ban率表头排序，查看分段明细与每周走势。 |
| 刷新与进度 | 默认快速刷新，另有全量刷新；支持详情补查、官网获取及文件导出进度。安卓有后台获取和中断记录恢复。 |
| 文件与账号管理 | 导出个人战绩 JSON／统计 CSV；按账号和赛季删除本机资料，删除前备份并支持恢复。 |
| 显示与语言 | 中日文界面、七档字号、深浅主题、角色头像；PC 左侧菜单，安卓底部两行菜单。 |

角色周榜的排序下拉、搜索、多周批量下载及周榜导入导出操作区已在 **v1.48** 移除；当前通过表头排序，选中未缓存或未完整的历史期后自动获取。个人战绩的导入、备份和 CSV 导出保留在设置中。

## 使用方法

1. 打开 **设置 → 官网获取战绩**，在对应账号网页登录并绑定游戏角色，再选择赛季获取；也可导入已有战绩 JSON。
2. 在 PC 右侧栏或安卓顶部选择账号、赛季、模式。查看赛季概览、逐场记录、队伍组合、队友／对手战绩、对手角色或排行榜。
3. 安卓在顶部模式区点击 **刷新战绩**，可在 **设置 → 刷新方式** 选择快速或全量刷新。电脑端在赛季概览中选择刷新方式并刷新。快速刷新遇到各模式本地最新记录边界后停止翻页；边界缺失、顺序异常等情况下会继续扫描。
4. 点击逐场记录中分数下方的 **对局详情** 展开或收起。缺失字段显示“未记录”。
5. 在 **排行榜** 切换玩家排行榜或角色胜率榜。周榜无需个人账号登录，统计范围独立于个人战绩筛选。
6. 在 **设置** 导出、备份、删除或恢复资料，以及调整语言、主题、背景、透明度与字号。使用说明集中在设置最下方。

## 背景与透明度

- 九款阵营背景各有深浅两套离线图片；同名背景随主题自动切换，默认 BABLE。
- 设置顺序为“主题颜色 → 背景图片 → 透明度”。深浅主题独立保存，默认均为 30%；透明度越高，背景越清楚。安卓上下固定菜单保持不透明。
- 可选择本机图片，拖动、缩放和裁剪后应用；再次点击“调整显示区域”可重新取景。原始用户文件不修改，图片不上传。
- 自定义背景副本会限制尺寸并压缩，且不包含在战绩 JSON 备份里。文字描边、头像和数据不随底色变淡。

## 统计口径

- 普通胜率 = 已取得记录中的胜场 ÷ 场次；全部模式合计按总胜场与总场次计算。
- 队友胜率是与你共同参战的胜率；对手及玩家排行榜显示的是**你对该玩家**的胜率。
- 1v1 角色对位统计双方阵容角色共同出现时的整场结果；2v2 个人对位只使用本人角色。队伍组合中 A+B 与 B+A 合并，A+A 保留。
- 跨账号汇总按各账号视角累计，同一局可能分别计入；不同账号、赛季和两种天梯的分数不相加。
- 角色天梯分变化来自已记录的本人战前／战后分差。1v1 阵容内每个角色共享该局分差，不可把各角色分差再加成账号总分差。
- 周榜 2v2 合并胜率按“分段对局占比 × 角色登场率”加权估算；1v1 使用等分段均值。两者都不是可还原实际胜负场数的精确合并胜率；多分段 Ban率保留范围并按最大值排序。
- 官网分页结束不代表整季数据齐全，缺失场次不会补造。显示的分数和战绩以最近一次成功取得的数据为准。
- 被锁定字段按官网比例显示，不能当作秒数；目前已验证的详情数据未提供角色铭刻等级。

## 安装、升级与数据

**Windows：** 解压完整 PC 成品 ZIP，运行“星之翼战绩分析.exe”。保留 avatars、backgrounds、weekly 资源目录及官网助手／指南。升级前关闭程序与独立账号浏览器，保留原目录的 data、ui-settings.json、leaderboards.json 和 weekly.json，或先导出全部赛季 JSON 再导入。

**Android：** 使用与旧版相同签名的 APK 覆盖安装。卸载前先备份战绩；卸载会删除应用内部资料。公开源码不包含原发布签名，第三方自行签名的 APK 无法直接覆盖原版。

PC v1.29 起独立账号浏览器资料保存在本机用户目录的 StarwardBattleJournal/official-web 中，跨版本继承；迁移旧资料前先关闭账号浏览器。官网会话真正过期时仍需重新验证。详细说明见 [后台获取](docs/BACKGROUND-FETCH.md) 与 [构建指南](docs/BUILD.md)。

界面仅显示本人 UID，其他玩家 UID 隐藏。**原始 JSON 备份仍可能包含完整 UID**，不要将真实战绩、备份、Cookie、浏览器资料或签名密码上传 GitHub。

## 源码结构与构建

```text
desktop/          Windows Forms 源码、素材和构建脚本
android/          Android Java 源码、WebView 页面和构建脚本
tools/official/   官网辅助脚本与书签指南
tools/localization/ 中日文界面统一翻译目录和同步脚本
tests/            合成数据测试；少数可选 live 测试会访问公开周榜接口
docs/             构建、上传、使用说明和演示截图
.github/          Windows 构建与合成数据测试工作流
```

Windows 需要 Windows、PowerShell 和 .NET Framework 编译器；不需要 NuGet 依赖：

```powershell
pwsh -File ./desktop/build.ps1
```

Android 需要 JDK 17+、Android SDK Platform 35、Build Tools 和 PowerShell。配置 JAVA_HOME 与 ANDROID_SDK_ROOT 后：

```powershell
pwsh -File ./android/build.ps1
```

默认生成未签名 APK，签名方法见 [BUILD.md](docs/BUILD.md)。构建产物写入 artifacts/，中间文件写入 .build/，两者均不应提交。源码包不含 SDK、Node.js、浏览器及签名密钥。

离线数据处理检查（Node.js 18+）：

```powershell
node ./tests/core-smoke.cjs
node ./tests/import-tests.cjs
node ./tests/leaderboard-tests.cjs
node ./tests/weekly-core.cjs
node ./tests/theme-transparency.cjs
node ./tests/ui-localization.cjs
```

浏览器布局检查另需 Playwright 和浏览器；详细命令及公开接口测试的区别见 [BUILD.md](docs/BUILD.md)。GitHub Actions 工作流只构建、测试并保存 Windows 构建产物，不自动发布 Release。

## 验证范围与限制

- 既有版本已进行合成数据、两端界面、中日文、字号、详情布局与透明度像素混色等检查。
- **安卓尚未进行真实设备验证**，后台任务和不同机型的安全区域仍需实测。
- PC 原生 HTTPS 在此前受限测试环境中遇到 Windows TLS 初始化失败，仍需在普通桌面环境确认；整理源码包不代表官网服务或联网测试已重新通过。
- v1.50 同步更新 Windows 和 Android 的逐场记录搜索。

## 界面示例

以下截图均使用合成演示数据。

![PC 2v2 详情](docs/images/desktop-settlement.png)

![Android 2v2 详情](docs/images/android-settlement.png)

![Android 1v1 左右详情](docs/images/android-duel.png)

## 来源与许可

数据来自[星之翼官方战绩网站](https://xzy.shengtiangames.com/gamerecords_2/dist/index.html#/pages/record/battle/index)，本工具与游戏官方无隶属关系。

角色头像、游戏名称、图标等素材归各自权利人所有，阵营背景属于非官方衍生素材。现有代码尚未指定开源许可证；公开源码不等于自动授予任意再分发许可。保留 [NOTICE.md](NOTICE.md)，未擅自添加 MIT、GPL 等许可证。
