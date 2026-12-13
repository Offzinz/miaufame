using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WarframeBuildForge
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(13, 16, 22);
        public static readonly Color Panel = Color.FromArgb(22, 27, 37);
        public static readonly Color Panel2 = Color.FromArgb(29, 36, 49);
        public static readonly Color Panel3 = Color.FromArgb(36, 45, 60);
        public static readonly Color Line = Color.FromArgb(44, 55, 74);
        public static readonly Color Text = Color.FromArgb(232, 238, 246);
        public static readonly Color Dim = Color.FromArgb(158, 171, 190);
        public static readonly Color Faint = Color.FromArgb(110, 124, 143);
        public static readonly Color Accent = Color.FromArgb(45, 212, 191);
        public static readonly Color AccentDark = Color.FromArgb(13, 84, 76);
        public static readonly Color Amber = Color.FromArgb(245, 178, 65);
        public static readonly Color Danger = Color.FromArgb(244, 114, 182);
        public static readonly Color Blue = Color.FromArgb(96, 165, 250);

        public static Font F(float s, FontStyle st) { return new Font("Segoe UI", s, st); }

        public static Color TierColor(string tier)
        {
            if (tier == null) return Dim;
            switch (tier.Trim().ToUpperInvariant())
            {
                case "S": return Color.FromArgb(251, 146, 60);
                case "A": return Color.FromArgb(52, 211, 153);
                case "B": return Color.FromArgb(96, 165, 250);
                case "C": return Color.FromArgb(167, 139, 250);
                default: return Dim;
            }
        }

        public static Color CategoryColor(string cat)
        {
            if (cat == null) return Dim;
            switch (cat)
            {
                case "Warframe": return Color.FromArgb(45, 212, 191);
                case "Primary": return Color.FromArgb(96, 165, 250);
                case "Secondary": return Color.FromArgb(244, 114, 182);
                case "Melee": return Color.FromArgb(251, 146, 60);
                default: return Dim;
            }
        }

        public static string CategoryPt(string cat)
        {
            switch (cat)
            {
                case "Warframe": return "Warframe";
                case "Primary": return "Primária";
                case "Secondary": return "Secundária";
                case "Melee": return "Melee";
                default: return cat ?? "";
            }
        }

        public static Color PolarityColor(string p)
        {
            if (p == null || p == "-" || p == "—" || p == "") return Color.FromArgb(120, 130, 145);
            switch (p.Trim().ToUpperInvariant())
            {
                case "V": return Color.FromArgb(244, 114, 182);
                case "D": return Color.FromArgb(96, 165, 250);
                case "R": return Color.FromArgb(52, 211, 153);
                case "Y": return Color.FromArgb(245, 178, 65);
                default: return Color.FromArgb(167, 139, 250);
            }
        }

        public static GraphicsPath Rounded(Rectangle r, int rad)
        {
            GraphicsPath g = new GraphicsPath();
            int d = rad * 2;
            if (rad <= 0) { g.AddRectangle(r); return g; }
            g.AddArc(r.X, r.Y, d, d, 180, 90);
            g.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            g.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            g.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            g.CloseFigure();
            return g;
        }

        public static void FillRounded(Graphics g, Rectangle r, int rad, Color c)
        {
            using (GraphicsPath p = Rounded(r, rad))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        public static void StrokeRounded(Graphics g, Rectangle r, int rad, Color c, float w)
        {
            using (GraphicsPath p = Rounded(r, rad))
            using (Pen pen = new Pen(c, w))
                g.DrawPath(pen, p);
        }

        public static Button MakeButton(string text, Color bg, Color fg, float size)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = bg;
            b.ForeColor = fg;
            b.Font = F(size, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.AutoSize = false;
            return b;
        }

        public static Label MakeLabel(string text, float size, FontStyle st, Color c)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = F(size, st);
            l.ForeColor = c;
            l.BackColor = Color.Transparent;
            l.AutoSize = true;
            return l;
        }

        public static TextBox MakeSearch(string placeholder)
        {
            TextBox t = new TextBox();
            t.Font = F(10, FontStyle.Regular);
            t.BackColor = Panel2;
            t.ForeColor = Text;
            t.BorderStyle = BorderStyle.FixedSingle;
            return t;
        }

        public static string Initials(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "?";
            string[] parts = s.Replace("(", " ").Replace(")", " ").Split(new char[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
        }

        public static Color HashColor(string s)
        {
            if (string.IsNullOrEmpty(s)) return Accent;
            int h = 0;
            foreach (char c in s) h = h * 31 + c;
            Color[] palette = new Color[] {
                Color.FromArgb(45,212,191), Color.FromArgb(96,165,250), Color.FromArgb(244,114,182),
                Color.FromArgb(251,146,60), Color.FromArgb(167,139,250), Color.FromArgb(52,211,153),
                Color.FromArgb(245,178,65), Color.FromArgb(248,113,113) };
            int i = Math.Abs(h) % palette.Length;
            return palette[i];
        }
    }

    // Painel com cantos arredondados desenhados (grid de cards, slots de mod)
    // Otimização: o recorte arredondado vira Region (uma vez por tamanho/raio);
    // o paint só preenche retângulo clipado (barato no scroll da grade).
    public class RoundPanel : Panel
    {
        public int Radius = 12;
        public Color Fill = Theme.Panel;
        public Color Border = Theme.Line;
        int regionRadius = -1;
        public RoundPanel() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width > 4 && Height > 4 && regionRadius != Radius)
            {
                regionRadius = Radius;
                Rectangle rr = new Rectangle(0, 0, Width, Height);
                using (GraphicsPath gp = Theme.Rounded(rr, Radius))
                {
                    Region old = Region;
                    Region = new Region(gp);
                    if (old != null) old.Dispose();
                }
            }
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (SolidBrush b = new SolidBrush(Fill)) g.FillRectangle(b, ClientRectangle);
            if (Border != Color.Transparent) Theme.StrokeRounded(g, r, Radius, Border, 1f);
            base.OnPaint(e);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { /* mantém fundo do pai */ }
    }

    // Grade com buffer duplo real (rolagem suave com centenas de cards)
    public class FlowGrid : FlowLayoutPanel
    {
        public FlowGrid() { DoubleBuffered = true; }
    }

    // Barra superior com gradiente + linha accent embaixo
    public class GradientPanel : Panel
    {
        public GradientPanel() { DoubleBuffered = true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (LinearGradientBrush br = new LinearGradientBrush(ClientRectangle, Theme.Panel2, Theme.Panel, LinearGradientMode.Horizontal))
                g.FillRectangle(br, ClientRectangle);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, Theme.Accent)))
                g.FillRectangle(b, 0, Height - 2, Width, 2);
            base.OnPaint(e);
        }
    }

    // Avatar: imagem real do item (wiki) recortada em quadrado arredondado;
    // sem imagem, desenha monograma procedural com iniciais.
    public class Avatar : Control
    {
        public string Caption = "";
        public Color AccentColor = Theme.Accent;
        public Image ItemImage = null;
        public string ItemKey = null;
        public string ModKey = null;
        Bitmap scaledCache = null;
        Image scaledSrc = null;
        int scaledSize = 0;
        public Avatar() { DoubleBuffered = true; Width = 52; Height = 52; }
        protected override void Dispose(bool disposing)
        {
            if (disposing && scaledCache != null) { scaledCache.Dispose(); scaledCache = null; }
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (ItemImage == null && ModKey != null) ItemImage = DataStore.GetModImage(ModKey);
            if (ItemImage == null && ItemKey != null) ItemImage = DataStore.GetItemImage(ItemKey);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (ItemImage != null)
            {
                // bitmap já escalado p/ este tamanho (1x por avatar; repaints só copiam pixels)
                if (scaledCache == null || scaledSrc != ItemImage || scaledSize != Width)
                {
                    scaledSrc = ItemImage;
                    scaledSize = Width;
                    if (scaledCache != null) scaledCache.Dispose();
                    scaledCache = new Bitmap(Math.Max(1, Width), Math.Max(1, Height));
                    using (Graphics sg = Graphics.FromImage(scaledCache))
                    {
                        sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        sg.SmoothingMode = SmoothingMode.AntiAlias;
                        float scale = Math.Max((float)Width / ItemImage.Width, (float)Height / ItemImage.Height);
                        int iw = (int)(ItemImage.Width * scale);
                        int ih = (int)(ItemImage.Height * scale);
                        sg.DrawImage(ItemImage, (Width - iw) / 2, (Height - ih) / 2, iw, ih);
                    }
                }
                using (GraphicsPath p = Theme.Rounded(r, 10))
                {
                    g.SetClip(p);
                    g.DrawImageUnscaled(scaledCache, 0, 0);
                    g.ResetClip();
                }
                Theme.StrokeRounded(g, r, 10, Color.FromArgb(90, Theme.Accent), 1.5f);
                return;
            }
            Color c1 = AccentColor;
            Color c2 = Color.FromArgb(Math.Max(10, c1.R * 45 / 100), Math.Max(10, c1.G * 45 / 100), Math.Max(10, c1.B * 45 / 100));
            using (LinearGradientBrush br = new LinearGradientBrush(r, c2, c1, LinearGradientMode.ForwardDiagonal))
            using (GraphicsPath p = Theme.Rounded(r, 12))
                g.FillPath(br, p);
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                using (Font f = Theme.F(Math.Max(11, Width / 4.2f), FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(Color.White))
                    g.DrawString(Caption, f, b, r, sf);
            }
        }
    }

    // Combo escuro customizado (o ComboBox padrão do Windows ignora a cor de fundo e fica branco)
    public class DarkCombo : Button
    {
        public class ItemCollection
        {
            public List<string> List = new List<string>();
            public void AddRange(string[] items) { if (items != null) List.AddRange(items); }
            public int Count { get { return List.Count; } }
            public string this[int i] { get { return List[i]; } }
        }

        public ItemCollection Items = new ItemCollection();
        int sel = -1;
        bool suppressClick = false;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return sel; }
            set
            {
                int v = value;
                if (v >= Items.Count) v = Items.Count - 1;
                if (v == sel) { UpdateText(); return; }
                sel = v;
                UpdateText();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public object SelectedItem
        {
            get { return sel >= 0 && sel < Items.Count ? (object)Items.List[sel] : null; }
            set
            {
                if (value == null) { sel = -1; UpdateText(); return; }
                int i = Items.List.IndexOf(value.ToString());
                SelectedIndex = i;
            }
        }

        public DarkCombo()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Theme.Panel2;
            ForeColor = Theme.Text;
            Font = Theme.F(9.5f, FontStyle.Regular);
            TextAlign = ContentAlignment.MiddleLeft;
            Cursor = Cursors.Hand;
            Click += delegate
            {
                if (suppressClick) { suppressClick = false; return; }
                if (Items.Count == 0) return;
                SelectedIndex = (sel + 1) % Items.Count;
            };
            MouseDown += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right && Items.Count > 0)
                {
                    suppressClick = true;
                    ContextMenuStrip menu = new ContextMenuStrip();
                    menu.BackColor = Theme.Panel2;
                    menu.ForeColor = Theme.Text;
                    foreach (string it in Items.List)
                    {
                        string captured = it;
                        ToolStripMenuItem mi = new ToolStripMenuItem(captured);
                        mi.BackColor = Theme.Panel2;
                        mi.ForeColor = Theme.Text;
                        mi.Click += delegate { SelectedIndex = Items.List.IndexOf(captured); };
                        menu.Items.Add(mi);
                    }
                    menu.Show(this, new Point(0, Height));
                }
            };
        }

        void UpdateText()
        {
            Text = (sel >= 0 && sel < Items.Count ? Items.List[sel] : "") + "   ▾";
        }
    }

    // Barra de stat (Dano/Sobrevivência/Utilidade/Farm)
    public class StatBar : Control
    {
        public string LabelText = "";
        public int Value = 0;
        public Color BarColor = Theme.Accent;
        public StatBar() { DoubleBuffered = true; Height = 22; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Font f = Theme.F(8.5f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Theme.Dim))
                g.DrawString(LabelText, f, b, new RectangleF(0, 2, 92, 16));
            Rectangle track = new Rectangle(96, 6, Math.Max(30, Width - 140), 9);
            Theme.FillRounded(g, track, 4, Theme.Panel3);
            int w = (int)(track.Width * Math.Max(0, Math.Min(100, Value)) / 100.0);
            if (w > 6)
            {
                Rectangle fill = new Rectangle(track.X, track.Y, w, track.Height);
                Theme.FillRounded(g, fill, 4, BarColor);
            }
            using (Font f = Theme.F(8.5f, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Theme.Text))
                g.DrawString(Value + "", f, b, new RectangleF(Width - 38, 2, 36, 16));
        }
    }
}
