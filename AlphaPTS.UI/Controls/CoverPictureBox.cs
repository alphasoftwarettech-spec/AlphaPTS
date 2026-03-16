using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AlphaPTS.UI.Controls
{
    public class CoverPictureBox : PictureBox
    {
        public CoverPictureBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.ResizeRedraw, true);
            UpdateStyles();
        }

        public new Image Image
        {
            get => base.Image;
            set
            {
                base.Image = value;
                Invalidate();
            }
        }

        protected override void OnResize(System.EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            pevent.Graphics.Clear(BackColor);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);

            var target = ClientRectangle;
            if (target.Width <= 0 || target.Height <= 0)
                return;

            if (Image == null)
            {
                if (BorderStyle == BorderStyle.FixedSingle)
                    ControlPaint.DrawBorder(e.Graphics, target, Color.DarkGray, ButtonBorderStyle.Solid);
                return;
            }

            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var img = Image;
            float scale = System.Math.Max((float)target.Width / img.Width, (float)target.Height / img.Height);
            int drawWidth = (int)System.Math.Ceiling(img.Width * scale);
            int drawHeight = (int)System.Math.Ceiling(img.Height * scale);
            int x = target.X + (target.Width - drawWidth) / 2;
            int y = target.Y + (target.Height - drawHeight) / 2;

            e.Graphics.DrawImage(img, new Rectangle(x, y, drawWidth, drawHeight));

            if (BorderStyle == BorderStyle.FixedSingle)
                ControlPaint.DrawBorder(e.Graphics, target, Color.DarkGray, ButtonBorderStyle.Solid);
        }
    }
}
