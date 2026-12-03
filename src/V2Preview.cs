// Liuli v2 · 离屏预览：不显示窗口，把 Dock/灵动岛画到 PNG，供视觉评审与留档。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Liuli
{
    static class V2Preview
    {
        public static int Run(string[] args)
        {
            try
            {
                ShellConfig c = ShellConfig.Load();
                V2Shell.Config = c;
                Theme.BlurPct = Util.Clamp(c.BlurPct, 10, 100);
                Theme.GlassPct = Util.Clamp(c.GlassPct, 20, 140);
                Backdrop.Start();
                c.ApplyTheme();
                V2Shell.Stats = SysStats.Sample();
                V2Shell.Weather = new WeatherService();
                V2Shell.Weather.LoadCache();

                DockForm dock = new DockForm();
                IntPtr dh = dock.Handle;
                dock.PreviewReveal();
                dock.PreviewHide();
                Console.WriteLine("dockHidden top=" + dock.Top + " screenBottom=" + Screen.PrimaryScreen.Bounds.Bottom);
                dock.PreviewReveal();
                dock.Render();
                Console.WriteLine("dockRunning=" + dock.RunningNamesPublic());

                IslandForm island = new IslandForm();
                IntPtr ih = island.Handle;
                island.ExpandForPreview();

                string dir = Path.Combine(Paths.Base, "..\\docs\\screens\\v2");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "m1-preview.png");
                SaveShot(dock, island, file);

                dock.PreviewPress(4);
                island.PreviewPressBtn(2);
                string pressedFile = Path.Combine(dir, "m1-preview-pressed.png");
                SaveShot(dock, island, pressedFile);

                string reorderFile = SaveReorderStrip(dock, dir);
                string hoverFile = SaveHoverCompare(dock, dir);

                dock.Dispose();
                island.Dispose();
                string presetFile = SavePresetStrip(c, dir);
                Console.WriteLine("preview=" + file + " " + new FileInfo(file).Length + "B");
                Console.WriteLine("preview=" + pressedFile + " " + new FileInfo(pressedFile).Length + "B");
                Console.WriteLine("preview=" + reorderFile + " " + new FileInfo(reorderFile).Length + "B");
                Console.WriteLine("preview=" + hoverFile + " " + new FileInfo(hoverFile).Length + "B");
                Console.WriteLine("preview=" + presetFile + " " + new FileInfo(presetFile).Length + "B");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("preview failed: " + ex);
                return 2;
            }
        }

        static string SaveHoverCompare(DockForm dock, string dir)
        {
            dock.PreviewHover(-1);
            Bitmap normal = dock.Snapshot();
            dock.PreviewHover(3);
            Bitmap hovered = dock.Snapshot();

            int pad = 20, labelH = 26, scale = 2;
            int w = (normal == null ? 0 : normal.Width * scale) + pad * 2;
            int h = pad + 2 * ((normal == null ? 0 : normal.Height * scale) + labelH + pad);
            Bitmap shot = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            string[] labels = { "普通态", "悬停态 · 第 4 项" };
            using (Graphics g = Graphics.FromImage(shot))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                    Theme.Material.PreviewTop, Theme.Material.PreviewBottom, 90f))
                    g.FillRectangle(b, new Rectangle(0, 0, w, h));
                Font font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    using (SolidBrush text = new SolidBrush(Theme.Material.PreviewText))
                    {
                        int y = pad;
                        for (int i = 0; i < 2; i++)
                        {
                            g.DrawString(labels[i], font, text, new RectangleF(0, y, w, labelH), sf);
                            Bitmap bmp = i == 0 ? normal : hovered;
                            if (bmp != null)
                                g.DrawImage(bmp, pad, y + labelH, bmp.Width * scale, bmp.Height * scale);
                            y += (normal == null ? 0 : normal.Height * scale) + labelH + pad;
                        }
                    }
                }
                font.Dispose();
            }
            string file = Path.Combine(dir, "m2-dock-hover.png");
            shot.Save(file, ImageFormat.Png);
            shot.Dispose();
            if (normal != null) normal.Dispose();
            if (hovered != null) hovered.Dispose();
            return file;
        }

        static string SaveReorderStrip(DockForm dock, string dir)
        {
            int[] slots = { 0, 4, 8 };
            string[] labels = { "插入到开头", "插入到中间", "插入到末尾" };
            Bitmap[] snaps = new Bitmap[3];
            for (int i = 0; i < 3; i++)
            {
                dock.PreviewDrag(3, slots[i]);
                snaps[i] = dock.Snapshot();
            }

            int pad = 20, labelH = 26, scale = 2;
            int w = (snaps[0] == null ? 0 : snaps[0].Width * scale) + pad * 2;
            int h = pad + 3 * ((snaps[0] == null ? 0 : snaps[0].Height * scale) + labelH + pad);
            Bitmap shot = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(shot))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                    Theme.Material.PreviewTop, Theme.Material.PreviewBottom, 90f))
                    g.FillRectangle(b, new Rectangle(0, 0, w, h));
                Font font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    using (SolidBrush text = new SolidBrush(Theme.Material.PreviewText))
                    {
                        int y = pad;
                        for (int i = 0; i < 3; i++)
                        {
                            g.DrawString(labels[i], font, text, new RectangleF(0, y, w, labelH), sf);
                            if (snaps[i] != null)
                                g.DrawImage(snaps[i], pad, y + labelH, snaps[i].Width * scale, snaps[i].Height * scale);
                            y += (snaps[i] == null ? 0 : snaps[i].Height * scale) + labelH + pad;
                        }
                    }
                }
                font.Dispose();
            }
            string file = Path.Combine(dir, "m2-dock-reorder.png");
            shot.Save(file, ImageFormat.Png);
            shot.Dispose();
            for (int i = 0; i < 3; i++) if (snaps[i] != null) snaps[i].Dispose();
            return file;
        }

        static string SavePresetStrip(ShellConfig c, string dir)
        {
            string[] presets = { "small", "standard", "large" };
            string[] labels = { "小", "标准", "大" };
            Bitmap[] snaps = new Bitmap[3];
            DockForm[] forms = new DockForm[3];
            int maxW = 0, maxH = 0;
            for (int i = 0; i < 3; i++)
            {
                c.DockPreset = presets[i];
                DockForm d = new DockForm();
                IntPtr h = d.Handle;
                d.PreviewReveal();
                d.Render();
                forms[i] = d;
                snaps[i] = d.Snapshot();
                if (snaps[i] != null)
                {
                    maxW = Math.Max(maxW, snaps[i].Width);
                    maxH = Math.Max(maxH, snaps[i].Height);
                }
                Console.WriteLine("dockPreset " + presets[i] + "=" + (snaps[i] == null ? "null" : snaps[i].Width + "x" + snaps[i].Height));
            }
            c.DockPreset = "standard";

            int pad = 24, labelH = 24;
            int width = maxW + pad * 2;
            int height = pad + 3 * (maxH + labelH + pad);
            Bitmap shot = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(shot))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, width, height),
                    Theme.Material.PreviewTop, Theme.Material.PreviewBottom, 90f))
                    g.FillRectangle(b, new Rectangle(0, 0, width, height));
                Font font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    using (SolidBrush text = new SolidBrush(Theme.Material.PreviewText))
                    {
                        int y = pad;
                        for (int i = 0; i < 3; i++)
                        {
                            g.DrawString(labels[i], font, text, new RectangleF(0, y, width, labelH), sf);
                            if (snaps[i] != null) g.DrawImage(snaps[i], (width - snaps[i].Width) / 2, y + labelH, snaps[i].Width, snaps[i].Height);
                            y += maxH + labelH + pad;
                        }
                    }
                }
                font.Dispose();
            }
            string file = Path.Combine(dir, "m2-dock-presets.png");
            shot.Save(file, ImageFormat.Png);
            shot.Dispose();
            for (int i = 0; i < 3; i++)
            {
                if (forms[i] != null) forms[i].Dispose();
                if (snaps[i] != null) snaps[i].Dispose();
            }
            return file;
        }

        static void SaveShot(DockForm dock, IslandForm island, string file)
        {
            Rectangle screen = Screen.PrimaryScreen.Bounds;
            Bitmap shot = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(shot))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                if (Backdrop.Source != null) g.DrawImage(Backdrop.Source, screen);
                else
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(screen, Theme.Material.PreviewTop, Theme.Material.PreviewBottom, 90f))
                        g.FillRectangle(b, screen);
                }

                Bitmap bmp = dock.Snapshot();
                if (bmp != null)
                {
                    g.DrawImage(bmp, dock.Left, dock.Top, bmp.Width, bmp.Height);
                    bmp.Dispose();
                }
                bmp = island.Snapshot();
                if (bmp != null)
                {
                    g.DrawImage(bmp, island.Left, island.Top, bmp.Width, bmp.Height);
                    bmp.Dispose();
                }
            }
            shot.Save(file, ImageFormat.Png);
            shot.Dispose();
        }
    }
}
