// Liuli v2 · 底部 Dock：默认系统入口 + Windows 自带应用，支持拖入固定、右键移除。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace Liuli
{
    sealed class DockForm : V2Window
    {
        Timer positionTimer;
        Timer animTimer;
        Timer autoTimer;
        Timer slideTimer;
        Timer runningTimer;
        HashSet<string> runningNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        DropTarget oleDrop;
        int hoverItem = -1;
        int hoverBtn = -1;
        long hoverAt;
        bool dragging;
        bool dockDrag;
        Point dockDragOffset;
        int dragFrom = -1;
        int dragTo = -1;
        int pressedItem = -1;
        int pressedBtn = -1;
        int bounceItem = -1;
        int bounceBtn = -1;
        int flashItem = -1;
        long bounceAt;
        long flashAt;
        bool down;
        Point downPoint;

        bool autoRevealed = true;
        long awayAt;
        bool taskbarUpStable;
        long taskbarChangeAt;
        int slide;
        int slideFrom;
        int slideTo;
        long slideAt;
        const int SlideMs = Theme.AnimSlide;

        Rectangle body = Rectangle.Empty;
        List<Rectangle> itemRects = new List<Rectangle>();
        Rectangle[] btnRects = new Rectangle[4];
        Rectangle dragHandleRect;
        Rectangle screenBounds;
        Rectangle workArea;
        Screen targetScreen;

        public DockForm() : this(Screen.PrimaryScreen) { }

        public DockForm(Screen target)
        {
            SetScreen(target);
            Relayout();
            positionTimer = new Timer();
            positionTimer.Interval = 320;
            positionTimer.Tick += delegate { TickPosition(); };
            positionTimer.Start();

            animTimer = new Timer();
            animTimer.Interval = 16;
            animTimer.Tick += delegate { TickAnim(); };

            autoTimer = new Timer();
            autoTimer.Interval = 55;
            autoTimer.Tick += delegate { TickAutoHide(); };
            autoTimer.Start();

            slideTimer = new Timer();
            slideTimer.Interval = 16;
            slideTimer.Tick += delegate { TickSlide(); };

            runningTimer = new Timer();
            runningTimer.Interval = 2000;
            runningTimer.Tick += delegate { RefreshRunning(true); };
            runningTimer.Start();
        }

        protected override void OnReady()
        {
            try
            {
                DropTarget.EnsureOle();
                oleDrop = new DropTarget("Dock", OnDrop, DropTarget.COPY);
                DropTarget.RegisterDragDrop(Handle, oleDrop);
            }
            catch (Exception ex) { Log.Warn("dock", "注册拖放失败 " + ex.Message); }
            Relayout();
            RefreshRunning(false);
        }

        List<DockItem> Items()
        {
            if (V2Shell.Config == null) return new List<DockItem>();
            return V2Shell.DockItemsFor(targetScreen);
        }

        float PresetScale()
        {
            string p = V2Shell.Config == null ? "standard" : V2Shell.Config.DockPreset;
            if (string.Equals(p, "small", StringComparison.OrdinalIgnoreCase)) return 0.86f;
            if (string.Equals(p, "large", StringComparison.OrdinalIgnoreCase)) return 1.14f;
            return 1f;
        }

        void RefreshRunning(bool render)
        {
            List<DockItem> items = Items();
            HashSet<string> wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < items.Count; i++)
            {
                string[] names = items[i].ProcessNames();
                for (int j = 0; j < names.Length; j++) wanted.Add(names[j]);
            }

            HashSet<string> next = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (wanted.Count > 0)
            {
                try
                {
                    Process[] ps = Process.GetProcesses();
                    for (int i = 0; i < ps.Length; i++)
                    {
                        try
                        {
                            string name = ps[i].ProcessName;
                            if (wanted.Contains(name)) next.Add(name);
                        }
                        catch { }
                        finally { try { ps[i].Dispose(); } catch { } }
                    }
                }
                catch (Exception ex) { Log.Warn("dock", "运行状态枚举失败 " + ex.Message); }
            }

            bool changed = next.Count != runningNames.Count;
            if (!changed)
            {
                foreach (string name in next)
                {
                    if (!runningNames.Contains(name)) { changed = true; break; }
                }
            }
            if (!changed) return;
            runningNames = next;
            if (render) Render();
        }

        bool IsRunning(DockItem item)
        {
            string[] names = item.ProcessNames();
            for (int i = 0; i < names.Length; i++)
                if (runningNames.Contains(names[i])) return true;
            return false;
        }

        public void Relayout()
        {
            if (!IsHandleCreated) return;
            UiScale = DpiUiScale() * PresetScale();
            int pad = Util.RoundI(16 * UiScale);
            int icon = Util.RoundI(44 * UiScale);
            int gap = Util.RoundI(5 * UiScale);
            int sep = Items().Count > 0 ? Util.RoundI(10 * UiScale) : 0;
            int btn = Util.RoundI(36 * UiScale);
            int bgap = Util.RoundI(5 * UiScale);
            int bodyH = Util.RoundI(60 * UiScale);
            int margin = Util.RoundI(12 * UiScale);
            int tagH = Util.RoundI(16 * UiScale);
            int n = Items().Count;
            int bodyW = pad + n * (icon + gap) + sep + btn * 4 + bgap * 3 + pad;
            if (bodyW < Util.RoundI(220 * UiScale)) bodyW = Util.RoundI(220 * UiScale);

            itemRects.Clear();
            int x = margin + pad;
            int y = margin + tagH + (bodyH - icon) / 2;
            for (int i = 0; i < n; i++)
            {
                itemRects.Add(new Rectangle(x, y, icon, icon));
                x += icon + gap;
            }

            int right = margin + bodyW - pad;
            int by = margin + tagH + (bodyH - btn) / 2;
            btnRects[0] = new Rectangle(right - btn * 4 - bgap * 3, by, btn, btn);
            btnRects[1] = new Rectangle(right - btn * 3 - bgap * 2, by, btn, btn);
            btnRects[2] = new Rectangle(right - btn * 2 - bgap, by, btn, btn);
            btnRects[3] = new Rectangle(right - btn, by, btn, btn);

            body = new Rectangle(margin, margin + tagH, bodyW, bodyH);
            ShellConfig hcfg = V2Shell.Config;
            dragHandleRect = hcfg == null || hcfg.DockLocked
                ? Rectangle.Empty
                : new Rectangle((Width - Util.RoundI(48 * UiScale)) / 2, margin + Util.RoundI(4 * UiScale), Util.RoundI(48 * UiScale), Util.RoundI(8 * UiScale));
            ClientSize = new Size(bodyW + margin * 2, bodyH + tagH + margin * 2);
            if (!autoRevealed) slide = HiddenOffset();
            EnsureCanvas();
            ApplyPosition();
            Render();
        }

        public Screen TargetScreen
        {
            get { return targetScreen; }
        }

        public void SetScreen(Screen target)
        {
            screenBounds = target.Bounds;
            workArea = target.WorkingArea;
            targetScreen = target;
            taskbarUpStable = Taskbar.AutoHide() && Taskbar.Revealed(target);
            taskbarChangeAt = 0;
        }

        /// <summary>Dock 第 1 个动作按钮（收纳）的屏幕矩形；用于区分“点收纳按钮”和“点桌面”。</summary>
        public Rectangle CollectorButtonScreenRect()
        {
            if (!IsHandleCreated || btnRects.Length == 0) return Rectangle.Empty;
            return RectangleToScreen(btnRects[0]);
        }

        public void RelayoutForScreen(Screen target)
        {
            SetScreen(target);
            Relayout();
            ApplyPosition();
        }

        int BaseTopY()
        {
            ShellConfig cfg = V2Shell.Config;
            if (cfg != null && cfg.DockCustomY != int.MinValue) return cfg.DockCustomY;
            // 任务栏常显时 WorkingArea 已扣除高度；自动隐藏时 WorkingArea 为全屏，
            // 需要等任务栏真正露出后再临时上移一个任务栏高度，避免 Dock(TopMost) 盖住任务栏。
            Rectangle work = workArea;
            int gap = Util.RoundI((cfg == null ? 8 : cfg.DockBottomGap) * UiScale);
            int bottom = work.Bottom;
            if (AutoHideEnabled() && taskbarUpStable)
            {
                int taskbarH = Taskbar.VisibleHeight(targetScreen);
                if (taskbarH > 0) bottom = screenBounds.Bottom - taskbarH;
            }
            int bodyBottom = bottom - gap;
            int y = bodyBottom - body.Bottom;
            if (y < work.Top + Util.RoundI(40 * UiScale)) y = work.Top + Util.RoundI(40 * UiScale);
            return y;
        }

        int HiddenOffset()
        {
            // 以屏幕底边为准，保证任务栏露出时也能把整个窗口推出去。
            int baseY = BaseTopY();
            int toBottom = screenBounds.Bottom + 2 - baseY;
            return Math.Max(1, Math.Max(Height, toBottom));
        }

        int DockX()
        {
            ShellConfig cfg = V2Shell.Config;
            if (cfg != null && cfg.DockCustomX != int.MinValue) return cfg.DockCustomX;
            Rectangle work = workArea;
            return work.X + (work.Width - Width) / 2;
        }

        public void ApplyPosition()
        {
            if (!IsHandleCreated) return;
            Location = new Point(DockX(), BaseTopY() + slide);
            Native.KeepAtTop(Handle);
        }

        public void RelayoutPublic() { Relayout(); }

        public void TickPositionPublic() { TickPosition(); }

        public string RunningNamesPublic()
        {
            string s = "";
            foreach (string name in runningNames)
            {
                if (s.Length > 0) s += ",";
                s += name;
            }
            return s;
        }

        void TickPosition()
        {
            if (!IsHandleCreated) return;
            UpdateTaskbarStable();
            if (!autoRevealed && (slideTimer == null || !slideTimer.Enabled)) slide = HiddenOffset();
            Point target = new Point(DockX(), BaseTopY() + slide);
            if (target != Location)
            {
                Location = target;
                Native.KeepAtTop(Handle);
                Push();
            }
        }

        /// <summary>任务栏自动隐藏露出/缩回会改变 Dock 基准高度；连续稳定 300ms 再跟随，避免 55ms 定时器跟着任务栏动画上下跳。</summary>
        void UpdateTaskbarStable()
        {
            bool up = Taskbar.AutoHide() && Taskbar.Revealed(targetScreen);
            if (up == taskbarUpStable)
            {
                taskbarChangeAt = 0;
                return;
            }
            long now = Environment.TickCount;
            if (taskbarChangeAt == 0) taskbarChangeAt = now;
            else if (now - taskbarChangeAt >= 300)
            {
                taskbarUpStable = up;
                taskbarChangeAt = 0;
            }
        }

        // ---------- 自动隐藏 ----------
        bool AutoHideEnabled()
        {
            return V2Shell.Config != null && V2Shell.Config.DockAutoHide;
        }

        public void RefreshAutoHide()
        {
            if (!IsHandleCreated) return;
            awayAt = 0;
            taskbarUpStable = Taskbar.AutoHide() && Taskbar.Revealed(targetScreen);
            taskbarChangeAt = 0;
            if (!AutoHideEnabled()) { SlideTo(true); return; }
            // 切到自动隐藏时先显示，鼠标不在底部则 650ms 后收起。
            if (!autoRevealed) SlideTo(true);
        }

        bool leftWasDown;

        void TickAutoHide()
        {
            if (!IsHandleCreated || !Visible) return;
            // 55ms 检查一次位置：任务栏唤出/缩回时 Dock 比 320ms 定位定时器更快让位。
            TickPosition();
            bool leftDown = (Control.MouseButtons & MouseButtons.Left) != 0;
            if (leftDown && !leftWasDown) V2Shell.CloseCollectorIfOutside(Cursor.Position);
            leftWasDown = leftDown;
            if (!AutoHideEnabled())
            {
                if (!autoRevealed) SlideTo(true);
                return;
            }

            // 任务栏自动隐藏被鼠标唤出时，Dock 保持显示并等任务栏稳定后上移；
            // 否则两者在屏幕底边互相触发，Dock 会反复收起/弹出。任务栏在别处露出时不强行拉起 Dock。
            Point p = Cursor.Position;
            bool taskbarUp = Taskbar.AutoHide() && Taskbar.Revealed(targetScreen);
            if (taskbarUp)
            {
                Rectangle span = new Rectangle(Location.X, 0, Width, screenBounds.Height);
                if (span.Contains(p))
                {
                    awayAt = 0;
                    if (!autoRevealed) SlideTo(true);
                    return;
                }
                if (!autoRevealed) return;
            }

            Rectangle screenRect = screenBounds;
            int hot = Math.Max(3, Util.RoundI(6 * UiScale));
            bool nearBottom = !taskbarUp && screenRect.Contains(p) && p.Y >= screenRect.Bottom - hot;
            bool inDock = Bounds.Contains(p);
            if (nearBottom || inDock)
            {
                awayAt = 0;
                if (!autoRevealed) SlideTo(true);
                return;
            }

            if (!autoRevealed) return;
            long now = Environment.TickCount;
            if (awayAt == 0) awayAt = now;
            else if (now - awayAt > 650) SlideTo(false);
        }

        void SlideTo(bool visible)
        {
            autoRevealed = visible;
            int target = visible ? 0 : HiddenOffset();
            if (slide == target)
            {
                if (slideTimer != null) slideTimer.Stop();
                return;
            }
            slideFrom = slide;
            slideTo = target;
            slideAt = Environment.TickCount;
            if (slideTimer != null && !slideTimer.Enabled) slideTimer.Start();
        }

        void TickSlide()
        {
            float t = (Environment.TickCount - slideAt) / (float)SlideMs;
            if (t < 0f) t = 0f;
            if (t >= 1f)
            {
                slide = slideTo;
                if (slideTimer != null) slideTimer.Stop();
            }
            else
            {
                float ease = 1f - (1f - t) * (1f - t) * (1f - t);
                slide = slideFrom + Util.RoundI((slideTo - slideFrom) * ease);
            }
            ApplyPosition();
            Push();
        }

        public void PreviewReveal()
        {
            if (autoTimer != null) autoTimer.Stop();
            if (slideTimer != null) slideTimer.Stop();
            autoRevealed = true;
            slide = 0;
            ApplyPosition();
        }

        public void PreviewHide()
        {
            if (autoTimer != null) autoTimer.Stop();
            if (slideTimer != null) slideTimer.Stop();
            autoRevealed = false;
            slide = HiddenOffset();
            ApplyPosition();
        }

        void OnDrop(string[] files)
        {
            if (files == null || files.Length == 0) return;
            int added = V2Shell.PinPaths(files, targetScreen);
            if (added > 0)
            {
                V2Shell.Toast("已固定 " + added + " 项到 Dock");
                Relayout();
            }
            else V2Shell.Toast("这些项目已经在 Dock 上");
        }

        // ---------- 绘制 ----------
        public void Render()
        {
            if (!IsHandleCreated) return;
            EnsureCanvas();
            Graphics g = Graphics.FromImage(Canvas);
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.Clear(Theme.Material.Clear);

                PaintGlass(g, body, body.Height / 2);
                if (!dragHandleRect.IsEmpty)
                {
                    using (SolidBrush hb = new SolidBrush(Theme.Material.AccentLineStrong))
                    {
                        int yy = dragHandleRect.Y + dragHandleRect.Height / 2;
                        g.FillRectangle(hb, dragHandleRect.X + 12, yy - 1, dragHandleRect.Width - 24, 2);
                        g.FillRectangle(hb, dragHandleRect.X + 18, yy + 3, dragHandleRect.Width - 36, 1);
                    }
                }

                List<DockItem> items = Items();
                for (int i = 0; i < itemRects.Count && i < items.Count; i++)
                {
                    bool pressed = pressedItem == i;
                    bool bouncing = bounceItem == i;
                    float sc = pressed ? 0.94f : (bouncing ? BounceScale() : HoverScale(i));
                    Rectangle baseRect = itemRects[i];
                    Rectangle r = ScaleRect(baseRect, sc);
                    if (hoverItem == i || pressed)
                    {
                        Rectangle bg = Util.Inflate(baseRect, Util.RoundI(3 * UiScale));
                        using (GraphicsPath p = Theme.Round(bg, Util.RoundI(Theme.RadiusSmall * UiScale)))
                        using (SolidBrush b = new SolidBrush(pressed ? Theme.Press : Theme.Hover)) g.FillPath(b, p);
                    }
                    DockGlyphs.Draw(g, items[i], r, UiScale);

                    if (IsRunning(items[i]))
                    {
                        int dot = Math.Max(3, Util.RoundI(4 * UiScale));
                        int dotX = baseRect.X + (baseRect.Width - dot) / 2;
                        int dotY = baseRect.Bottom + Util.RoundI(1.5f * UiScale);
                        using (SolidBrush b = new SolidBrush(Theme.Material.AccentSolid))
                            g.FillEllipse(b, dotX, dotY, dot, dot);
                    }

                    if (flashItem == i && flashAt != 0)
                    {
                        float t = (Environment.TickCount - flashAt) / 280f;
                        if (t >= 0f && t < 1f)
                        {
                            int alpha = (int)(120 * (1f - t));
                            int radius = baseRect.Width / 2 + Util.RoundI(baseRect.Width * 0.34f * t);
                            Rectangle ring = new Rectangle(baseRect.X + baseRect.Width / 2 - radius, baseRect.Y + baseRect.Height / 2 - radius,
                                radius * 2, radius * 2);
                            using (Pen pen = new Pen(Theme.Material.AccentRing(alpha), 1.4f * UiScale))
                                g.DrawEllipse(pen, ring);
                        }
                    }
                }

                if (items.Count > 0 && itemRects.Count > 0)
                {
                    int sx = itemRects[itemRects.Count - 1].Right + Util.RoundI(8 * UiScale);
                    using (Pen pen = new Pen(Theme.Material.InkStrong, 1f * UiScale))
                        g.DrawLine(pen, sx, body.Y + Util.RoundI(12 * UiScale), sx, body.Bottom - Util.RoundI(12 * UiScale));
                }

                Glyph[] glyphs = { Glyph.Tray, Glyph.Folder, Glyph.Pulse, Glyph.Gear };
                float buttonScale = BounceScale();
                for (int i = 0; i < 4; i++)
                {
                    bool pressed = pressedBtn == i;
                    float sc = pressed ? 0.94f : (bounceBtn == i ? buttonScale : 1f);
                    PaintIconButton(g, btnRects[i], glyphs[i], hoverBtn == i, pressed, sc);
                }

                if (!dragging && hoverItem >= 0 && hoverItem < items.Count)
                {
                    PaintTag(g, items[hoverItem].DisplayName, itemRects[hoverItem].X + itemRects[hoverItem].Width / 2,
                        Util.RoundI(1 * UiScale), Util.RoundI(220 * UiScale));
                }
                else if (!dragging && hoverBtn >= 0)
                {
                    string[] tips = { "桌面收纳", "应用面板", "控制中心", "设置" };
                    PaintTag(g, tips[hoverBtn], btnRects[hoverBtn].X + btnRects[hoverBtn].Width / 2,
                        Util.RoundI(1 * UiScale), Util.RoundI(180 * UiScale));
                }

                if (dragging && dragTo >= 0) PaintInsert(g);

                Native.PushLayered(Handle, Canvas, Location, (byte)255);
            }
            finally { g.Dispose(); }
        }

        // ---------- 点击反馈 ----------
        void PaintInsert(Graphics g)
        {
            if (itemRects.Count == 0) return;
            int slot = dragTo;
            if (slot < 0) slot = 0;
            if (slot > itemRects.Count) slot = itemRects.Count;
            int gap = Util.RoundI(8 * UiScale);
            int x;
            if (slot == 0) x = itemRects[0].Left - gap / 2;
            else if (slot >= itemRects.Count) x = itemRects[itemRects.Count - 1].Right + gap / 2;
            else x = (itemRects[slot - 1].Right + itemRects[slot].Left) / 2;
            int top = body.Y + Util.RoundI(9 * UiScale);
            int bottom = body.Bottom - Util.RoundI(9 * UiScale);
            using (Pen pen = new Pen(Theme.Material.AccentSolid, Math.Max(2, Util.RoundI(2 * UiScale))))
                g.DrawLine(pen, x, top, x, bottom);
            int cap = Math.Max(2, Util.RoundI(3 * UiScale));
            using (SolidBrush b = new SolidBrush(Theme.Material.AccentSolidStrong))
                g.FillEllipse(b, x - cap / 2, top - cap / 2, cap, cap);
        }

        float HoverScale(int index)
        {
            if (dragging || hoverItem != index || hoverAt == 0) return 1f;
            float t = (Environment.TickCount - hoverAt) / 140f;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            float e = 1f - (1f - t) * (1f - t) * (1f - t);
            return 1f + 0.08f * e;
        }

        float BounceScale()
        {
            if (bounceAt == 0) return 1f;
            float t = (Environment.TickCount - bounceAt) / 190f;
            if (t < 0f) t = 0f;
            if (t >= 1f) return 1f;
            float e = 1f - (1f - t) * (1f - t) * (1f - t);
            return 0.94f + 0.10f * e + 0.06f * (float)Math.Sin(Math.PI * t);
        }

        void StartAnim()
        {
            if (animTimer != null && !animTimer.Enabled) animTimer.Start();
        }

        void TickAnim()
        {
            long now = Environment.TickCount;
            if (bounceAt != 0 && now - bounceAt > 280)
            {
                bounceItem = -1;
                bounceBtn = -1;
                flashItem = -1;
                bounceAt = 0;
            }
            bool animating = bounceAt != 0 || (hoverAt != 0 && now - hoverAt < 150);
            if (!animating)
            {
                if (animTimer != null) animTimer.Stop();
                Render();
                return;
            }
            Render();
        }

        public void PreviewPress(int index)
        {
            pressedItem = index;
            Render();
        }

        public void PreviewHover(int index)
        {
            dragging = false;
            dragFrom = -1;
            dragTo = -1;
            pressedItem = -1;
            pressedBtn = -1;
            hoverItem = index;
            hoverAt = index >= 0 ? Environment.TickCount - 1000 : 0;
            if (index >= 0) StartAnim();
            Render();
        }

        public void PreviewDrag(int from, int slot)
        {
            dragging = true;
            dragFrom = from;
            dragTo = slot;
            pressedItem = -1;
            pressedBtn = -1;
            hoverItem = -1;
            hoverBtn = -1;
            Render();
        }

        int InsertSlot(int x)
        {
            if (itemRects.Count == 0) return 0;
            for (int i = 0; i < itemRects.Count; i++)
                if (x < itemRects[i].X + itemRects[i].Width / 2) return i;
            return itemRects.Count;
        }

        // ---------- 交互 ----------
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dockDrag && e.Button == MouseButtons.Left)
            {
                Point cur = Cursor.Position;
                int nx = cur.X - dockDragOffset.X;
                int ny = cur.Y - dockDragOffset.Y;
                if (nx < screenBounds.Left) nx = screenBounds.Left;
                if (nx + Width > screenBounds.Right) nx = screenBounds.Right - Width;
                if (ny < screenBounds.Top) ny = screenBounds.Top;
                if (ny + Height > screenBounds.Bottom) ny = screenBounds.Bottom - Height;
                ShellConfig cfg = V2Shell.Config;
                if (cfg != null)
                {
                    cfg.DockCustomX = nx;
                    cfg.DockCustomY = ny;
                }
                slide = 0;
                Location = new Point(nx, ny);
                Native.KeepAtTop(Handle);
                if (V2Shell.CollectorVisible()) V2Shell.KeepCollectorAboveDock(targetScreen, false);
                return;
            }
            if (down && dragFrom >= 0 && e.Button == MouseButtons.Left)
            {
                if (!dragging && (Math.Abs(e.X - downPoint.X) > 8 || Math.Abs(e.Y - downPoint.Y) > 8))
                {
                    dragging = true;
                    hoverItem = -1;
                    hoverBtn = -1;
                    hoverAt = 0;
                    pressedItem = -1;
                    dragTo = InsertSlot(e.X);
                    Render();
                }
                if (dragging)
                {
                    int slot = InsertSlot(e.X);
                    if (slot != dragTo)
                    {
                        dragTo = slot;
                        Render();
                    }
                    Cursor = Cursors.Hand;
                    return;
                }
            }

            int hi = -1, hb = -1;
            for (int i = 0; i < itemRects.Count; i++) if (Util.Inflate(itemRects[i], Util.RoundI(3 * UiScale)).Contains(e.Location)) hi = i;
            for (int i = 0; i < btnRects.Length; i++) if (btnRects[i].Contains(e.Location)) hb = i;
            if (hi != hoverItem || hb != hoverBtn)
            {
                if (hi != hoverItem)
                {
                    hoverAt = hi >= 0 ? Environment.TickCount : 0;
                    if (hi >= 0) StartAnim();
                }
                hoverItem = hi;
                hoverBtn = hb;
                Render();
            }
            Cursor = (hi >= 0 || hb >= 0) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (dragging && Control.MouseButtons == MouseButtons.None)
            {
                dragging = false;
                dragFrom = -1;
                dragTo = -1;
                Render();
            }
            hoverAt = 0;
            if (hoverItem >= 0 || hoverBtn >= 0)
            {
                hoverItem = -1;
                hoverBtn = -1;
                Render();
                Cursor = Cursors.Default;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                List<DockItem> items = Items();
                for (int i = 0; i < itemRects.Count && i < items.Count; i++)
                {
                    if (!itemRects[i].Contains(e.Location)) continue;
                    int idx = i;
                    List<MenuForm.Item> menu = new List<MenuForm.Item>();
                    menu.Add(new MenuForm.Item("从 Dock 移除", delegate { V2Shell.RemoveDockItem(idx, targetScreen); Relayout(); }, Glyph.Close, true));
                    new MenuForm(menu, new Size(Util.RoundI(160 * UiScale), Util.RoundI(8 * UiScale))).ShowAt(PointToScreen(e.Location));
                    return;
                }
            }
            if (e.Button == MouseButtons.Left)
            {
                down = true;
                downPoint = e.Location;
                dragging = false;
                dragFrom = -1;
                dragTo = -1;
                pressedItem = -1;
                pressedBtn = -1;
                for (int i = 0; i < itemRects.Count; i++)
                    if (Util.Inflate(itemRects[i], Util.RoundI(3 * UiScale)).Contains(e.Location)) { pressedItem = i; break; }
                for (int i = 0; i < btnRects.Length; i++)
                    if (btnRects[i].Contains(e.Location)) { pressedBtn = i; break; }
                if (pressedItem >= 0) dragFrom = pressedItem;
                ShellConfig cfg = V2Shell.Config;
                if (pressedItem < 0 && pressedBtn < 0 && cfg != null && !cfg.DockLocked)
                {
                    dockDrag = true;
                    dockDragOffset = e.Location;
                    Capture = true;
                    Cursor = Cursors.SizeAll;
                    Log.Info("dock", "开始拖动 offset=" + e.Location.X + "," + e.Location.Y);
                    return;
                }
                if (pressedItem >= 0 || pressedBtn >= 0) Render();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dockDrag)
            {
                dockDrag = false;
                down = false;
                pressedItem = -1;
                pressedBtn = -1;
                Capture = false;
                Cursor = Cursors.Default;
                if (V2Shell.Config != null)
                {
                    V2Shell.Config.DockAutoHide = false;
                    V2Shell.Config.Save();
                }
                if (V2Shell.CollectorVisible()) V2Shell.KeepCollectorAboveDock(targetScreen);
                Log.Info("dock", "拖动结束 " + Location.X + "," + Location.Y);
                return;
            }
            if (!down || e.Button != MouseButtons.Left) return;
            down = false;
            if (dragging)
            {
                int from = dragFrom;
                int to = dragTo;
                dragging = false;
                dragFrom = -1;
                dragTo = -1;
                pressedItem = -1;
                pressedBtn = -1;
                if (from >= 0 && to >= 0 && V2Shell.MoveDockItem(from, to, targetScreen) > 0) Relayout();
                Render();
                return;
            }
            int pi = pressedItem;
            int pb = pressedBtn;
            pressedItem = -1;
            pressedBtn = -1;
            if (Math.Abs(e.X - downPoint.X) > 4 || Math.Abs(e.Y - downPoint.Y) > 4)
            {
                Render();
                return;
            }

            List<DockItem> items = Items();
            if (pi >= 0 && pi < itemRects.Count && pi < items.Count && itemRects[pi].Contains(e.Location))
            {
                Pulse(pi, -1);
                items[pi].Launch();
                return;
            }
            if (pb >= 0 && pb < btnRects.Length && btnRects[pb].Contains(e.Location))
            {
                Pulse(-1, pb);
                if (pb == 0) V2Shell.ToggleCollectorFromDock(targetScreen);
                else if (pb == 1) V2Shell.OpenHub(HubForm.ModeApps);
                else if (pb == 2) V2Shell.OpenHub(HubForm.ModeControl);
                else V2Shell.OpenSettings(3);
                return;
            }
            Render();
        }

        void Pulse(int item, int button)
        {
            bounceItem = item;
            bounceBtn = button;
            flashItem = item;
            bounceAt = Environment.TickCount;
            flashAt = Environment.TickCount;
            StartAnim();
            Render();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (autoTimer == null) return;
            if (!Visible) { autoTimer.Stop(); if (slideTimer != null) slideTimer.Stop(); if (runningTimer != null) runningTimer.Stop(); }
            else { if (!autoTimer.Enabled) autoTimer.Start(); if (runningTimer != null && !runningTimer.Enabled) runningTimer.Start(); }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (positionTimer != null) positionTimer.Stop();
            if (animTimer != null) animTimer.Stop();
            if (autoTimer != null) autoTimer.Stop();
            if (slideTimer != null) slideTimer.Stop();
            if (runningTimer != null) runningTimer.Stop();
            try { if (oleDrop != null) DropTarget.RevokeDragDrop(Handle); } catch { }
            base.OnFormClosed(e);
        }
    }
}
