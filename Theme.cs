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
            b.Resize += delegate
            {
                if (b.Width < 8 || b.Height < 8 || b.IsDisposed) return;
                int rad = Math.Min(18, b.Height / 2);
                using (GraphicsPath p = Rounded(new Rectangle(0, 0, b.Width, b.Height), rad))
                {
                    Region old = b.Region;
                    b.Region = new Region(p);
                    if (old != null) old.Dispose();
                }
            };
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

    // Barra de rolagem vertical customizada (trilho pill + polegar arredondado, arrastável)
    public class VScrollBar : Control
    {
        public int ViewH = 0;
        public int ContentH = 0;
        public int Pos = 0;
        public Action<int> OnScrollTo;
        bool dragging = false;
        int dragOff = 0;
        public VScrollBar()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
        }
        int MaxScroll() { return Math.Max(0, ContentH - ViewH); }
        int ThumbH()
        {
            if (MaxScroll() <= 0 || ContentH <= 0) return Math.Max(10, Height - 8);
            int h = (int)(Height * (float)ViewH / ContentH);
            return Math.Max(28, Math.Min(Height - 8, h));
        }
        int ThumbY(int th)
        {
            int max = MaxScroll();
            if (max <= 0) return 4;
            return 4 + (int)((Height - th - 8) * (float)Pos / max);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int th = ThumbH();
            int ty = ThumbY(th);
            if (e.Y >= ty && e.Y <= ty + th)
            {
                dragging = true;
                dragOff = e.Y - ty;
            }
            else if (OnScrollTo != null)
            {
                int max = MaxScroll();
                float r = Height > 0 ? (float)e.Y / Height : 0f;
                OnScrollTo((int)(r * max));
            }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging && OnScrollTo != null)
            {
                int max = MaxScroll();
                float r = Height > 0 ? (float)(e.Y - dragOff) / Height : 0f;
                OnScrollTo((int)(r * max));
            }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int tw = Math.Max(4, Width - 8);
            Rectangle track = new Rectangle(4, 4, tw, Math.Max(10, Height - 8));
            Theme.FillRounded(g, track, tw / 2, Theme.Panel2);
            int th = ThumbH();
            int ty = ThumbY(th);
            Rectangle thumb = new Rectangle(4, ty, tw, th);
            Theme.FillRounded(g, thumb, tw / 2, dragging ? Theme.Accent : Theme.AccentDark);
        }
    }

    // Item de menu lateral: arredondado, com bolinha de cor, nome e contador em pill.
    public class MenuItem : Control
    {
        public string TextVal = "";
        public string CountVal = "";
        public Color DotColor = Theme.Faint;
        public bool Selected = false;
        bool hover = false;
        public MenuItem()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Height = 36;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(1, 1, Width - 2, Height - 2);
            Color fill = Selected ? Theme.AccentDark : (hover ? Theme.Panel3 : Theme.Panel2);
            Theme.FillRounded(g, r, 11, fill);
            if (Selected) Theme.StrokeRounded(g, r, 11, Theme.Accent, 1.5f);
            int cy = Height / 2;
            using (SolidBrush b = new SolidBrush(Selected ? Theme.Accent : DotColor))
                g.FillEllipse(b, 13, cy - 5, 10, 10);
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                using (Font f = Theme.F(10, Selected ? FontStyle.Bold : FontStyle.Regular))
                using (SolidBrush b = new SolidBrush(Selected ? Theme.Accent : Theme.Text))
                    g.DrawString(TextVal, f, b, new RectangleF(32, 0, Width - 96, Height), sf);
            }
            if (!string.IsNullOrEmpty(CountVal))
            {
                using (Font f = Theme.F(8.5f, FontStyle.Bold))
                {
                    SizeF ts = g.MeasureString(CountVal, f);
                    int pw = (int)ts.Width + 16;
                    Rectangle pr = new Rectangle(Width - pw - 10, cy - 10, pw, 20);
                    Theme.FillRounded(g, pr, 10, Selected ? Theme.Panel3 : Theme.Panel3);
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        using (SolidBrush b = new SolidBrush(Selected ? Theme.Accent : Theme.Dim))
                            g.DrawString(CountVal, f, b, pr, sf);
                    }
                }
            }
        }
    }

    // Chip selecionável (pill) para filtros e abas
    public class Chip : Control
    {
        public string TextVal = "";
        public bool Selected = false;
        bool hover = false;
        public Chip()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Height = 30;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(1, 1, Width - 2, Height - 2);
            int rad = Height / 2;
            Color fill = Selected ? Theme.AccentDark : (hover ? Theme.Panel3 : Theme.Panel2);
            Theme.FillRounded(g, r, rad, fill);
            if (Selected) Theme.StrokeRounded(g, r, rad, Theme.Accent, 1.5f);
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                using (Font f = Theme.F(9.5f, Selected ? FontStyle.Bold : FontStyle.Regular))
                using (SolidBrush b = new SolidBrush(Selected ? Theme.Accent : (hover ? Theme.Text : Theme.Dim)))
                    g.DrawString(TextVal, f, b, r, sf);
            }
        }
    }

    // Checkbox arredondado customizado (checklist de farm)
    public class FarmCheck : Control
    {
        public string TextVal = "";
        public bool Checked = false;
        public event EventHandler CheckedChanged;
        bool hover = false;
        public FarmCheck()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Height = 24;
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
            Click += delegate
            {
                Checked = !Checked;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(2, 2, 20, 20);
            Theme.FillRounded(g, box, 6, Checked ? Theme.Accent : Theme.Panel2);
            Theme.StrokeRounded(g, box, 6, Checked ? Theme.Accent : (hover ? Theme.Accent : Theme.Line), 1.5f);
            if (Checked)
            {
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    using (Font f = Theme.F(12, FontStyle.Bold))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(8, 30, 27)))
                        g.DrawString("✓", f, b, box, sf);
                }
            }
            using (StringFormat sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                using (Font f = Theme.F(10.5f, FontStyle.Bold))
                using (SolidBrush b = new SolidBrush(ForeColor))
                    g.DrawString(TextVal, f, b, new RectangleF(30, 0, Width - 30, Height), sf);
            }
        }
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
                int rad = Math.Max(6, Math.Min(16, Width / 4));
                using (GraphicsPath p = Theme.Rounded(r, rad))
                {
                    g.SetClip(p);
                    g.DrawImageUnscaled(scaledCache, 0, 0);
                    g.ResetClip();
                }
                Theme.StrokeRounded(g, r, rad, Color.FromArgb(90, Theme.Accent), 1.5f);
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
