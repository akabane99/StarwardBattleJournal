# 更新记录

## PC 1.38 / Android 1.38.0

- 自定义背景增加裁剪界面：按当前程序画面比例显示取景框，可拖动图片、1–4 倍缩放、重置，确认后保存；取消保留原背景。PC 支持滚轮与缩放条，安卓支持双指与缩放条。
- 新增“调整显示区域”，可重新裁剪已保存的自定义背景。保留去除元数据并限制尺寸的完整图片副本和取景位置，重新取景可选择上次排除的区域；原始用户文件不修改。
- 保存实际裁剪后的图片，PC 自定义背景按整个窗口居中铺满，避免原绘制位置偏移改变取景；内置背景不变。说明集中在设置最底部，中日文均支持。
- Added draggable/zoomable custom-background cropping with a viewport-shaped frame, reset and explicit confirmation. Both platforms retain a full local image copy and crop state for later adjustments; cancel keeps the previous wallpaper.
- カスタム背景にドラッグ・拡大縮小・リセット対応のトリミングを追加。画面比率の枠で確認して適用でき、再調整用に画像全体のローカルコピーと範囲を保持します。

## PC 1.37 / Android 1.37.0

- 移除各分析菜单里的说明入口，将统计口径、角色积分、队伍/玩家统计、分数区间、排行榜、背景透明度、导入导出与使用方法统一放到设置最下方“使用说明”，按功能分组展开查看。
- 说明迁移保留原有动态数据引用，不重复创建说明；分析菜单中的对局详情、角色明细、刷新操作状态和后台进度保留。PC 对局详情的通用说明也归入设置。
- PC 集中说明根据文字、宽度和字号调整展开高度，避免长说明在大字号下被截断；支持中日文，安卓即时语言切换仍可使用。
- Moved help text from analysis pages to grouped, expandable sections at the bottom of Settings. Live progress, match details and controls remain in place. Windows help sections grow with text length and font size.
- 各分析メニューの説明を設定最下部の「使い方・説明」に機能別で集約。取得状況や対戦詳細の操作は元の場所に残し、PCの長い説明も文字サイズに合わせて展開します。

## PC 1.36 / Android 1.36.0

- 设置中的外观选项调整为“主题颜色 → 背景图片 → 透明度”，保留自定义背景的选择与预览。
- 深浅主题透明度改为下拉选项，提供 0%–100%、每档 5%，首次默认均为 30%；即时应用并分别保存。已有设置继续继承，旧版手动输入的非整档数值也保留。
- Appearance settings now follow Theme → Background → Transparency. Separate light/dark opacity dropdowns offer 5% increments from 0% to 100%, defaulting to 30%, while preserving existing values.
- 外観設定を「テーマ → 背景 → 透明度」の順に変更。両テーマの透明度を0%～100%・5%刻みの選択式にし、初期値30%と既存設定を保持します。

## PC 1.35 / Android 1.35.0

- 设置中交换透明度与背景选择的位置：先调整深浅主题透明度，再选择背景图片。
- 新增“选择本机背景图片”，导入后自动选择“自定义背景”，可重复选择替换图片，也可随时切回内置阵营背景或无背景。选择取消、格式无效或处理失败时保留原图。
- 自定义图片仅复制到本机私有目录，不上传；最长边限制为 2048 像素，JPEG 压缩保存并去除元数据，透明区域铺白。原文件不修改，限制源图片最大 32 MB；PC 支持 JPG/PNG/BMP/GIF，安卓支持 JPG/PNG/WebP 等系统可解码图片。
- 自定义背景在深浅主题共用，沿用独立透明度和文字描边；重启保留，内置背景仍按主题切换。PC 图片副本位于固定用户目录，安卓无需相册或全盘存储权限。自定义图片不包含在战绩 JSON 备份内。
- Added a local custom-background picker on both platforms, after the transparency controls. Images are copied, resized and compressed locally without upload or modifying the original. Custom artwork persists across restarts and is shared by both themes.
- 透明度設定と背景選択の順序を入れ替え、端末の画像をカスタム背景として選択できるようにしました。画像は端末内で縮小・圧縮して保存し、原本は変更せず、アップロードしません。両テーマで共用し、再起動後も保持します。

## PC 1.34 / Android 1.34.0

- “对手角色”菜单增加对手角色下拉筛选，默认全部角色，可与“我的角色”和最少场数组合使用；显示所选对位的场数、胜负和胜率。
- 下拉列表使用当前账号、赛季和模式的已取得角色，支持四种模式与跨账号赛季汇总。切换范围保留有效选择，不存在的角色恢复为全部角色；安卓改变筛选后重置对位分页，支持即时中日文切换。
- PC 修复筛选栏大字号时下拉框高度超过分组容器的问题，换行后按实际控件高度留出空间。
- Added an opponent-character filter to the character matchup page on Windows and Android, combined with the existing self-character and minimum-games filters. Current scope, aggregate views and both UI languages are supported.
- PC／Androidの「相手キャラクター」メニューに相手キャラの絞り込みを追加。使用キャラ・最低対戦数と組み合わせて、現在の対象範囲や複数アカウント集計の相性成績を表示できます。

## Android 1.33.0 / PC 仍为 1.31

- 修复语言切换后上下固定菜单仍显示旧语言的问题；在当前页面即时更新，不再依赖页面重载或重启应用。
- 翻译缓存保留原文，每次根据当前语言重新翻译，支持中日文反复切换；固定菜单空间同步重新计算。
- 保留当前账号、赛季、对战模式、统计排序、角色筛选和背景设置；角色名称在页面展示时更新。后台获取进度和任务按钮同步切换，玩家昵称保持原样。
- Added immediate Android language switching for fixed menus, filters and background progress without reloading the page. Current selections and player names are preserved.
- Androidの言語変更を即時反映。固定メニュー・フィルター・バックグラウンド取得状況を再起動なしで更新し、現在の選択とプレイヤー名を維持します。

## Android 1.32.0 / PC 仍为 1.31

- 安卓十八张背景改用 WebP，保留原始分辨率和完整深浅两套图片，资源从约 5.73 MB 降至 1.03 MB。
- 删除头像脚本里的重复 PNG 数据，改用本地 WebP；由当前有效头像逐张无损生成，修正旧资源与映射不一致，77 个头像均可离线读取，解码像素与原头像一致。
- 启动图标资源采用无损 WebP，保留原尺寸、透明通道与“战绩”文字，不改变图标显示。
- 保留背景跟随主题切换、透明度、文字描边与全部战绩功能，PC 本次无需更新；原图单独保留供下载。
- Reduced Android image assets with full-resolution WebP backgrounds and lossless local portraits/icons. Removed duplicated embedded image data, preserving all factions and offline availability.
- Androidの背景を解像度を維持したWebPに変更し、重複する埋込み画像を削除。顔アイコンと起動アイコンは可逆圧縮で画素を保持し、オフライン表示と全背景を維持します。

## PC 1.31 / Android 1.31.0

- 增加九款浅色主题背景：白色石材、深灰浅石刻，中心图案与上下边框同色，取消中心外缘淡出；不添加 Logo 之外的文字。
- 背景仍按九个阵营名称选择。浅色主题自动加载对应石刻图，深色主题保留原图，切换时沿用阵营与各主题透明度；首次默认 BABEL 与 30% 透明度。
- 同步 PC 和安卓，处理图片异步加载顺序，避免快速切换主题或阵营后被旧图片覆盖。浅色图片缺失时使用同名原图，保留阵营选择；两版均不可用时使用无背景。
- Added nine white-stone wallpapers for light mode. Both platforms automatically choose the light or dark edition of the same faction, preserving selection and per-theme transparency.
- ライトテーマ用の白地・濃灰色の石彫り背景を9種類追加。PC／Androidとも同じ陣営名の背景をテーマに合わせて自動切替し、選択と透明度を保持します。

## Android 1.30.0 / PC 仍为 1.29

- 安卓逐场记录移除对手栏的“交手场数 / 你的胜率”，独立对手统计与排行榜统计保留。
- 逐场卡片改为头像与玩家信息横排，常规 2v2 卡片高度约为原来的一半；保留四人分数、胜负、本人分差和详情入口。伤害、击败 / 退场汇总移入展开详情。大字号与长角色名称可自动撑高，不裁切内容。
- 增加我方（本人）、队友、敌方三个角色筛选，可单选或组合；敌方匹配任意对手角色。筛选沿用当前账号、赛季和模式，显示筛选场数，支持清除及分页；1v1 禁用队友筛选。中日文均支持。
- Android match history now uses compact cards and separate self/ally/enemy character filters. Encounter summaries are removed from match cards; four-player scores and full details remain available.
- Androidの対戦履歴をコンパクト化し、自キャラ・味方キャラ・敵キャラによる絞り込みに対応。カード内の対戦数・勝率表示を削除し、4人のポイントと詳細表示は保持。

## PC 1.29 / Android 仍为 1.28.0

- 修复独立账号浏览器的 v1.8 导出书签点击无反应：按 UTF-8 编码保存脚本，避免浏览器移除换行后截断行注释。升级为 v1.9，并更新移入其他收藏夹的旧书签。
- PC 登录资料改为固定的本机用户目录，之后更换版本文件夹仍沿用账号网页。自动迁移程序旁的旧资料，也可在官网多账号网页窗口选择“迁移旧版账号网页”。完整保留浏览器登录资料与账号对应关系，改正下载目录；已保存账号不覆盖，原资料保留，运行中的源浏览器禁止迁移。
- 升级前关闭独立账号浏览器；迁移完成后重新打开，收藏夹应显示 v1.9。服务器实际使登录过期时仍需重新验证。战绩和界面设置仍可复制旧目录中的 data、ui-settings.json。
- Fixed Windows bookmark URL normalization and added persistent account browser storage with safe legacy profile migration. Android remains at 1.28.0.
- PCの出力ブックマークを修正し、ログイン情報をバージョンに依存しない場所に保存。旧版ブラウザープロファイルの安全な移行に対応。Androidは1.28.0のままです。

## PC 1.28 / Android 1.28.0

- 官网获取与文件导出均增加主界面可见进度。已知详情总量与文件写入显示真实百分比；等待验证、扫描列表、准备和校验阶段显示进行中。
- PC JSON、全部赛季备份及 CSV 导出移入后台任务，显示进度窗口并可取消，校验和成功完成后才替换目标文件。
- 安卓使用 Worker 整理导出内容，原生分段写入并报告百分比，切回前台时恢复进度；完成、失败和取消状态可见。后台账号任务在固定菜单上方显示，可点击查看详情，隐藏其他玩家 UID。
- 保留不透明安卓固定菜单、默认 30% 正文透明度及 BABEL 背景。
- Added visible collection/export progress, responsive preparation, real write percentages and completion/error states on both platforms.
- 取得・エクスポートの進捗を両端末に表示。準備処理をバックグラウンド化し、実際の書込率と完了・失敗状態を表示します。

## PC 1.27 / Android 1.27.0

- 安卓顶部固定筛选区与底部菜单始终不透明，区内按钮和下拉框也恢复实色，避免背景及滚动内容透出。
- 两端深浅主题默认透明度改为 30%；保留已保存的选择，默认背景仍为 BABEL。正文背景仍支持 0–100% 独立调整。
- Android fixed top/bottom controls are opaque. Both platforms default to 30% surface transparency, preserving saved settings and the default BABEL wallpaper.
- Androidの上下固定メニューを不透明に変更。両端末の初期透明度を30%に変更し、保存済み設定と標準背景BABELは維持します。

## PC 1.26 / Android 1.26.0

- 设置加入浅色、深色主题各自的 0–100% 透明度，实时预览并保存；只调整界面底色，不淡化文字与头像。说明默认折叠。
- 透明度随主题自动切换，背景图、字体、语言、战绩与已修复的官网角色目录获取流程保留。
- Added independent light/dark surface transparency settings with live preview and local persistence. Text and avatars retain their opacity.
- ライト／ダークテーマ別に透明度を設定でき、即時プレビューと端末保存に対応。文字とアイコンの不透明度は維持します。

## PC 1.25（Android 仍为 1.25.0）

- PC 成品同步更新官网自动刷新、手动导出及中日文书签指南，角色目录改用 `role_list`。
- 检查发现旧 PC 版也误用了 `roles`，但目录失败只添加提示，继续获取详情，不会触发安卓旧版的中断问题。
- 验证完整 PC 脚本：旧目录 401、新目录正常／401 都能继续取得四种模式详情；战绩列表或详情真正返回 401 时仍停止；手动 JSON 导出完成。
- Windows acquisition scripts now use `role_list`; optional catalog failures remain nonfatal while match authentication failures still stop collection.
- PC版の取得スクリプトも `role_list` に修正。一覧APIの失敗時は詳細取得を継続し、戦績APIの認証切れでは停止します。

## Android 1.25.0（PC 仍为 1.23）

- 修正角色目录接口：从误用的账号接口 `roles` 改为官网可用的角色图鉴 `role_list`，避免完成列表查询后因目录 401 而中断所有逐场详情。
- 角色目录服务异常时继续获取详情并记录提示；目标账号切换、网页未登录及战绩接口验证失效仍会停止，防止混入其他账号记录。
- 新增回归验证：目录 401、目录正常、详情验证失败与账号切换；保留后台并发、增量补齐和原签名覆盖安装。
- Corrected the character catalog endpoint and kept optional catalog outages from aborting match details. Authentication and account guards remain enforced for match data.
- キャラクター一覧のAPIを修正。一覧APIの一時的な失敗でも試合詳細の取得を継続し、戦績APIの認証とアカウント確認は維持します。

## Android 1.24.0（PC 仍为 1.23）

- 修复官网网页可用、后台却提示登录失效的获取通道问题：后台在对应账号的独立浏览器环境发出同源请求，复用完整登录会话；不再复制 Token 和首页 Cookie 到另一套 HTTP 组件。
- 保留后台运行、最多四个并发请求、快速／全量刷新、重复跳过及中断记录恢复。每次请求前后核对账号和区服，避免切换账号时混入其他账号的数据。
- 普通 HTTP 403、真正登录过期、需要绑定角色、网络错误和限流分别显示，提供接口及状态码，不回显凭据或其他玩家 UID。
- 后台列表按账号、区服、赛季显示最新任务，避免旧失败记录遮蔽新结果。
- 分段响应传输保留长对局 ID 和 Unicode；原生无损数字处理改为线性扫描，避免超长字符串导致正则栈溢出。
- 通过双账号浏览器会话模拟与原生 Binder/服务模拟检查；尚未在反馈手机上实测。

English: Android background collection now reuses the corresponding account's browser session with same-origin requests. Account isolation, bounded concurrency, cancellation and incremental collection are preserved. Request denials are distinguished from login expiration; diagnostics do not expose credentials.

日本語: Androidのバックグラウンド取得が、対応するアカウントのブラウザーセッションを再利用するよう修正。同一オリジンの通信、アカウント分離、並列数の制限、中断・差分取得を維持します。アクセス拒否と認証切れを区別し、認証情報をエラーに表示しません。

## PC 1.23 / Android 1.23.0

- 设置新增背景图片选择：九款阵营浅浮雕图片和默认无图选项，离线可用，重启与切换主题、语言后保留选择。
- 背景沿用 Logo 边缘淡出效果。文字增加细描边，结合数据区域底色，兼容深浅主题和原有字号档位。
- 保留安卓安全边距适配。损坏或缺失的图片自动回退到默认背景，不影响战绩数据或刷新设置。
- 新增背景保存、旧设置迁移、切换竞争、未知路径拒绝、图片缺失及两端资源一致性检查。

English: Nine selectable offline faction backgrounds, persistent preferences, fine text outlines and readable data surfaces on Windows and Android. Existing match data and Android safe-area handling remain intact.

日本語: PC・Android版の設定に9種類の陣営背景を追加。選択した背景を端末に保存し、文字の縁取りと表示領域の背景色で読みやすさを確保します。画像が見つからない場合は標準背景に戻ります。

## Android 1.22.0（PC 仍为 1.21）

- 修正部分刘海屏控件被遮挡的问题：Android 8–10 也使用原生安全边距，Android 11 及以上同时预留稳定系统栏、刘海和瀑布屏边距。
- 主界面及八个独立官网账号网页共用安全布局；安全边距作用于 WebView 的父容器，固定菜单及原生按钮共同避让。
- 横竖屏切换及返回前台重新应用边距，键盘关闭后清除旧边距，避免重复留白。
- 新增直接执行原生安全布局代码的模拟回归检查，覆盖 Android 8–16。浏览器布局检查覆盖中文、日文及七档字号；反馈机型仍需实际确认。


## PC 1.21 / Android 1.21.0

- 日语切换覆盖全部软件界面：菜单、按钮、下拉筛选、表格、说明、进度、错误和弹窗，保留玩家昵称及原始战绩。
- 修正队友及对手下拉框默认项仍为中文的问题。
- 官网获取自定义浮层、安卓原生账号网页控件和通知使用相同语言；不改变官网区服。
- 提供日文普通浏览器书签指南，更新软件管理的导出书签，保留其他书签和登录资料。
- 新增完整译文一致性及实际 Windows 界面检查。


## PC 1.20 / Android 1.20.0

- 天梯分数走势图下方的表格删除“首记录前”列，其他列继续显示。
- 战前分数据仍用于分数变化和区间统计；完整 CSV 导出继续保留该字段。

## PC 1.19 / Android 1.19.0

- 刷新新增“快速刷新战绩”（默认）和“全量刷新战绩”，保存选择，刷新期间固定当前方式。
- 快速刷新先扫描本机当前账号、服务器、赛季的最新对局，四种模式分别判断；确认最新记录的对局 ID、时间及基本字段重合后停止该模式的翻页。
- 同一秒多局跨页时继续读取到边界之外，或读到空页；最新一局的缺失详情仍补取。列表顺序异常、缺少边界或重合未找到时采用完整扫描。
- 明确区分快速查询完成与整份列表读完；局部扫描场数不直接与整赛季总数比较，合并后继续核对累计覆盖。
- 全量刷新保留旧方式的列表扫描、去重、较早时间段复核及缺失详情补齐。后台获取、安全区域、字体、分数区间和统计功能保留。

## PC 1.18 / Android 1.18.0

- 走势图下方“分数覆盖”列改为“当日场数／胜率”，缺少分数的日期也保留战绩行，CSV 增加每日胜场与胜率。
- 新增自定义分数区间统计：按本人战前天梯分判断，包含上下限，留空不限；沿用账号、赛季、模式及日期范围，缺少战前分不计入。

- 赛季概览将“已取得胜率”改为“当前天梯分”，“胜／负”改为“胜／负／胜率”；按格子实际宽度自动缩小长数值字体。
- 当前天梯分按所选模式显示，全部模式分别显示两种天梯，汇总视图显示分数范围；使用官网汇总或最新完整详情的战后分。
- 安卓官网获取改为原生后台任务，最多 4 个并发请求，支持可选增量跳过、限流退避、进度通知及停止；切换应用后当前获取任务可继续。
- 取得结果先保存在本机，回到分析界面合并；定期保存中间记录，中断后可恢复并再次增量补齐。
- 保留独立账号网页登录、长 ID、详情补齐、日文界面和系统导航避让；未进行安卓真机验证。详见 [后台获取说明](docs/BACKGROUND-FETCH.md)。

## Android 1.17.0（PC 保持 1.16）

- 修复底部八个菜单被系统三键导航栏遮挡的问题：原生容器避让系统栏、刘海和键盘，WebView 使用实际可用区域。
- 主界面及八个官网账号网页共用适配；恢复前台、横竖屏切换时重新请求安全区域。
- 将已处理的系统间距归零后继续传给 WebView，减少重复留白与键盘关闭后的残留间距。
- 极矮窗口中顶部筛选改为随内容滚动，底部菜单继续固定，保持按钮可点击。
- 构建、模拟间距及移动视口测试通过；尚未在真实安卓设备上验证。适配说明见 [安卓窗口说明](docs/ANDROID-LAYOUT.md)。

## PC 1.16 / Android 1.16.0

- 修复排行榜遗漏跨服务器玩家交手场数与胜率的问题：本人账号的服务器不再限制对手 UID 匹配。
- 保持账号、赛季、模式及跨账号汇总范围；同局同一对手只计一次，队友不纳入。
- 排行榜只显示本人 UID 的规则保留，未知 UID 的旧记录继续使用已有的保守昵称匹配。
- 新增两端跨服回归测试及 PC / 安卓榜单界面验证。

## Android 1.15.0（PC 保持 1.14）

- 战绩文件在后台读取、解析和合并，导入期间显示处理进度；不支持 Worker 的 WebView 自动回退。
- 多文件批量合并后一次保存，减少重复解析、整库复制和重复写盘；相同对局直接跳过重复复制。
- 官网结果通过短回调与文件句柄传回，避免把大份 JSON 嵌入界面脚本。
- 保存时流式校验、分块复制备份，统计页面按需生成，中文界面减少无用翻译扫描。
- 保留长对局 ID、详情补齐、冲突回滚和原子保存；导入与删除、恢复操作排队，官网文件仅在保存成功后确认处理。
- 性能对比与验证范围见 [导入性能说明](docs/IMPORT-PERFORMANCE.md)。

## PC 1.14 / Android 1.14.0

- 设置新增按账号、赛季范围删除本机战绩；确认场数后自动备份，可合并恢复上次删除。
- 删除后更新统计、账号选择和汇总范围；同名账号与不同区服分别处理。
- 新增简体中文／日文切换，保存语言偏好；现有角色按日本 Wiki 的日文名称显示。
- 原始战绩 JSON 与昵称不随语言切换修改，角色头像继续按原编号关联。

## PC 1.13

- 队友角色场次与胜率从主表移至独立展开区，每个角色一行。
- PC 图标采用安卓端同款“战绩”图标。
- 账号、赛季、模式、排序及概览刷新与指标移至右侧栏，中间显示战绩与图表。
- 排行榜取消段位列。

## PC 1.12 / Android 1.13

- 首次启动默认字体改为 100%，保留已有字号设置。
- PC 对手角色统计改为独立展开区，支持角色逐行查看。

## 已实现功能

- 四模式、跨账号与跨赛季汇总、增量获取、重复记录合并及详情补齐。
- 角色、组合、队友、对手统计，分数走势及三地区排行榜。
- 玩家详情、头像、深浅主题、七档字号、本人 UID 显示与其他玩家 UID 隐藏。
