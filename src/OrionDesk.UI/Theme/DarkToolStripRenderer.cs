using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace OrionDesk.UI.Theme
{
    /// <summary>
    /// 暗色 WinForms 工具条渲染器（托盘右键菜单），与组件视觉一致
    /// </summary>
    public class DarkToolStripRenderer : ToolStripProfessionalRenderer
    {
        private static readonly Color MenuBack = Color.FromArgb(255, 35, 37, 43);      // #23252B
        private static readonly Color ItemHover = Color.FromArgb(255, 45, 48, 56);     // #2D3038
        private static readonly Color ItemPressed = Color.FromArgb(255, 38, 41, 48);
        private static readonly Color BorderColor = Color.FromArgb(46, 255, 255, 255); // #2EFFFFFF
        private static readonly Color TextMain = Color.FromArgb(255, 255, 255, 255);
        private static readonly Color TextDim = Color.FromArgb(255, 139, 144, 156);
        private static readonly Color AccentColor = Color.FromArgb(255, 76, 141, 255); // #4C8DFF

        public DarkToolStripRenderer() : base(new DarkColorTable()) { }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(MenuBack);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var rect = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using var pen = new Pen(BorderColor);
            using var path = RoundedRect(rect, 8);
            e.Graphics.DrawPath(pen, path);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item;
            var rect = new Rectangle(4, 0, item.Width - 8, item.Height);

            if (item.Selected || item.Pressed)
            {
                using var brush = new SolidBrush(item.Pressed ? ItemPressed : ItemHover);
                using var path = RoundedRect(rect, 6);
                e.Graphics.FillPath(brush, path);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var color = e.Item.Enabled ? TextMain : TextDim;
            if (e.Item is ToolStripMenuItem { Checked: true })
                color = AccentColor;

            e.TextColor = color;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            var y = e.Item.Height / 2;
            using var pen = new Pen(Color.FromArgb(28, 255, 255, 255));
            e.Graphics.DrawLine(pen, 12, y, e.Item.Width - 12, y);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            var rect = new Rectangle(e.ImageRectangle.Left - 2, e.ImageRectangle.Top - 2,
                e.ImageRectangle.Width + 4, e.ImageRectangle.Height + 4);
            using var brush = new SolidBrush(Color.FromArgb(40, 76, 141, 255));
            using var path = RoundedRect(rect, 4);
            e.Graphics.FillPath(brush, path);

            using var pen = new Pen(AccentColor, 2f);
            var cx = rect.Left + rect.Width / 2f;
            var cy = rect.Top + rect.Height / 2f;
            e.Graphics.DrawLines(pen, new[]
            {
                new PointF(cx - 3, cy),
                new PointF(cx - 1, cy + 2.5f),
                new PointF(cx + 3.5f, cy - 2.5f)
            });
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = TextDim;
            base.OnRenderArrow(e);
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private class DarkColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => MenuBack;
            public override Color ImageMarginGradientBegin => MenuBack;
            public override Color ImageMarginGradientMiddle => MenuBack;
            public override Color ImageMarginGradientEnd => MenuBack;
            public override Color MenuBorder => BorderColor;
            public override Color MenuItemBorder => Color.Transparent;
            public override Color MenuItemSelected => ItemHover;
            public override Color MenuItemSelectedGradientBegin => ItemHover;
            public override Color MenuItemSelectedGradientEnd => ItemHover;
            public override Color MenuItemPressedGradientBegin => ItemPressed;
            public override Color MenuItemPressedGradientEnd => ItemPressed;
            public override Color SeparatorDark => Color.FromArgb(28, 255, 255, 255);
            public override Color SeparatorLight => Color.FromArgb(28, 255, 255, 255);
            public override Color CheckBackground => Color.FromArgb(40, 76, 141, 255);
            public override Color CheckSelectedBackground => Color.FromArgb(60, 76, 141, 255);
            public override Color CheckPressedBackground => Color.FromArgb(60, 76, 141, 255);
        }
    }
}
