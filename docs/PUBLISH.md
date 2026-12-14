# 更新 GitHub 仓库

目标仓库：[akabane99/StarwardBattleJournal](https://github.com/akabane99/StarwardBattleJournal)。当前导出对应 Windows v1.53.0／Android v1.53.0。

## 推荐：GitHub Desktop

1. 在 GitHub Desktop 打开或克隆现有仓库。
2. 将本导出包 **StarwardBattleJournal 文件夹里面的内容**复制到该本地仓库根目录。保留本地仓库自己的 .git 文件夹；不要把外层发布文件夹整体嵌套进仓库。
3. 查看 Changes，确认没有账号战绩、缓存、浏览器登录资料、密钥或密码。文档、源代码、静态素材、合成测试应位于仓库根目录的对应位置。
4. 提交说明可用“Release v1.53.0 with update checks for Windows and Android”，再执行 Push origin。

源码 ZIP 不包含 .git，因此不会带入原工作目录的提交信息或作者身份。

## 网页分批上传

使用网页版时可将源码拆分成多批。每批不超过 100 个文件，按编号顺序进入每个批次文件夹，将**该批次内的文件和子文件夹**拖到仓库根目录的上传区域，然后分别提交。不要上传“01-…”等批次外壳，也不要把源码 ZIP 当作仓库源码上传。

必须保留目录层级，并包含 .gitignore、.gitattributes 和 .github/ 等隐藏项。上传完成后，根目录应直接出现 README.md、CHANGELOG.md、desktop/、android/、tests/、tools/、docs/ 和 .github/。

网页版批次用于新增或覆盖文件，不会自动删除仓库中已有的过时文件。若旧仓库曾上传真实数据、构建缓存或密钥，需单独处理，不能仅靠复制本包或新增 .gitignore 清除既有提交历史。

## 命令行方式

在现有仓库根目录覆盖本包内容后，先检查差异再提交：

```powershell
git status --short
git diff --stat
git add .
git commit -m "Release v1.53.0 with update checks for Windows and Android"
git push
```

若是全新源码目录，应先初始化仓库并设置正确远程地址。不要在已存在仓库中重新创建嵌套仓库。本导出没有替你执行提交或推送。

## 安装包上传 Releases

源码仓库只放源码。创建或编辑对应的 v1.53.0 Release 时，将成品放到 **Attach binaries** 安装包区域，避免拖入 Markdown 正文编辑器。Release 正文可使用 [v1.53.0 发布说明](../CHANGELOG.md#release-153)。

为使应用内检查更新能正确识别附件，按以下格式命名成品。

- StarwardBattleJournal-Windows-v1.53.0.zip
- StarwardBattleJournal-Android-v1.53.0.apk

使用 v1.53.0 这类简单标签，发布为正式版。更新检查从 GitHub 返回的前 30 条 Release 中挑选当前平台版本号最高的已上传附件，跳过草稿和预发布。附件版本号允许两段或三段数字，可附加 -YYYYMMDD。两端版本不同时，分别按各自的实际版本命名，日期后缀不参与版本比较。

每次发新版前，请递增 desktop/src/JournalRelease.cs 中的 AssemblyVersion 和 android/AndroidManifest.xml 中的 versionName、versionCode，并保留原安卓签名。发布正文会作为更新说明原文显示。构建方法见 [BUILD.md](BUILD.md)。

## 导出内容

包含 Windows、Android、官网辅助脚本、整合后的角色周榜、静态素材、合成测试、构建工作流及文档。不包含独立按键管理器，也不包含已完成的微信小程序工程。

排除 .git、.build、artifacts、SDK、运行时、真实战绩、浏览器用户资料、Cookie、个人偏好、缓存、签名密钥和密码。.gitignore 继续屏蔽常见运行资料。不要把真实数据复制回源码目录后整体上传。

第三方素材说明见 [NOTICE.md](../NOTICE.md)。本次整理没有替作者选择开源许可证。
