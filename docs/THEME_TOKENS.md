# Liuli V2 · Theme token 表（TASK-043 / REQ-034）

> 结论：V2 可见窗口不再直接写 `Color.FromArgb` / `Util.Rgb`；玻璃、叠层、强调色、菜单、Toast、设置纸面、圆角与投影都从 `Theme` 取。v1 封存窗口不参与本次验收，见文末豁免。

## 1. 使用规则

1. 窗口只引用 `Theme.Material.*`、`Theme.Radius*`、`Theme.Anim*` 和既有 `Theme.TextMain/TextSub/TextFaint/Hair/Hover/Press/Accent`。
2. 浅色/深色差异只在 `Theme.Material` 内用 `Light` 判断；窗口不写 `Theme.Light ? Color... : Color...`。
3. 动态动画只允许把时间算出的 alpha 传给 `AccentRing(alpha)` / `InkPulse(alpha)`；色相与基色仍由 token 决定。
4. 字形内部（`Theme.Glyph`、`DockGlyphs`、`Icons`）的描边系数属于图标绘制，不是窗口材质；新增图标仍从 `Theme.Accent/TextMain/TextSub/Danger` 派生。
5. 新增可见窗口必须先在本文登记 token；禁止再引入一套局部玻璃参数。

## 2. 玻璃与叠层

| token | 用途 | 深色 | 浅色 |
| --- | --- | --- | --- |
| `Material.Veil` | 玻璃主体纱色，浓度由 `GlassPct` 换算 | `24+0.66*GlassPct` 的 `(10,13,22)` | 同 alpha 的 `(250,251,255)` |
| `Material.SheenStart` | 上半部高光渐变起点 | 白 14 | 白 30 |
| `Material.ShadeEnd` | 底部暗角终点 | 黑 30 | 黑 8 |
| `Material.GlowStart/GlowEnd` | 左上强调色辉光 | accent 30 → 0 | accent 22 → 0 |
| `Material.EdgeTop/EdgeBottom` | 1px 渐变描边 | 白 118 / 黑 22 | 白 150 / 黑 26 |
| `Material.GlossStart/GlossEnd` | 顶部 1px 反光 | 白 0 → 80 | 同 |
| `Material.TagFill` | 悬浮标签底 | `(18,22,30)` 224 | `(250,250,252)` 224 |
| `Material.ShadowRadius/ShadowAlpha` | 玻璃投影 | 10px / 98 | 同 |

## 3. 墨面与强调色

| token | 用途 | 典型场景 |
| --- | --- | --- |
| `Material.InkFaint` | 最弱叠层 | 列表卡、预览井、控制卡 |
| `Material.InkSoft` | 弱叠层 | 分段底、小按钮底 |
| `Material.InkCard` | 卡片底 | 命令卡、进度槽 |
| `Material.InkLine` | 细描边 | 命令卡边框、滑杆槽 |
| `Material.InkStrong` | 分隔线/悬停线 | Dock 分隔、按钮边 |
| `Material.InkSelected` | 选中/悬停底 | 命令卡悬停、主题卡 |
| `Material.InkSolid` | 强叠层 | 需要压住背景的块 |
| `Material.AccentSoft` | 弱强调底 | 页签选中 |
| `Material.AccentNav` | 导航选中底 | 设置左栏 |
| `Material.AccentMid` | 中等强调底 | 分段选中、分组选中、当前徽标 |
| `Material.AccentLine` | 强调描边 | 页签、卡片悬停边 |
| `Material.AccentLineStrong` | 强强调线 | 搜索聚焦、分组选中边、Dock 拖拽手 |
| `Material.AccentSelected` | 选中强调底 | 主题卡、色板、收纳拖拽目标 |
| `Material.AccentSolid` | 实心强调 | 开关开、运行点、滑杆 |
| `Material.AccentSolidStrong` | 更实强调 | 数值、拖拽端点 |
| `Material.AccentGradientEnd` | 滑杆渐变终点 | 与 accent 混白 40% |
| `Material.OnAccent` | 强调底上的深字/滑块 | 开关圆点 |
| `Material.KnobOff/KnobLight` | 关闭滑块/亮滑块 | 开关、滑杆 |
| `Material.TextDivider/SubDivider/ProgressTrack` | 文字分隔与进度槽 | 灵动岛 |
| `Material.PressScrim/InkPulse` | 按压遮罩 | 灵动岛按压脉冲 |

## 4. 菜单、Toast、设置与预览

| token | 用途 |
| --- | --- |
| `Material.MenuFill/MenuTop/MenuBottom` | 右键菜单固定深色纸面 |
| `Material.MenuEdge/MenuGloss/MenuHover` | 菜单描边、顶部反光、行悬停 |
| `Material.DangerText` | 菜单危险项文字色 `#FF8A8A` |
| `Material.ToastScrim/ToastEdge/ToastAccent` | Toast 底、边、强调点 |
| `Material.ToastShadowRadius/ToastShadowAlpha` | Toast 投影 8px / 90 |
| `Material.SettingsScrim/WindowBack` | 设置窗纱色与窗体底色 |
| `Material.SettingsSheen/SettingsEdge` | 设置顶部反光、外框 |
| `Material.FieldBg/FieldText` | 主题命名输入框 |
| `Material.PreviewBg` | 壁纸缩略图空白底 |
| `Material.PreviewTop/PreviewBottom/PreviewText/PreviewEdge` | `--preview` 预览卡 |
| `Material.TrayStart/TrayEnd/TrayEdge` | 托盘图标底色 |

## 5. 圆角、动画与字体

| token | 值 | 用途 |
| --- | --- | --- |
| `Theme.Radius` | 10–30，用户可调 | Dock、灵动岛、面板主圆角 |
| `Theme.RadiusSm` | 13 | 既有小控件 |
| `Theme.RadiusWindow` | 18 | 设置窗、菜单外框 |
| `Theme.RadiusCard` | 14 | 主题卡、壁纸预览 |
| `Theme.RadiusControl` | 12 | 命名卡、条目、分段 |
| `Theme.RadiusButton` | 11 | 导航、图标按钮 |
| `Theme.RadiusSmall` | 9 | 菜单行、Dock 悬停底 |
| `Theme.AnimFast/AnimStd/AnimSlow` | 140/220/340 | 通用动效 |
| `Theme.AnimSlide/ToastHold` | 170/1500 | Dock/Toast 进场、Toast 停留 |
| `Theme.FxTitle/FxSub/FxBody/FxSmall/FxTiny/FxClock` | 14/10/11.5/9.5/8.5/44 | 字号 |
| `Theme.Family/FamilyMono` | Microsoft YaHei UI / Consolas | 字体 |

## 6. 审查结果（2026-12-03）

- 改造前 V2 可见文件内联色值计数：`V2SettingsForm 29`、`V2Window 13`、`HubForm 8`、`CollectorForm 7`、`DockForm 7`、`V2Preview 7`、`IslandForm 6`、`MenuForm 6`、`ToastForm 5`、`V2Shell 4`、`PanelForm 2`、`V2Config 1`。
- 改造后 `V2Window / V2SettingsForm / HubForm / CollectorForm / DockForm / IslandForm / MenuForm / ToastForm / PanelForm / PanelContent / ControlCenter / V2Shell / V2Preview` 的 `Color.FromArgb` 与 `Util.Rgb` 计数为 **0**；透明清屏也改用 `Material.Clear`。
- 剩余 187 处 `Color.FromArgb/Util.Rgb` 分布：`Theme.cs` 79（token 定义与基础色板，允许）、`BoardPaint.cs` 22、`Glass.cs` 18、`SettingsForm.cs` 16、`EditorForm.cs` 13、`DockGlyphs.cs` 6（图标描边）、`Model.cs 6`（数据模型默认色）、`BarWindow.cs 5`、`BoardWindow.cs 5`、`Util.cs 5`（颜色工具）、其余为 Backdrop/App/Native/Wallpaper/Weather/ImageFx 的算法或默认值。
- 结论：V2 可见窗口静态材质已归零；v1 窗口仍保留旧值，不在 V2Shell 启动链上。

## 7. 豁免与边界

1. **v1 封存窗口**：`SettingsForm.cs`、`BoardPaint.cs`、`BoardWindow.cs`、`BarWindow.cs`、`EditorForm.cs`、`Glass.cs` 属于旧看板形态，`V2Shell` 不创建；保留用于回滚，不在 REQ-034 的 V2 验收范围。
2. **图标绘制**：`DockGlyphs.cs` 的 6 处 alpha 是图标笔画抗锯齿/底片，不是窗口材质；颜色源均为传入的 `Theme.Accent/TextMain`。
3. **数据默认色**：`Model.cs` 的默认 accent/纸面值只在首次建模型时使用，落盘后立即由 `Theme` 接管。
4. **动态动画**：Dock 扩散环、灵动岛按压脉冲保留时间 alpha，但色相走 `AccentRing/InkPulse`，不重新写 RGB。
5. **未验证**：125%/150% DPI 下只做了代码审查与 100% 真机截图；多屏副屏 Dock 的材质替换未单独截图。

## 8. 验证记录

- 构建：`pwsh -NoProfile -File tools\build.ps1`，`bin\Liuli.exe` 371.5 KB，C#5 无新增 error。
- 深色：`docs/screens/v8/theme-tokens-dark.png`，设置·主题页玻璃 78%、磨砂 62%、圆角 20。
- 浅色：`docs/screens/v8/theme-tokens-light.png`，同一页深/浅对照，高光均在顶部、描边外亮内暗。
- 运行时：实际导入前配置已恢复；`shell.json` 的 `themeMode` 回到 `auto`。
