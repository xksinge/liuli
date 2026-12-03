// Liuli · 视觉 token 与绘制原语：圆角、玻璃边、投影、噪点、矢量小图标、文字排版。
// 所有窗口共用这一套；窗口里不许再自创圆角/描边数值。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Liuli
{
    enum Glyph { Plus, Gear, Broom, Close, Minimize, Chevron, Pin, Note, Todo, Folder, Code, Pulse, Clock, Copy, More, Check, Image, Video, Restore, Save, ArrowUp, ArrowDown, Dot, Speaker, Wifi, Bluetooth, Sun, Tray, Prev, Play, Pause, Next }

    static class Theme
    {
        // ---------- 运行时 token ----------
        public static int Radius = 22;          // 看板圆角
        public static int RadiusSm = 13;        // 按钮/条目
        public static int GlassPct = 100;       // 玻璃浓度
        public static int BlurPct = 62;         // 磨砂强度
        public static int WallpaperDim = 0;     // 壁纸压暗 0–80%
        public static bool Live = false;        // DWM 实时玻璃（GPU）
        public static bool Light = false;       // 壁纸偏亮时自动切浅色文字
        public static bool FollowWallpaperTone = true;
        public static Color Accent = Util.Rgb(126, 178, 255);
        public static Color WallMean = Util.Rgb(32, 40, 56);
        public static int S = 1;                // 界面缩放（按窗口 DPI）

        // 主色板（随 Light 计算）
        public static Color TextMain = Util.Rgb(243, 247, 255);
        public static Color TextSub = Util.Rgb(183, 196, 214);
        public static Color TextFaint = Util.Rgb(136, 152, 172);
        public static Color Hair = Color.FromArgb(26, 255, 255, 255);
        public static Color EdgeHi = Color.FromArgb(92, 255, 255, 255);
        public static Color EdgeLo = Color.FromArgb(24, 255, 255, 255);
        public static Color Hover = Color.FromArgb(28, 255, 255, 255);
        public static Color Press = Color.FromArgb(46, 255, 255, 255);
        public static Color Shadow = Color.FromArgb(255, 0, 0, 0);
        public static Color Danger = Util.Rgb(255, 122, 122);

        public const int AnimFast = 140;
        public const int AnimStd = 220;
        public const int AnimSlow = 340;
        public const int AnimSlide = 170;        // Dock/Toast 进场
        public const int ToastHold = 1500;       // Toast 停留

        // ---------- V2 几何 token ----------
        // 窗口只引用这些别名，不再写 9/10/11/12/13/14/18 这类字面圆角。
        public const int RadiusWindow = 18;     // 设置窗、菜单外框
        public const int RadiusCard = 14;       // 主题卡、壁纸预览、卡片
        public const int RadiusControl = 12;    // 命名卡、条目、分段底
        public const int RadiusButton = 11;     // 导航、图标按钮
        public const int RadiusSmall = 9;       // 菜单行、Dock 悬停底

        /// <summary>
        /// V2 材质 token：颜色只在这里定义，窗口按语义取用。
        /// Light 为浅色纸面时用深墨叠层，深色玻璃时用白墨叠层；
        /// 强调色统一由 Theme.Accent 派生，禁止窗口另写 RGB。
        /// </summary>
        public static class Material
        {
            static Color A(int a, Color c) { return Color.FromArgb(a, c); }
            static Color Ink(int a) { return Light ? Color.FromArgb(a, 12, 18, 30) : Color.FromArgb(a, 255, 255, 255); }
            static Color Acc(int a) { return Color.FromArgb(a, Accent); }

            // 玻璃主体：浓度由 GlassPct 换算，浅色加白纱、深色加暗纱
            public static Color Veil
            {
                get
                {
                    int v = 24 + (int)(GlassPct * 0.66f);
                    if (v < 36) v = 36;
                    if (v > 112) v = 112;
                    return Light ? Color.FromArgb(v, 250, 251, 255) : Color.FromArgb(v, 10, 13, 22);
                }
            }

            public static Color Clear { get { return Color.FromArgb(0, 255, 255, 255); } }
            public static Color ClearBlack { get { return Color.FromArgb(0, 0, 0, 0); } }
            public const int ShadowRadius = 10;     // 玻璃投影半径（逻辑 px）
            public const int ShadowAlpha = 98;      // 玻璃投影强度
            public static Color SheenStart { get { return Light ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(14, 255, 255, 255); } }
            public static Color ShadeEnd { get { return Light ? Color.FromArgb(8, 0, 0, 0) : Color.FromArgb(30, 0, 0, 0); } }
            public static Color GlowStart { get { return Light ? Color.FromArgb(22, Accent) : Color.FromArgb(30, Accent); } }
            public static Color GlowEnd { get { return Acc(0); } }
            public static Color EdgeTop { get { return Light ? Color.FromArgb(150, 255, 255, 255) : Color.FromArgb(118, 255, 255, 255); } }
            public static Color EdgeBottom { get { return Light ? Color.FromArgb(26, 0, 0, 0) : Color.FromArgb(22, 0, 0, 0); } }
            public static Color GlossStart { get { return Color.FromArgb(0, 255, 255, 255); } }
            public static Color GlossEnd { get { return Color.FromArgb(80, 255, 255, 255); } }
            public static Color TagFill { get { return Light ? Color.FromArgb(224, 250, 250, 252) : Color.FromArgb(224, 18, 22, 30); } }
            public static Color ButtonEdge { get { return Color.FromArgb(40, 255, 255, 255); } }
            public static Color ButtonEdgeHot { get { return Color.FromArgb(58, 255, 255, 255); } }

            // 墨面叠层：由弱到强，替代各窗口的 14–70 白/黑 alpha
            public static Color InkFaint { get { return Ink(16); } }
            public static Color InkSoft { get { return Ink(22); } }
            public static Color InkCard { get { return Ink(30); } }
            public static Color InkLine { get { return Ink(34); } }
            public static Color InkStrong { get { return Ink(44); } }
            public static Color InkSelected { get { return Ink(50); } }
            public static Color InkSolid { get { return Ink(70); } }
            public static Color LineStrong { get { return Light ? Color.FromArgb(90, 12, 18, 30) : Color.FromArgb(76, 255, 255, 255); } }

            // 强调色叠层
            public static Color AccentSoft { get { return Acc(46); } }
            public static Color AccentNav { get { return Acc(44); } }
            public static Color AccentMid { get { return Acc(70); } }
            public static Color AccentLine { get { return Acc(80); } }
            public static Color AccentLineStrong { get { return Acc(130); } }
            public static Color AccentSelected { get { return Acc(150); } }
            public static Color AccentSolid { get { return Acc(220); } }
            public static Color AccentSolidStrong { get { return Acc(230); } }
            public static Color AccentGradientEnd { get { return Color.FromArgb(240, Util.Mix(Accent, Color.White, 0.4f)); } }
            public static Color OnAccent { get { return Util.Rgb(13, 17, 25); } }
            public static Color KnobOff { get { return Util.Rgb(235, 241, 249); } }
            public static Color KnobLight { get { return Util.Rgb(240, 246, 255); } }

            public static Color PressScrim { get { return Color.FromArgb(42, 0, 0, 0); } }
            public static Color TextDivider { get { return Color.FromArgb(70, TextSub); } }
            public static Color SubDivider { get { return Color.FromArgb(38, TextSub); } }
            public static Color ProgressTrack { get { return Color.FromArgb(46, TextSub); } }

            // 菜单、Toast：固定深色材质，不跟随浅色纸面
            public static Color MenuFill { get { return Util.Rgb(16, 20, 28); } }
            public static Color MenuTop { get { return Util.Rgb(32, 38, 52); } }
            public static Color MenuBottom { get { return Util.Rgb(14, 17, 24); } }
            public static Color MenuEdge { get { return Color.FromArgb(80, 255, 255, 255); } }
            public static Color MenuGloss { get { return Color.FromArgb(100, 255, 255, 255); } }
            public static Color MenuHover { get { return Color.FromArgb(34, 255, 255, 255); } }
            public static Color DangerText { get { return Util.Rgb(255, 138, 138); } }

            public static Color ToastScrim { get { return Color.FromArgb(120, 12, 15, 22); } }
            public static Color ToastEdge { get { return Color.FromArgb(90, 255, 255, 255); } }
            public static Color ToastAccent { get { return Acc(220); } }
            public const int ToastShadowRadius = 8;
            public const int ToastShadowAlpha = 90;

            // 设置窗：浅色纸面 / 深色玻璃各一套
            public static Color SettingsScrim { get { return Light ? Color.FromArgb(218, 244, 247, 251) : Color.FromArgb(212, 14, 18, 26); } }
            public static Color WindowBack { get { return Light ? Util.Rgb(242, 246, 252) : Util.Rgb(12, 15, 22); } }
            public static Color SettingsSheen { get { return Light ? Color.FromArgb(26, 255, 255, 255) : Color.FromArgb(0, 0, 0, 0); } }
            public static Color SettingsEdge { get { return Light ? Color.FromArgb(70, 0, 0, 0) : Color.FromArgb(60, 255, 255, 255); } }
            public static Color FieldBg { get { return Light ? Util.Rgb(246, 248, 252) : Util.Rgb(27, 32, 43); } }
            public static Color FieldText { get { return Light ? Util.Rgb(18, 24, 34) : Util.Rgb(238, 244, 255); } }
            public static Color PreviewBg { get { return Light ? Util.Rgb(232, 237, 244) : Util.Rgb(18, 22, 30); } }

            // 预览卡与托盘图标
            public static Color PreviewTop { get { return Util.Rgb(28, 38, 56); } }
            public static Color PreviewBottom { get { return Util.Rgb(10, 14, 22); } }
            public static Color PreviewEdge { get { return Color.FromArgb(225, 255, 255, 255); } }
            public static Color PreviewText { get { return Color.FromArgb(225, 255, 255, 255); } }
            public static Color TrayStart { get { return Util.Rgb(120, 176, 255); } }
            public static Color TrayEnd { get { return Util.Rgb(120, 90, 210); } }
            public static Color TrayEdge { get { return Color.FromArgb(160, 255, 255, 255); } }

            // 只给动画用：alpha 由时间计算，色相仍走 token
            public static Color AccentRing(int alpha) { return Acc(alpha); }
            public static Color InkPulse(int alpha) { return Color.FromArgb(alpha, 0, 0, 0); }
        }

        // 字号（px，按 S 缩放）
        public const float FxTitle = 14f;
        public const float FxSub = 10f;
        public const float FxBody = 11.5f;
        public const float FxSmall = 9.5f;
        public const float FxTiny = 8.5f;
        public const float FxClock = 44f;

        public const string Family = "Microsoft YaHei UI";
        public const string FamilyMono = "Consolas";

        public static void ApplyTone()
        {
            if (Light)
            {
                TextMain = Util.Rgb(18, 24, 34);
                TextSub = Util.Rgb(74, 86, 104);
                TextFaint = Util.Rgb(112, 124, 142);
                Hair = Color.FromArgb(20, 0, 0, 0);
                EdgeHi = Color.FromArgb(120, 255, 255, 255);
                EdgeLo = Color.FromArgb(22, 0, 0, 0);
                Hover = Color.FromArgb(26, 0, 0, 0);
                Press = Color.FromArgb(32, 0, 0, 0);
            }
            else
            {
                TextMain = Util.Rgb(243, 247, 255);
                TextSub = Util.Rgb(183, 196, 214);
                TextFaint = Util.Rgb(136, 152, 172);
                Hair = Color.FromArgb(26, 255, 255, 255);
                EdgeHi = Color.FromArgb(92, 255, 255, 255);
                EdgeLo = Color.FromArgb(22, 255, 255, 255);
                Hover = Color.FromArgb(28, 255, 255, 255);
                Press = Color.FromArgb(46, 255, 255, 255);
            }
        }

        /// <summary>由壁纸平均亮度推文字明暗：阈值带 8 的回滞，避免抖。</summary>
        public static void PickTone(Color mean, out bool light, out Color accent)
        {
            int lum = Util.Luma(mean);
            float h, s, l;
            Util.RgbToHsl(mean, out h, out s, out l);
            if (s < 0.16f) { h = 214f; s = 0.52f; }
            // 阈值按“磨砂后的底色”来定：亮底加白纱配深字，暗底加暗纱配白字
            if (lum >= 150) light = true;
            else if (lum <= 132) light = false;
            else light = Light;
            accent = light ? Util.Hsl(h, 0.62f, 0.42f) : Util.Hsl(h, 0.56f, 0.70f);
        }

        // ---------- 字体 ----------
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        static readonly object fontGate = new object();

        /// <summary>TASK-062：文字档整体倍率，1.0 为标准。</summary>
        public static float TextScale = 1f;

        public static float TextScaleOf(int size)
        {
            if (size <= 0) return 0.9f;
            if (size == 2) return 1.15f;
            if (size >= 3) return 1.3f;
            return 1f;
        }

        public static string TextScaleName(int size)
        {
            if (size <= 0) return "小";
            if (size == 2) return "大";
            if (size >= 3) return "特大";
            return "标准";
        }

        public static Font Font(float px, FontStyle style)
        {
            return Get(Family, Math.Max(8f, px * S * TextScale), style);
        }

        /// <summary>v2 外壳按窗口自己的缩放取字，不受全局 Theme.S 影响。</summary>
        public static Font Font(float px, FontStyle style, float scale)
        {
            return Get(Family, Math.Max(8f, px * scale), style);
        }

        public static Font Mono(float px, FontStyle style)
        {
            return Get(FamilyMono, Math.Max(8f, px * S * TextScale), style);
        }

        static Font Get(string family, float px, FontStyle style)
        {
            string key = family + "|" + (int)px + "|" + (int)style;
            lock (fontGate)
            {
                Font f;
                if (fonts.TryGetValue(key, out f)) return f;
                try { f = new Font(family, px, style, GraphicsUnit.Pixel); }
                catch { f = new Font("Microsoft YaHei UI", px, style, GraphicsUnit.Pixel); }
                fonts[key] = f;
                return f;
            }
        }

        // ---------- 路径 ----------
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            return Round(Util.ToF(r), radius);
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return path;
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = Round(r, radius)) g.FillPath(GetBrush(c), p);
        }

        public static void StrokeRound(Graphics g, RectangleF r, float radius, Color c, float width)
        {
            using (GraphicsPath p = Round(r, radius))
            using (Pen pen = new Pen(c, width))
            {
                pen.LineJoin = LineJoin.Round;
                g.DrawPath(pen, p);
            }
        }

        static readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();

        public static SolidBrush GetBrush(Color c)
        {
            // 只缓存高频色，避免长期持有大量刷子
            return new SolidBrush(c);
        }

        // ---------- 阴影 ----------
        /// <summary>柔和外阴影：多层低透明度圆角描边叠出渐变，不占缓存。</summary>
        public static void DrawShadow(Graphics g, Rectangle body, int radius, int spread, int alpha)
        {
            int steps = 8;
            for (int i = steps; i >= 1; i--)
            {
                float t = (float)i / steps;
                Rectangle r = Util.Inflate(body, i * spread / steps);
                int a = (int)(alpha * (1f - t) * 0.42f) + 4;
                using (GraphicsPath p = Round(r, radius + i))
                using (Pen pen = new Pen(Color.FromArgb(a, 0, 0, 0), 2f))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, p);
                }
            }
        }

        // ---------- 噪点 ----------
        static Bitmap noise;
        static readonly object noiseGate = new object();

        public static Bitmap NoiseTile()
        {
            lock (noiseGate)
            {
                if (noise != null) return noise;
                noise = new Bitmap(128, 128, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                Random rnd = new Random(11);
                using (Graphics g = Graphics.FromImage(noise))
                {
                    g.Clear(Color.Transparent);
                    for (int i = 0; i < 2600; i++)
                    {
                        int x = rnd.Next(128), y = rnd.Next(128);
                        int a = rnd.Next(2, 7);
                        noise.SetPixel(x, y, Color.FromArgb(a, 255, 255, 255));
                    }
                }
                return noise;
            }
        }

        // ---------- 文字 ----------
        public static StringFormat SF(StringAlignment align, bool wrap, bool ellipsis)
        {
            StringFormat sf = new StringFormat(StringFormat.GenericTypographic.Clone() as StringFormat);
            sf.Alignment = align;
            sf.LineAlignment = StringAlignment.Near;
            sf.FormatFlags = StringFormatFlags.NoWrap;
            if (!wrap) sf.FormatFlags |= StringFormatFlags.NoWrap;
            if (ellipsis) sf.Trimming = StringTrimming.EllipsisCharacter;
            return sf;
        }

        public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, StringAlignment align, bool ellipsis)
        {
            if (string.IsNullOrEmpty(s)) return;
            using (StringFormat sf = SF(align, false, ellipsis))
            {
                sf.FormatFlags |= StringFormatFlags.NoWrap;
                using (SolidBrush b = new SolidBrush(c))
                    g.DrawString(s, f, b, Util.ToF(r), sf);
            }
        }

        public static void TextMiddle(Graphics g, string s, Font f, Color c, Rectangle r, StringAlignment align)
        {
            if (string.IsNullOrEmpty(s)) return;
            using (StringFormat sf = SF(align, false, true))
            {
                sf.LineAlignment = StringAlignment.Center;
                using (SolidBrush b = new SolidBrush(c))
                    g.DrawString(s, f, b, Util.ToF(r), sf);
            }
        }

        // ---------- 矢量图标 ----------
        public static void Glyph(Graphics g, Glyph kind, Rectangle box, Color color, float weight)
        {
            float x = box.X, y = box.Y, w = box.Width, h = box.Height;
            float cx = x + w / 2f, cy = y + h / 2f;
            float u = Math.Min(w, h);
            using (Pen pen = new Pen(color, weight))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                switch (kind)
                {
                    case Liuli.Glyph.Plus:
                        g.DrawLine(pen, cx - u * 0.22f, cy, cx + u * 0.22f, cy);
                        g.DrawLine(pen, cx, cy - u * 0.22f, cx, cy + u * 0.22f);
                        break;
                    case Liuli.Glyph.Close:
                        g.DrawLine(pen, cx - u * 0.18f, cy - u * 0.18f, cx + u * 0.18f, cy + u * 0.18f);
                        g.DrawLine(pen, cx + u * 0.18f, cy - u * 0.18f, cx - u * 0.18f, cy + u * 0.18f);
                        break;
                    case Liuli.Glyph.Minimize:
                        g.DrawLine(pen, cx - u * 0.20f, cy + u * 0.02f, cx + u * 0.20f, cy + u * 0.02f);
                        break;
                    case Liuli.Glyph.Chevron:
                        g.DrawLine(pen, cx - u * 0.16f, cy - u * 0.07f, cx, cy + u * 0.10f);
                        g.DrawLine(pen, cx + u * 0.16f, cy - u * 0.07f, cx, cy + u * 0.10f);
                        break;
                    case Liuli.Glyph.Pin:
                        g.DrawEllipse(pen, cx - u * 0.12f, cy - u * 0.20f, u * 0.24f, u * 0.24f);
                        g.DrawLine(pen, cx, cy - u * 0.04f, cx, cy + u * 0.22f);
                        break;
                    case Liuli.Glyph.More:
                        using (SolidBrush b = new SolidBrush(color))
                        {
                            float d = u * 0.075f;
                            g.FillEllipse(b, cx - u * 0.18f - d / 2, cy - d / 2, d, d);
                            g.FillEllipse(b, cx - d / 2, cy - d / 2, d, d);
                            g.FillEllipse(b, cx + u * 0.18f - d / 2, cy - d / 2, d, d);
                        }
                        break;
                    case Liuli.Glyph.Check:
                        g.DrawLine(pen, cx - u * 0.20f, cy, cx - u * 0.04f, cy + u * 0.15f);
                        g.DrawLine(pen, cx - u * 0.04f, cy + u * 0.15f, cx + u * 0.21f, cy - u * 0.16f);
                        break;
                    case Liuli.Glyph.Prev:
                        g.DrawLine(pen, cx - u * 0.20f, cy - u * 0.18f, cx - u * 0.20f, cy + u * 0.18f);
                        g.DrawLine(pen, cx + u * 0.16f, cy - u * 0.18f, cx - u * 0.04f, cy);
                        g.DrawLine(pen, cx - u * 0.04f, cy, cx + u * 0.16f, cy + u * 0.18f);
                        break;
                    case Liuli.Glyph.Play:
                        g.DrawLine(pen, cx - u * 0.10f, cy - u * 0.18f, cx + u * 0.18f, cy);
                        g.DrawLine(pen, cx + u * 0.18f, cy, cx - u * 0.10f, cy + u * 0.18f);
                        g.DrawLine(pen, cx - u * 0.10f, cy + u * 0.18f, cx - u * 0.10f, cy - u * 0.18f);
                        break;
                    case Liuli.Glyph.Pause:
                        g.DrawLine(pen, cx - u * 0.11f, cy - u * 0.18f, cx - u * 0.11f, cy + u * 0.18f);
                        g.DrawLine(pen, cx + u * 0.11f, cy - u * 0.18f, cx + u * 0.11f, cy + u * 0.18f);
                        break;
                    case Liuli.Glyph.Next:
                        g.DrawLine(pen, cx + u * 0.20f, cy - u * 0.18f, cx + u * 0.20f, cy + u * 0.18f);
                        g.DrawLine(pen, cx - u * 0.16f, cy - u * 0.18f, cx + u * 0.04f, cy);
                        g.DrawLine(pen, cx + u * 0.04f, cy, cx - u * 0.16f, cy + u * 0.18f);
                        break;
                    case Liuli.Glyph.Note:
                        g.DrawRectangle(pen, cx - u * 0.20f, cy - u * 0.22f, u * 0.40f, u * 0.44f);
                        g.DrawLine(pen, cx - u * 0.12f, cy - u * 0.08f, cx + u * 0.12f, cy - u * 0.08f);
                        g.DrawLine(pen, cx - u * 0.12f, cy + u * 0.02f, cx + u * 0.12f, cy + u * 0.02f);
                        g.DrawLine(pen, cx - u * 0.12f, cy + u * 0.12f, cx + u * 0.04f, cy + u * 0.12f);
                        break;
                    case Liuli.Glyph.Todo:
                        for (int i = 0; i < 3; i++)
                        {
                            float yy = cy - u * 0.15f + i * u * 0.15f;
                            g.DrawRectangle(pen, cx - u * 0.20f, yy - u * 0.055f, u * 0.11f, u * 0.11f);
                            g.DrawLine(pen, cx - u * 0.02f, yy, cx + u * 0.20f, yy);
                        }
                        break;
                    case Liuli.Glyph.Folder:
                        g.DrawLine(pen, cx - u * 0.22f, cy - u * 0.10f, cx - u * 0.10f, cy - u * 0.10f);
                        g.DrawLine(pen, cx - u * 0.10f, cy - u * 0.10f, cx - u * 0.06f, cy - u * 0.16f);
                        g.DrawLine(pen, cx - u * 0.06f, cy - u * 0.16f, cx + u * 0.10f, cy - u * 0.16f);
                        g.DrawLine(pen, cx + u * 0.10f, cy - u * 0.16f, cx + u * 0.14f, cy - u * 0.10f);
                        g.DrawLine(pen, cx + u * 0.14f, cy - u * 0.10f, cx + u * 0.22f, cy - u * 0.10f);
                        g.DrawLine(pen, cx + u * 0.22f, cy - u * 0.10f, cx + u * 0.22f, cy + u * 0.16f);
                        g.DrawLine(pen, cx + u * 0.22f, cy + u * 0.16f, cx - u * 0.22f, cy + u * 0.16f);
                        g.DrawLine(pen, cx - u * 0.22f, cy + u * 0.16f, cx - u * 0.22f, cy - u * 0.10f);
                        break;
                    case Liuli.Glyph.Code:
                        g.DrawLine(pen, cx - u * 0.10f, cy - u * 0.14f, cx - u * 0.22f, cy);
                        g.DrawLine(pen, cx - u * 0.22f, cy, cx - u * 0.10f, cy + u * 0.14f);
                        g.DrawLine(pen, cx + u * 0.10f, cy - u * 0.14f, cx + u * 0.22f, cy);
                        g.DrawLine(pen, cx + u * 0.22f, cy, cx + u * 0.10f, cy + u * 0.14f);
                        break;
                    case Liuli.Glyph.Pulse:
                        g.DrawLine(pen, cx - u * 0.24f, cy, cx - u * 0.12f, cy);
                        g.DrawLine(pen, cx - u * 0.12f, cy, cx - u * 0.05f, cy - u * 0.14f);
                        g.DrawLine(pen, cx - u * 0.05f, cy - u * 0.14f, cx + u * 0.04f, cy + u * 0.13f);
                        g.DrawLine(pen, cx + u * 0.04f, cy + u * 0.13f, cx + u * 0.10f, cy);
                        g.DrawLine(pen, cx + u * 0.10f, cy, cx + u * 0.24f, cy);
                        break;
                    case Liuli.Glyph.Clock:
                        g.DrawEllipse(pen, cx - u * 0.22f, cy - u * 0.22f, u * 0.44f, u * 0.44f);
                        g.DrawLine(pen, cx, cy, cx, cy - u * 0.13f);
                        g.DrawLine(pen, cx, cy, cx + u * 0.10f, cy + u * 0.05f);
                        break;
                    case Liuli.Glyph.Copy:
                        g.DrawRectangle(pen, cx - u * 0.18f, cy - u * 0.20f, u * 0.26f, u * 0.30f);
                        g.DrawRectangle(pen, cx - u * 0.06f, cy - u * 0.10f, u * 0.26f, u * 0.30f);
                        break;
                    case Liuli.Glyph.Broom:
                        g.DrawLine(pen, cx + u * 0.14f, cy - u * 0.22f, cx - u * 0.02f, cy + u * 0.02f);
                        g.DrawLine(pen, cx - u * 0.16f, cy + u * 0.04f, cx + u * 0.10f, cy + u * 0.04f);
                        g.DrawLine(pen, cx - u * 0.16f, cy + u * 0.04f, cx - u * 0.18f, cy + u * 0.18f);
                        g.DrawLine(pen, cx - u * 0.02f, cy + u * 0.04f, cx - u * 0.02f, cy + u * 0.18f);
                        g.DrawLine(pen, cx + u * 0.10f, cy + u * 0.04f, cx + u * 0.14f, cy + u * 0.18f);
                        break;
                    case Liuli.Glyph.Gear:
                        g.DrawEllipse(pen, cx - u * 0.10f, cy - u * 0.10f, u * 0.20f, u * 0.20f);
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = (float)(Math.PI / 4 * i);
                            float x1 = cx + (float)Math.Cos(ang) * u * 0.14f;
                            float y1 = cy + (float)Math.Sin(ang) * u * 0.14f;
                            float x2 = cx + (float)Math.Cos(ang) * u * 0.24f;
                            float y2 = cy + (float)Math.Sin(ang) * u * 0.24f;
                            g.DrawLine(pen, x1, y1, x2, y2);
                        }
                        break;
                    case Liuli.Glyph.Image:
                        g.DrawRectangle(pen, cx - u * 0.22f, cy - u * 0.18f, u * 0.44f, u * 0.36f);
                        g.DrawLine(pen, cx - u * 0.22f, cy + u * 0.12f, cx - u * 0.06f, cy - u * 0.02f);
                        g.DrawLine(pen, cx - u * 0.06f, cy - u * 0.02f, cx + u * 0.06f, cy + u * 0.10f);
                        g.DrawLine(pen, cx + u * 0.06f, cy + u * 0.10f, cx + u * 0.22f, cy - u * 0.04f);
                        break;
                    case Liuli.Glyph.Video:
                        g.DrawRectangle(pen, cx - u * 0.22f, cy - u * 0.16f, u * 0.34f, u * 0.32f);
                        g.DrawLine(pen, cx + u * 0.12f, cy, cx + u * 0.22f, cy - u * 0.10f);
                        g.DrawLine(pen, cx + u * 0.12f, cy, cx + u * 0.22f, cy + u * 0.10f);
                        break;
                    case Liuli.Glyph.Restore:
                        g.DrawArc(pen, cx - u * 0.18f, cy - u * 0.18f, u * 0.36f, u * 0.36f, 30, 300);
                        g.DrawLine(pen, cx - u * 0.18f, cy - u * 0.06f, cx - u * 0.18f, cy - u * 0.22f);
                        g.DrawLine(pen, cx - u * 0.18f, cy - u * 0.22f, cx - u * 0.02f, cy - u * 0.22f);
                        break;
                    case Liuli.Glyph.Save:
                        g.DrawRectangle(pen, cx - u * 0.18f, cy - u * 0.18f, u * 0.36f, u * 0.36f);
                        g.DrawRectangle(pen, cx - u * 0.09f, cy - u * 0.18f, u * 0.18f, u * 0.12f);
                        g.DrawRectangle(pen, cx - u * 0.09f, cy + u * 0.02f, u * 0.18f, u * 0.16f);
                        break;
                    case Liuli.Glyph.Tray:
                        g.DrawLine(pen, cx - u * 0.22f, cy - u * 0.12f, cx + u * 0.22f, cy - u * 0.12f);
                        g.DrawLine(pen, cx - u * 0.22f, cy - u * 0.12f, cx - u * 0.16f, cy + u * 0.16f);
                        g.DrawLine(pen, cx + u * 0.22f, cy - u * 0.12f, cx + u * 0.16f, cy + u * 0.16f);
                        g.DrawLine(pen, cx - u * 0.16f, cy + u * 0.16f, cx + u * 0.16f, cy + u * 0.16f);
                        g.DrawLine(pen, cx - u * 0.10f, cy + u * 0.02f, cx + u * 0.10f, cy + u * 0.02f);
                        break;
                    case Liuli.Glyph.ArrowUp:
                        g.DrawLine(pen, cx, cy + u * 0.16f, cx, cy - u * 0.16f);
                        g.DrawLine(pen, cx, cy - u * 0.16f, cx - u * 0.09f, cy - u * 0.06f);
                        g.DrawLine(pen, cx, cy - u * 0.16f, cx + u * 0.09f, cy - u * 0.06f);
                        break;
                    case Liuli.Glyph.Dot:
                        using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, cx - u * 0.10f, cy - u * 0.10f, u * 0.20f, u * 0.20f);
                        break;
                    case Liuli.Glyph.Speaker:
                        g.DrawLine(pen, cx - u * 0.20f, cy - u * 0.08f, cx - u * 0.10f, cy - u * 0.08f);
                        g.DrawLine(pen, cx - u * 0.10f, cy - u * 0.08f, cx + u * 0.02f, cy - u * 0.18f);
                        g.DrawLine(pen, cx + u * 0.02f, cy - u * 0.18f, cx + u * 0.02f, cy + u * 0.18f);
                        g.DrawLine(pen, cx + u * 0.02f, cy + u * 0.18f, cx - u * 0.10f, cy + u * 0.08f);
                        g.DrawLine(pen, cx - u * 0.10f, cy + u * 0.08f, cx - u * 0.20f, cy + u * 0.08f);
                        g.DrawArc(pen, cx - u * 0.04f, cy - u * 0.13f, u * 0.24f, u * 0.26f, -55f, 110f);
                        g.DrawArc(pen, cx + u * 0.01f, cy - u * 0.22f, u * 0.35f, u * 0.44f, -55f, 110f);
                        break;
                    case Liuli.Glyph.Wifi:
                        g.DrawArc(pen, cx - u * 0.26f, cy - u * 0.16f, u * 0.52f, u * 0.42f, 225f, 90f);
                        g.DrawArc(pen, cx - u * 0.17f, cy - u * 0.06f, u * 0.34f, u * 0.28f, 225f, 90f);
                        using (SolidBrush b = new SolidBrush(color))
                            g.FillEllipse(b, cx - u * 0.045f, cy + u * 0.10f, u * 0.09f, u * 0.09f);
                        break;
                    case Liuli.Glyph.Bluetooth:
                        g.DrawLine(pen, cx, cy - u * 0.22f, cx, cy + u * 0.22f);
                        g.DrawLine(pen, cx, cy - u * 0.22f, cx + u * 0.14f, cy - u * 0.10f);
                        g.DrawLine(pen, cx + u * 0.14f, cy - u * 0.10f, cx - u * 0.12f, cy + u * 0.13f);
                        g.DrawLine(pen, cx - u * 0.12f, cy - u * 0.13f, cx + u * 0.14f, cy + u * 0.10f);
                        g.DrawLine(pen, cx + u * 0.14f, cy + u * 0.10f, cx, cy + u * 0.22f);
                        break;
                    case Liuli.Glyph.Sun:
                        g.DrawEllipse(pen, cx - u * 0.11f, cy - u * 0.11f, u * 0.22f, u * 0.22f);
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = (float)(Math.PI / 4 * i);
                            g.DrawLine(pen, cx + (float)Math.Cos(ang) * u * 0.16f, cy + (float)Math.Sin(ang) * u * 0.16f,
                                cx + (float)Math.Cos(ang) * u * 0.25f, cy + (float)Math.Sin(ang) * u * 0.25f);
                        }
                        break;
                }
            }
        }
    }
}
