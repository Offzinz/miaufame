using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WarframeBuildForge
{
    public class MainForm : Form
    {
        BuildDatabase db;
        UserData user;
        List<BuildDef> allBuilds = new List<BuildDef>();
        string selectedCat = "All";
        BuildDef current = null;
        string currentTab = "overview";

        // topo
        TextBox txtSearch;
        Action layoutTop;
        Label lblDbInfo;
        // lateral
        Dictionary<string, MenuItem> catButtons = new Dictionary<string, MenuItem>();
        List<Chip> tierChips = new List<Chip>();
        string tierFilter = "";
        bool steelOn = false;
        int sortMode = 0;
        Chip chipSteel, chipSort;
        Panel sideDivider;
        readonly string[] sortLabels = new string[] { "Ordenar: Tier", "Ordenar: Nome", "Ordenar: Menos Forma", "Ordenar: Mais Forma" };
        // grade
        Panel contentArea, gridHost, gridViewport;
        VScrollBar gridScroll;
        int gridScrollY = 0;
        Panel topPanel, sidePanel;
        int lastGridCols = 0;
        bool formShown = false;
        bool gridRefreshPending = false;

        static void ClearAndDispose(Control parent)
        {
            while (parent.Controls.Count > 0)
            {
                Control c = parent.Controls[0];
                parent.Controls.Remove(c);
                c.Dispose();
            }
        }
        FlowLayoutPanel grid;
        Label lblGridCount;
        // detalhe
        Panel detailPanel, detailContent;
        Panel secOverview, secMods, secVariations, secFarm, secHow, secSynergy;
        Dictionary<string, Chip> tabButtons = new Dictionary<string, Chip>();
        Label lblFarmProgress;
        Panel farmProgressFill;
        FlowLayoutPanel farmList;

        public MainForm()
        {
            Text = "MiauFrame — Warframe Builds (portátil)";
            try { System.Drawing.Icon appIcon = DataStore.GetFormIcon(); if (appIcon != null) Icon = appIcon; } catch { }
            Width = 1280; Height = 820;
            MinimumSize = new Size(1020, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            Font = Theme.F(9.5f, FontStyle.Regular);
            KeyPreview = true;

            string source;
            db = DataStore.LoadDatabase(out source);
            user = DataStore.LoadUser();
            listView = user.listView;
            tierFilter = user.tierFilter ?? "";
            steelOn = user.steelOn;
            sortMode = Math.Max(0, Math.Min(3, user.sortMode));
            if (user.windowW >= 1020 && user.windowH >= 620) { Width = user.windowW; Height = user.windowH; }
            if (user.windowMaximized) WindowState = FormWindowState.Maximized;
            RebuildAllBuilds();
            ApplyFavorites();

            BuildTop();
            BuildSidebar();
            BuildGrid();
            BuildDetail();

            SetDbInfo("Base v" + (db.version ?? "?"), "Base v" + (db.version ?? "?") + " • " + source + "\n" + (db.gameNote ?? ""));
            Resize += delegate { LayoutMain(); };
            LayoutMain();
            // a grade (744 cards) é montada no OnLoad, com os tamanhos já finais
            UpdateCatCounts();

            // checagem silenciosa de update do app (se houver URL configurada)
            if (!string.IsNullOrWhiteSpace(user.updateUrl))
            {
                Thread t = new Thread(delegate() { Thread.Sleep(1800); BeginInvoke(new Action(delegate() { CheckAppUpdate(false); })); });
                t.IsBackground = true; t.Start();
            }
        }

        // ---------------- construção ----------------
        // Layout manual (sem Dock): topo na largura toda, lateral abaixo do topo,
        // conteúdo ao lado da lateral. Evita surpresas da ordem de docking.
        void LayoutMain()
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            if (topPanel != null) topPanel.SetBounds(0, 0, w, 64);
            if (sidePanel != null) sidePanel.SetBounds(0, 64, 222, Math.Max(0, h - 64));
            if (sideDivider != null) sideDivider.SetBounds(222, 64, 1, Math.Max(0, h - 64));
            if (contentArea != null) contentArea.SetBounds(222, 64, Math.Max(0, w - 222), Math.Max(0, h - 64));
        }

        void BuildTop()
        {
            GradientPanel top = new GradientPanel();
            topPanel = top;
            top.Height = 64; top.BackColor = Theme.Panel;
            Controls.Add(top);

            Avatar logo = new Avatar();
            logo.Caption = "MF"; logo.AccentColor = Theme.Accent;
            try { System.Drawing.Image li = DataStore.GetAppIconImage(); if (li != null) logo.ItemImage = li; } catch { }
            logo.Size = new Size(40, 40); logo.Location = new Point(14, 12);
            top.Controls.Add(logo);

            Label title = Theme.MakeLabel("MIAUFRAME", 15, FontStyle.Bold, Theme.Text);
            title.Location = new Point(64, 8); top.Controls.Add(title);
            Label sub = Theme.MakeLabel("Warframe • monte suas builds • v" + DataStore.CurrentVersion, 8.5f, FontStyle.Regular, Theme.Dim);
            sub.Location = new Point(64, 34); top.Controls.Add(sub);

            txtSearch = Theme.MakeSearch("");
            txtSearch.AutoSize = false;
            txtSearch.Tag = "Buscar build, mod ou item... (Ctrl+F)";
            txtSearch.PlaceholderTextCompat((string)txtSearch.Tag);
            searchTimer = new System.Windows.Forms.Timer();
            searchTimer.Interval = 180;
            searchTimer.Tick += delegate { searchTimer.Stop(); RefreshGrid(); };
            txtSearch.TextChanged += delegate { searchTimer.Stop(); searchTimer.Start(); };
            // o TextBox ignora Size nesta configuração (largura preferida do texto);
            // quem controla a largura é o painel host, com o TextBox em Dock=Fill.
            RoundPanel searchHost = new RoundPanel();
            searchHost.Location = new Point(385, 17); searchHost.Size = new Size(300, 30);
            searchHost.Fill = Theme.Panel2; searchHost.Border = Theme.Line; searchHost.Radius = 15;
            searchHost.Padding = new Padding(4, 2, 4, 2);
            txtSearch.BorderStyle = BorderStyle.None;
            txtSearch.Dock = DockStyle.Fill;
            searchHost.Controls.Add(txtSearch);
            top.Controls.Add(searchHost);

            Button btnNew = Theme.MakeButton("+ Nova Build", Theme.Accent, Color.FromArgb(8, 30, 27), 9.5f);
            btnNew.Size = new Size(118, 34); btnNew.Location = new Point(706, 15);
            btnNew.Click += delegate { OpenBuilder(null); };
            top.Controls.Add(btnNew);

            Button btnUpdate = Theme.MakeButton("⟳ Atualizar", Theme.Panel3, Theme.Amber, 9.5f);
            btnUpdate.Size = new Size(130, 34); btnUpdate.Location = new Point(832, 15);
            btnUpdate.Click += delegate
            {
                ContextMenuStrip menu = new ContextMenuStrip();
                menu.BackColor = Theme.Panel2;
                menu.ForeColor = Theme.Text;
                ToolStripMenuItem i1 = new ToolStripMenuItem("⟳ Dados do jogo (builds e meta)");
                i1.BackColor = Theme.Panel2; i1.ForeColor = Theme.Text;
                i1.Click += delegate { DownloadData(true); };
                menu.Items.Add(i1);
                ToolStripMenuItem i2 = new ToolStripMenuItem("⬆ Novo App (versão do programa)");
                i2.BackColor = Theme.Panel2; i2.ForeColor = Theme.Text;
                i2.Click += delegate { CheckAppUpdate(true); };
                menu.Items.Add(i2);
                menu.Show(btnUpdate, new Point(0, btnUpdate.Height));
            };
            top.Controls.Add(btnUpdate);

            Button btnCfg = Theme.MakeButton("⚙", Theme.Panel3, Theme.Text, 12f);
            btnCfg.Size = new Size(38, 34); btnCfg.Location = new Point(1074, 15);
            btnCfg.Click += delegate { OpenSettings(); };
            top.Controls.Add(btnCfg);

            Button btnHelp = Theme.MakeButton("? Como usar", Theme.Panel3, Theme.Accent, 9.5f);
            btnHelp.Size = new Size(112, 34); btnHelp.Location = new Point(1120, 15);
            btnHelp.Click += delegate { OpenHelp(); };
            top.Controls.Add(btnHelp);
            sharedTip.SetToolTip(btnUpdate, "Atualizar dados do jogo ou versão do app");
            sharedTip.SetToolTip(btnCfg, "Configurações (URLs de atualização)");
            sharedTip.SetToolTip(btnHelp, "Como usar o MiauFrame");
            sharedTip.SetToolTip(btnNew, "Criar minha própria build (Ctrl+N)");

            layoutTop = delegate
            {
                int w = top.ClientSize.Width;
                btnHelp.Location = new Point(w - 126, 15);
                btnCfg.Location = new Point(w - 172, 15);
                btnUpdate.Location = new Point(w - 310, 15);
                btnNew.Location = new Point(w - 436, 15);
                int sw = Math.Max(160, (w - 436) - 385 - 12);
                txtSearch.AutoSize = false;
                searchHost.Size = new Size(sw, 30);
            };
            top.Resize += delegate { layoutTop(); };
        }

        void BuildSidebar()
        {
            Panel side = new Panel();
            sidePanel = side;
            side.Width = 222; side.BackColor = Theme.Panel;
            Controls.Add(side);
            sideDivider = new Panel();
            sideDivider.BackColor = Theme.Line;
            Controls.Add(sideDivider);

            int y = 14;
            Label h = Theme.MakeLabel("CATEGORIAS", 9, FontStyle.Bold, Theme.Faint);
            h.Location = new Point(16, y); side.Controls.Add(h); y += 26;

            string[] cats = new string[] { "All", "Warframe", "Primary", "Secondary", "Melee", "Fav", "Mine" };
            string[] names = new string[] { "Todas as builds", "Warframes", "Primárias", "Secundárias", "Melee", "★ Favoritas", "❖ Minhas builds" };
            Color[] dots = new Color[] { Theme.Accent, Theme.CategoryColor("Warframe"), Theme.CategoryColor("Primary"), Theme.CategoryColor("Secondary"), Theme.CategoryColor("Melee"), Theme.Amber, Theme.Danger };
            for (int i = 0; i < cats.Length; i++)
            {
                string cat = cats[i];
                MenuItem mi = new MenuItem();
                mi.TextVal = names[i];
                mi.DotColor = dots[i];
                mi.Size = new Size(198, 36); mi.Location = new Point(12, y);
                mi.Click += delegate(object s, EventArgs e) { selectedCat = cat; RefreshCatButtons(); RefreshGrid(); };
                side.Controls.Add(mi);
                catButtons[cat] = mi;
                y += 42;
            }

            y += 10;
            Label hf = Theme.MakeLabel("FILTROS", 9, FontStyle.Bold, Theme.Faint);
            hf.Location = new Point(16, y); side.Controls.Add(hf); y += 24;

            Label lt = Theme.MakeLabel("TIER", 8.5f, FontStyle.Bold, Theme.Faint);
            lt.Location = new Point(16, y); side.Controls.Add(lt); y += 20;
            FlowLayoutPanel tierFlow = new FlowLayoutPanel();
            tierFlow.Location = new Point(16, y); tierFlow.Size = new Size(190, 68);
            tierFlow.WrapContents = true; tierFlow.BackColor = Theme.Panel; tierFlow.Padding = new Padding(0);
            side.Controls.Add(tierFlow);
            string[] tierVals = new string[] { "", "S", "A", "B", "C" };
            string[] tierNames = new string[] { "Todos", "S", "A", "B", "C" };
            for (int t = 0; t < tierVals.Length; t++)
            {
                Chip ch = new Chip();
                ch.TextVal = tierNames[t];
                ch.Tag = tierVals[t];
                ch.Selected = (tierVals[t] == (tierFilter ?? ""));
                ch.Size = new Size(t == 0 ? 58 : 36, 28);
                ch.Margin = new Padding(0, 0, 6, 6);
                string tv = tierVals[t];
                ch.Click += delegate
                {
                    tierFilter = tv;
                    foreach (Chip c2 in tierChips) { c2.Selected = (string)c2.Tag == tv; c2.Invalidate(); }
                    RefreshGrid();
                    SavePrefs();
                };
                tierFlow.Controls.Add(ch);
                tierChips.Add(ch);
            }
            y += 72;

            chipSteel = new Chip();
            chipSteel.TextVal = "Steel Path / Incarnon";
            chipSteel.Selected = steelOn;
            chipSteel.Size = new Size(190, 30); chipSteel.Location = new Point(16, y);
            chipSteel.Click += delegate { steelOn = !steelOn; chipSteel.Selected = steelOn; chipSteel.Invalidate(); RefreshGrid(); SavePrefs(); };
            side.Controls.Add(chipSteel);
            y += 38;

            chipSort = new Chip();
            chipSort.Size = new Size(190, 30); chipSort.Location = new Point(16, y);
            chipSort.Click += delegate { sortMode = (sortMode + 1) % sortLabels.Length; UpdateSortChip(); RefreshGrid(); SavePrefs(); };
            side.Controls.Add(chipSort);
            UpdateSortChip();
            y += 46;

            btnViewMode = Theme.MakeButton("☰ Ver em lista", Theme.Panel2, Theme.Text, 9.5f);
            btnViewMode.Size = new Size(190, 36); btnViewMode.Location = new Point(16, y);
            btnViewMode.Click += delegate
            {
                listView = !listView;
                btnViewMode.Text = listView ? "▦ Ver em grade" : "☰ Ver em lista";
                RefreshGrid();
                SavePrefs();
            };
            if (listView) btnViewMode.Text = "▦ Ver em grade";
            side.Controls.Add(btnViewMode); y += 48;

            Button btnImport = Theme.MakeButton("⤵ Importar build", Theme.Panel2, Theme.Text, 9.5f);
            btnImport.Size = new Size(190, 36); btnImport.Location = new Point(16, y);
            btnImport.Click += delegate { OpenImportDialog(); };
            sharedTip.SetToolTip(btnImport, "Importar uma build pelo código de compartilhamento (MIAU1....)");
            side.Controls.Add(btnImport); y += 48;

            lblDbInfo = Theme.MakeLabel("", 8.5f, FontStyle.Regular, Theme.Faint);
            lblDbInfo.AutoSize = false;
            lblDbInfo.Location = new Point(16, y);
            lblDbInfo.Size = new Size(190, 18);
            side.Controls.Add(lblDbInfo);
        }

        DarkCombo MakeCombo(Control parent, Point loc, int w, string[] items)
        {
            DarkCombo c = new DarkCombo();
            c.Items.AddRange(items);
            c.Location = loc; c.Size = new Size(w, 28);
            c.SelectedIndex = 0;
            parent.Controls.Add(c);
            return c;
        }

        void BuildGrid()
        {
            contentArea = new Panel();
            contentArea.BackColor = Theme.Bg;
            Controls.Add(contentArea);

            gridHost = new Panel();
            gridHost.Dock = DockStyle.Fill; gridHost.BackColor = Theme.Bg;
            contentArea.Controls.Add(gridHost);

            gridViewport = new Panel();
            gridViewport.Dock = DockStyle.Fill;
            gridViewport.BackColor = Theme.Bg;
            gridHost.Controls.Add(gridViewport);

            grid = new FlowGrid();
            grid.BackColor = Theme.Bg;
            grid.AutoScroll = false;
            grid.Padding = new Padding(14);
            grid.WrapContents = true;
            grid.Location = new Point(0, 0);
            gridViewport.Controls.Add(grid);

            gridScroll = new VScrollBar();
            gridScroll.Dock = DockStyle.Right;
            gridScroll.Width = 14;
            gridScroll.BackColor = Theme.Panel;
            gridScroll.OnScrollTo = delegate(int yy) { ScrollGridTo(yy); };
            gridHost.Controls.Add(gridScroll);

            lblGridCount = Theme.MakeLabel("", 9, FontStyle.Regular, Theme.Dim);
            lblGridCount.Dock = DockStyle.Bottom;
            lblGridCount.TextAlign = ContentAlignment.MiddleLeft;
            lblGridCount.Padding = new Padding(14, 4, 0, 6);
            gridHost.Controls.Add(lblGridCount);
            lblGridCount.BringToFront();

            gridViewport.MouseWheel += delegate(object s, MouseEventArgs e) { ScrollGridBy(-e.Delta / 120 * 56); };
            grid.MouseWheel += delegate(object s, MouseEventArgs e) { ScrollGridBy(-e.Delta / 120 * 56); };
            gridScroll.MouseWheel += delegate(object s, MouseEventArgs e) { ScrollGridBy(-e.Delta / 120 * 56); };

            gridViewport.Resize += delegate
            {
                grid.Width = gridViewport.ClientSize.Width;
                UpdateVScroll();
                if (!formShown || grid.ClientSize.Width < 400) return;
                int availR = Math.Max(300, grid.ClientSize.Width - grid.Padding.Horizontal - 24);
                int colsR = Math.Max(1, availR / 298);
                if (colsR != lastGridCols && !gridRefreshPending)
                {
                    gridRefreshPending = true;
                    BeginInvoke(new Action(delegate { gridRefreshPending = false; RefreshGrid(); }));
                }
            };
        }

        int GridContentHeight()
        {
            int max = 0;
            foreach (Control c in grid.Controls)
            {
                int b = c.Location.Y + c.Height + c.Margin.Bottom;
                if (b > max) max = b;
            }
            return max + grid.Padding.Bottom;
        }

        void UpdateVScroll()
        {
            if (grid == null || gridViewport == null || gridScroll == null) return;
            int contentH = Math.Max(gridViewport.ClientSize.Height, GridContentHeight());
            grid.Height = contentH;
            int maxS = Math.Max(0, contentH - gridViewport.ClientSize.Height);
            if (gridScrollY > maxS) gridScrollY = maxS;
            grid.Location = new Point(0, -gridScrollY);
            gridScroll.ViewH = gridViewport.ClientSize.Height;
            gridScroll.ContentH = contentH;
            gridScroll.Pos = gridScrollY;
            gridScroll.Invalidate();
        }

        void ScrollGridTo(int yy)
        {
            if (grid == null || gridViewport == null) return;
            int maxS = Math.Max(0, grid.Height - gridViewport.ClientSize.Height);
            gridScrollY = Math.Max(0, Math.Min(maxS, yy));
            grid.Location = new Point(0, -gridScrollY);
            if (gridScroll != null)
            {
                gridScroll.Pos = gridScrollY;
                gridScroll.Invalidate();
            }
        }

        void ScrollGridBy(int dy) { ScrollGridTo(gridScrollY + dy); }

        void BuildDetail()
        {
            detailPanel = new Panel();
            detailPanel.Dock = DockStyle.Fill;
            detailPanel.BackColor = Theme.Bg;
            detailPanel.AutoScroll = true;
            detailPanel.Visible = false;
            contentArea.Controls.Add(detailPanel);

            detailContent = new Panel();
            detailContent.BackColor = Theme.Bg;
            detailPanel.Controls.Add(detailContent);
            detailPanel.Resize += delegate { detailContent.Width = Math.Max(680, detailPanel.ClientSize.Width - 8); };

            secOverview = MakeSection();
            secMods = MakeSection();
            secVariations = MakeSection();
            secFarm = MakeSection();
            secHow = MakeSection();
            secSynergy = MakeSection();
        }

        Panel MakeSection()
        {
            Panel p = new Panel();
            p.BackColor = Theme.Bg;
            p.AutoSize = false;
            detailContent.Controls.Add(p);
            return p;
        }

        // ---------------- dados / filtros ----------------
        void RebuildAllBuilds()
        {
            allBuilds = new List<BuildDef>();
            if (db.builds != null) allBuilds.AddRange(db.builds);
            if (user.myBuilds != null)
            {
                foreach (BuildDef b in user.myBuilds)
                {
                    b.IsMine = true;
                    allBuilds.Add(b);
                }
            }
            // índice de busca pré-computado (assistant: digitar na busca fica instantâneo)
            searchIndex = new Dictionary<string, string>();
            steelIds = new HashSet<string>();
            foreach (BuildDef b in allBuilds)
            {
                string hay = Norm(b.name + " " + b.item + " " + Theme.CategoryPt(b.category) + " " + b.variant + " " + b.pairsWith);
                if (b.tags != null) hay += " " + Norm(string.Join(" ", b.tags.ToArray()));
                if (b.mods != null) foreach (string mid in b.mods) { ModDef m = DataStore.FindMod(db, mid); hay += " " + Norm(m != null ? m.name : mid); }
                searchIndex[b.id] = hay;
                string v = Norm((b.variant ?? "") + " " + (b.tags != null ? string.Join(" ", b.tags.ToArray()) : ""));
                if (v.IndexOf("steel") >= 0 || v.IndexOf("incarnon") >= 0) steelIds.Add(b.id);
            }
        }

        void ApplyFavorites()
        {
            foreach (BuildDef b in allBuilds)
                b.IsFavorite = user.favorites != null && user.favorites.Contains(b.id);
        }

        void SaveFavorites()
        {
            user.favorites = new List<string>();
            foreach (BuildDef b in allBuilds) if (b.IsFavorite) user.favorites.Add(b.id);
            DataStore.SaveUser(user);
        }

        static string Norm(string s)
        {
            if (s == null) return "";
            string n = s.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char c in n) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().ToLowerInvariant();
        }

        int TierRank(string t)
        {
            if (t == null) return 9;
            switch (t.Trim().ToUpperInvariant()) { case "S": return 0; case "A": return 1; case "B": return 2; case "C": return 3; default: return 4; }
        }

        List<BuildDef> Filtered()
        {
            List<BuildDef> list = new List<BuildDef>();
            string searchRaw = txtSearch != null ? txtSearch.Text.Trim() : "";
            if (txtSearch != null && txtSearch.Tag != null && searchRaw == txtSearch.Tag.ToString()) searchRaw = "";
            string q = Norm(searchRaw);
            string tierSel = tierFilter ?? "";
            foreach (BuildDef b in allBuilds)
            {
                if (selectedCat == "Fav" && !b.IsFavorite) continue;
                if (selectedCat == "Mine" && !b.IsMine) continue;
                if (selectedCat != "All" && selectedCat != "Fav" && selectedCat != "Mine" && b.category != selectedCat) continue;
                if (tierSel != "" && !(b.tier != null && b.tier.Trim().Equals(tierSel, StringComparison.OrdinalIgnoreCase))) continue;
                if (steelOn && !steelIds.Contains(b.id)) continue;
                if (q != "")
                {
                    string hay;
                    if (!searchIndex.TryGetValue(b.id, out hay) || hay.IndexOf(q) < 0) continue;
                }
                list.Add(b);
            }
            int sort = sortMode;
            list.Sort(delegate(BuildDef x, BuildDef y)
            {
                if (sort == 1) return string.Compare(x.item, y.item, true);
                if (sort == 2) return x.forma.CompareTo(y.forma);
                if (sort == 3) return y.forma.CompareTo(x.forma);
                int t = TierRank(x.tier).CompareTo(TierRank(y.tier));
                if (t != 0) return t;
                return string.Compare(x.item, y.item, true);
            });
            return list;
        }

        void RefreshCatButtons()
        {
            foreach (KeyValuePair<string, MenuItem> kv in catButtons)
            {
                kv.Value.Selected = kv.Key == selectedCat;
                kv.Value.Invalidate();
            }
        }

        void SetDbInfo(string shortText, string fullText)
        {
            if (lblDbInfo == null) return;
            lblDbInfo.Text = shortText;
            sharedTip.SetToolTip(lblDbInfo, fullText);
        }

        void UpdateSortChip()
        {
            if (chipSort == null) return;
            chipSort.TextVal = sortLabels[sortMode] + "  ▾";
            chipSort.Invalidate();
        }

        void SavePrefs()
        {
            if (user == null) return;
            user.listView = listView;
            user.tierFilter = tierFilter ?? "";
            user.steelOn = steelOn;
            user.sortMode = sortMode;
            if (WindowState == FormWindowState.Maximized)
            {
                user.windowMaximized = true;
                user.windowW = RestoreBounds.Width;
                user.windowH = RestoreBounds.Height;
            }
            else if (WindowState == FormWindowState.Normal)
            {
                user.windowMaximized = false;
                user.windowW = Width;
                user.windowH = Height;
            }
            DataStore.SaveUser(user);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SavePrefs();
            base.OnFormClosing(e);
        }

        void UpdateCatCounts()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            counts["All"] = allBuilds.Count;
            counts["Fav"] = 0; counts["Mine"] = 0;
            foreach (BuildDef b in allBuilds)
            {
                if (b.IsFavorite) counts["Fav"]++;
                if (b.IsMine) counts["Mine"]++;
                if (b.category != null) counts[b.category] = (counts.ContainsKey(b.category) ? counts[b.category] : 0) + 1;
            }
            foreach (KeyValuePair<string, MenuItem> kv in catButtons)
            {
                int c = counts.ContainsKey(kv.Key) ? counts[kv.Key] : 0;
                kv.Value.CountVal = c + "";
                kv.Value.Invalidate();
            }
        }

        // ---------------- grade de cards ----------------
        void RefreshGrid()
        {
            if (grid == null) return;
            // preserva rolagem
            int scroll = gridScrollY;
            grid.SuspendLayout();
            ClearAndDispose(grid);

            List<BuildDef> list = Filtered();
            int avail = GridAvail();
            int cols = Math.Max(1, avail / 298);
            lastGridCols = cols;
            int cardW = (avail - (cols - 1) * 12) / cols;
            if (cardW < 250) cardW = 250;
            if (listView) cardW = avail;
            lastCardW = cardW;

            // paginação: cria só a primeira página de cards (744 cards de uma vez pesava a UI)
            gridShown = Math.Min(CurrentPageSize(), list.Count);
            loadMorePanel = null;
            for (int i = 0; i < gridShown; i++) grid.Controls.Add(MakeEntry(list[i], cardW));
            if (list.Count > gridShown) grid.Controls.Add(MakeLoadMorePanel(avail, list.Count));

            if (list.Count == 0)
            {
                Label empty = Theme.MakeLabel("Nenhuma build encontrada com esses filtros.\nLimpe a busca ou clique em \"+ Nova Build\" para criar a sua.", 11, FontStyle.Regular, Theme.Dim);
                empty.Location = new Point(20, 30);
                grid.Controls.Add(empty);
            }

            grid.ResumeLayout();
            UpdateGridStatus(list.Count);
            try { UpdateVScroll(); ScrollGridTo(scroll); } catch { }
            UpdateCatCounts();
            RefreshCatButtons();
        }

        const int GridPageSize = 96;
        bool listView = false;
        Dictionary<string, string> searchIndex = new Dictionary<string, string>();
        HashSet<string> steelIds = new HashSet<string>();
        System.Windows.Forms.Timer searchTimer;
        readonly ToolTip sharedTip = new ToolTip();
        Button btnViewMode;
        int CurrentPageSize() { return listView ? 200 : GridPageSize; }
        int gridShown = 0;
        int lastCardW = 300;
        RoundPanel loadMorePanel = null;

        int GridAvail()
        {
            return Math.Max(300, grid.ClientSize.Width - grid.Padding.Horizontal - 24);
        }

        void UpdateGridStatus(int total)
        {
            if (lblGridCount == null) return;
            if (total > gridShown)
                lblGridCount.Text = "Mostrando " + gridShown + " de " + total + " build(s) • clique em um card para abrir • role e clique em \"Carregar mais\" • Ctrl+N = nova build • Esc = voltar";
            else
                lblGridCount.Text = total + " build(s) • clique em um card para abrir mods, farm e como usar • Ctrl+N = nova build • Esc = voltar";
        }

        RoundPanel MakeLoadMorePanel(int availW, int total)
        {
            RoundPanel p = new RoundPanel();
            p.Width = availW; p.Height = 48;
            p.Margin = new Padding(0, 0, 12, 12);
            p.Fill = Theme.Panel2; p.Border = Theme.Accent; p.Radius = 16;
            Label l = Theme.MakeLabel("Carregar mais builds (restam " + (total - gridShown) + ")  ↓", 11, FontStyle.Bold, Theme.Accent);
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Location = new Point(10, 6); l.Size = new Size(availW - 20, 36);
            p.Controls.Add(l);
            EventHandler open = delegate { LoadMoreCards(); };
            p.Click += open;
            l.Click += open;
            loadMorePanel = p;
            return p;
        }

        void LoadMoreCards()
        {
            if (grid == null) return;
            List<BuildDef> list = Filtered();
            if (loadMorePanel != null)
            {
                grid.Controls.Remove(loadMorePanel);
                loadMorePanel.Dispose();
                loadMorePanel = null;
            }
            int next = Math.Min(gridShown + CurrentPageSize(), list.Count);
            if (next <= gridShown) { UpdateGridStatus(list.Count); return; }
            grid.SuspendLayout();
            for (int i = gridShown; i < next; i++) grid.Controls.Add(MakeEntry(list[i], lastCardW));
            gridShown = next;
            if (list.Count > gridShown) grid.Controls.Add(MakeLoadMorePanel(GridAvail(), list.Count));
            grid.ResumeLayout();
            UpdateVScroll();
            UpdateGridStatus(list.Count);
        }

        RoundPanel MakePill(string text, Color bg, Color fg, int w, int h, float fontSize)
        {
            RoundPanel p = new RoundPanel();
            p.Size = new Size(w, h);
            p.Fill = bg; p.Border = Color.Transparent; p.Radius = h / 2;
            Label l = Theme.MakeLabel(text, fontSize, FontStyle.Bold, fg);
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleCenter;
            l.Location = new Point(0, 1); l.Size = new Size(w, h - 2);
            p.Controls.Add(l);
            return p;
        }

        Control MakeEntry(BuildDef b, int w)
        {
            return listView ? (Control)MakeListRow(b, w) : MakeCard(b, w);
        }

        RoundPanel MakeListRow(BuildDef b, int w)
        {
            RoundPanel row = new RoundPanel();
            row.Width = w; row.Height = 48;
            row.Margin = new Padding(0, 0, 12, 8);
            row.Fill = Theme.Panel; row.Border = Theme.Line; row.Radius = 14;

            Avatar av = new Avatar();
            av.Caption = Theme.Initials(b.item);
            av.AccentColor = Theme.CategoryColor(b.category);
            av.ItemKey = b.item;
            av.Size = new Size(34, 34); av.Location = new Point(8, 7);
            row.Controls.Add(av);

            Label item = Theme.MakeLabel(b.item ?? "?", 11, FontStyle.Bold, Theme.Text);
            item.AutoSize = false;
            item.Location = new Point(52, 14); item.Size = new Size(200, 20);
            row.Controls.Add(item);

            Label name = Theme.MakeLabel(b.name ?? "", 9.5f, FontStyle.Regular, Theme.Dim);
            name.AutoSize = false;
            name.Location = new Point(260, 16); name.Size = new Size(Math.Max(110, w - 590), 18);
            row.Controls.Add(name);

            string meta = (Theme.CategoryPt(b.category) + " • " + (b.variant ?? "")).Trim();
            if (meta.Length > 26) meta = meta.Substring(0, 25) + "…";
            Label metaLbl = Theme.MakeLabel(meta, 8.5f, FontStyle.Bold, Theme.CategoryColor(b.category));
            metaLbl.AutoSize = false;
            metaLbl.Location = new Point(w - 330, 17); metaLbl.Size = new Size(140, 18);
            row.Controls.Add(metaLbl);

            string formaTxt = "Forma " + new string('●', Math.Min(8, b.forma)) + new string('○', Math.Max(0, 5 - b.forma)) + " " + b.forma;
            Label formaLbl = Theme.MakeLabel(formaTxt, 8.5f, FontStyle.Bold, Theme.Amber);
            formaLbl.AutoSize = false;
            formaLbl.TextAlign = ContentAlignment.MiddleRight;
            formaLbl.Location = new Point(w - 252, 17); formaLbl.Size = new Size(96, 18);
            row.Controls.Add(formaLbl);

            Button fav = Theme.MakeButton(b.IsFavorite ? "★" : "☆", Color.Transparent, b.IsFavorite ? Theme.Amber : Theme.Faint, 13f);
            fav.Size = new Size(30, 28); fav.Location = new Point(w - 118, 10);
            fav.Click += delegate(object s, EventArgs e) { ToggleFavorite(b); RefreshGrid(); };
            row.Controls.Add(fav);

            RoundPanel tier = MakePill("TIER " + (b.tier ?? "-"), Theme.TierColor(b.tier), Color.FromArgb(16, 14, 8), 62, 20, 8.5f);
            tier.Location = new Point(w - 76, 14);
            row.Controls.Add(tier);

            ToolTip tip = sharedTip;
            string tt = b.item + " — " + b.name + "\nCasa com: " + (b.pairsWith ?? "");
            tip.SetToolTip(row, tt);
            foreach (Control c in row.Controls) tip.SetToolTip(c, tt);

            AttachOpen(row, b);
            return row;
        }

        RoundPanel MakeCard(BuildDef b, int w)
        {
            RoundPanel card = new RoundPanel();
            card.Width = w; card.Height = 178;
            card.Margin = new Padding(0, 0, 12, 12);
            card.Fill = Theme.Panel;
            card.Border = Theme.Line;
            card.Radius = 18;

            Avatar av = new Avatar();
            av.Caption = Theme.Initials(b.item);
            av.AccentColor = Theme.CategoryColor(b.category);
            av.ItemKey = b.item;
            av.Size = new Size(54, 54); av.Location = new Point(14, 14);
            card.Controls.Add(av);

            Label item = Theme.MakeLabel(b.item ?? "?", 12.5f, FontStyle.Bold, Theme.Text);
            item.AutoSize = false;
            item.Location = new Point(80, 12); item.Size = new Size(w - 158, 20);
            card.Controls.Add(item);

            Label name = Theme.MakeLabel(b.name ?? "", 9.5f, FontStyle.Regular, Theme.Dim);
            name.AutoSize = false;
            name.Location = new Point(80, 34); name.Size = new Size(w - 158, 30);
            card.Controls.Add(name);

            RoundPanel tier = MakePill("TIER " + (b.tier ?? "-"), Theme.TierColor(b.tier), Color.FromArgb(16, 14, 8), 62, 20, 8.5f);
            tier.Location = new Point(w - 76, 12);
            card.Controls.Add(tier);

            Button fav = Theme.MakeButton(b.IsFavorite ? "★" : "☆", Color.Transparent, b.IsFavorite ? Theme.Amber : Theme.Faint, 14f);
            fav.Size = new Size(30, 28); fav.Location = new Point(w - 38, 36);
            fav.FlatAppearance.MouseOverBackColor = Theme.Panel2;
            fav.Click += delegate(object s, EventArgs e) { ToggleFavorite(b); RefreshGrid(); };
            card.Controls.Add(fav);

            string meta = (Theme.CategoryPt(b.category) + "  •  " + (b.variant ?? "")).Trim();
            if (meta.Length > 34) meta = meta.Substring(0, 33) + "…";
            Label metaLbl = Theme.MakeLabel(meta, 8.5f, FontStyle.Bold, Theme.CategoryColor(b.category));
            metaLbl.AutoSize = false;
            metaLbl.Location = new Point(14, 80); metaLbl.Size = new Size(w - 128, 18); card.Controls.Add(metaLbl);

            string formaTxt = "Forma " + new string('●', Math.Min(8, b.forma)) + new string('○', Math.Max(0, 5 - b.forma)) + " " + b.forma;
            Label formaLbl = Theme.MakeLabel(formaTxt, 8.5f, FontStyle.Bold, Theme.Amber);
            formaLbl.AutoSize = false;
            formaLbl.TextAlign = ContentAlignment.MiddleRight;
            formaLbl.Location = new Point(w - 118, 80); formaLbl.Size = new Size(104, 18); card.Controls.Add(formaLbl);

            Label pairs = Theme.MakeLabel("Casa com: " + (b.pairsWith ?? "—"), 8.5f, FontStyle.Regular, Theme.Dim);
            pairs.AutoSize = false;
            pairs.Location = new Point(14, 100); pairs.Size = new Size(w - 28, 32);
            card.Controls.Add(pairs);

            string tags = b.tags != null ? string.Join("  •  ", b.tags.ToArray()) : "";
            if (tags.Length > 36) tags = tags.Substring(0, 35) + "…";
            Label tagsLbl = Theme.MakeLabel(tags, 8.5f, FontStyle.Regular, Theme.Accent);
            tagsLbl.AutoSize = false;
            tagsLbl.Location = new Point(14, 136); tagsLbl.Size = new Size(w - 140, 18);
            card.Controls.Add(tagsLbl);

            int modCount = b.mods != null ? b.mods.Count : 0;
            Label modsLbl = Theme.MakeLabel(modCount + " mods  •  Abrir →", 8.5f, FontStyle.Bold, Theme.Dim);
            modsLbl.AutoSize = false;
            modsLbl.Location = new Point(w - 128, 136); modsLbl.Size = new Size(114, 18);
            modsLbl.TextAlign = ContentAlignment.MiddleRight;
            card.Controls.Add(modsLbl);

            ToolTip tip = sharedTip;
            string tt = b.item + " — " + b.name + "\nCasa com: " + (b.pairsWith ?? "") + "\nClique para abrir mods, farm e como usar.";
            tip.SetToolTip(card, tt);
            foreach (Control c in card.Controls) tip.SetToolTip(c, tt);

            AttachOpen(card, b);
            return card;
        }

        void AttachOpen(Control root, BuildDef b)
        {
            // clique em qualquer filho abre a build (menos o botão favorito, que tem o próprio handler)
            foreach (Control c in root.Controls)
            {
                if (c is Button) continue;
                c.Click += delegate { OpenBuild(b); };
                c.MouseWheel += delegate(object s, MouseEventArgs e) { ScrollGridBy(-e.Delta / 120 * 56); };
            }
            root.Click += delegate { OpenBuild(b); };
            root.MouseWheel += delegate(object s, MouseEventArgs e) { ScrollGridBy(-e.Delta / 120 * 56); };
            root.MouseEnter += delegate { ((RoundPanel)root).Fill = Theme.Panel2; };
            root.MouseLeave += delegate { ((RoundPanel)root).Fill = Theme.Panel; };
        }

        void ToggleFavorite(BuildDef b)
        {
            b.IsFavorite = !b.IsFavorite;
            SaveFavorites();
            UpdateCatCounts();
            if (current != null && current.id == b.id) PopulateDetail(b, currentTab);
        }

        // ---------------- detalhe ----------------
        void OpenBuild(BuildDef b)
        {
            gridHost.Visible = false;
            detailPanel.Visible = true;
            detailPanel.BringToFront();
            PopulateDetail(b, "overview");
            detailPanel.AutoScrollPosition = new Point(0, 0);
        }

        void CloseDetail()
        {
            detailPanel.Visible = false;
            gridHost.Visible = true;
            gridHost.BringToFront();
            RefreshGrid();
        }

        void PopulateDetail(BuildDef b, string tab)
        {
            current = b; currentTab = tab;
            ClearAndDispose(detailContent);
            tabButtons.Clear();
            int W = Math.Max(660, detailContent.Width - 36);
            int y = 14;

            // cabeçalho
            Button back = Theme.MakeButton("← Voltar à grade", Theme.Panel2, Theme.Text, 9.5f);
            back.Size = new Size(140, 32); back.Location = new Point(0, y);
            back.Click += delegate { CloseDetail(); };
            detailContent.Controls.Add(back);

            Button favB = Theme.MakeButton(b.IsFavorite ? "★ Favorito" : "☆ Favoritar", b.IsFavorite ? Theme.Amber : Theme.Panel2, b.IsFavorite ? Color.Black : Theme.Text, 9.5f);
            favB.Size = new Size(120, 32); favB.Location = new Point(W - 214, y);
            favB.Click += delegate { ToggleFavorite(b); };
            detailContent.Controls.Add(favB);

            Button expB = Theme.MakeButton("⤓", Theme.Panel2, Theme.Text, 12f);
            expB.Size = new Size(38, 32); expB.Location = new Point(W - 50, y);
            expB.Click += delegate { ExportBuild(b); };
            sharedTip.SetToolTip(expB, "Exportar build (.txt)");
            detailContent.Controls.Add(expB);

            Button shareB = Theme.MakeButton("⤴", Theme.Panel2, Theme.Accent, 12f);
            shareB.Size = new Size(38, 32); shareB.Location = new Point(W - 96, y);
            shareB.Click += delegate
            {
                string code = DataStore.EncodeBuildCode(b);
                try { Clipboard.SetText(code); } catch { }
                MessageBox.Show("Código da build copiado!\n\nCole em outra cópia do MiauFrame usando o botão \"Importar build\" na lateral esquerda.\n\n" + code.Substring(0, Math.Min(90, code.Length)) + (code.Length > 90 ? "…" : ""), "Compartilhar build", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            sharedTip.SetToolTip(shareB, "Copiar código de compartilhamento da build");
            detailContent.Controls.Add(shareB);

            y += 44;
            Avatar av = new Avatar();
            av.Caption = Theme.Initials(b.item); av.AccentColor = Theme.CategoryColor(b.category);
            av.ItemKey = b.item;
            av.Size = new Size(92, 92); av.Location = new Point(0, y);
            detailContent.Controls.Add(av);

            Label item = Theme.MakeLabel(b.item ?? "?", 22, FontStyle.Bold, Theme.Text);
            item.AutoSize = false;
            item.Location = new Point(108, y + 4); item.Size = new Size(Math.Max(200, W - 506), 32); detailContent.Controls.Add(item);
            Label nm = Theme.MakeLabel(b.name ?? "", 12.5f, FontStyle.Regular, Theme.Dim);
            nm.AutoSize = false;
            nm.Location = new Point(108, y + 38); nm.Size = new Size(Math.Max(200, W - 506), 22); detailContent.Controls.Add(nm);

            Label pills = Theme.MakeLabel(
                Theme.CategoryPt(b.category) + "  •  " + (b.variant ?? "") + "  •  TIER " + (b.tier ?? "-") + "  •  " + b.forma + " Forma(s)" + (b.IsMine ? "  •  MINHA BUILD" : ""),
                9.5f, FontStyle.Bold, Theme.Accent);
            pills.AutoSize = false;
            pills.Location = new Point(108, y + 66); pills.Size = new Size(Math.Max(260, W - 506), 20); detailContent.Controls.Add(pills);

            if (b.IsMine)
            {
                Button editB = Theme.MakeButton("Editar", Theme.Panel3, Theme.Text, 9f);
                editB.Size = new Size(90, 30); editB.Location = new Point(W - 300, y + 36);
                editB.Click += delegate { OpenBuilder(b); };
                detailContent.Controls.Add(editB);
                Button delB = Theme.MakeButton("Excluir", Theme.Panel3, Theme.Danger, 9f);
                delB.Size = new Size(90, 30); delB.Location = new Point(W - 202, y + 36);
                delB.Click += delegate { DeleteMine(b); };
                detailContent.Controls.Add(delB);
            }
            else
            {
                Button dupB = Theme.MakeButton("Duplicar como minha", Theme.Panel3, Theme.Accent, 9f);
                dupB.Size = new Size(170, 30); dupB.Location = new Point(W - 300, y + 36);
                dupB.Click += delegate { OpenBuilder(CloneBuild(b)); };
                detailContent.Controls.Add(dupB);
            }

            y += 106;

            // abas
            string[] tabs = new string[] { "overview", "mods", "variations", "farm", "how", "synergy" };
            string[] tabNames = new string[] { "Visão geral", "Mods (" + (b.mods != null ? b.mods.Count : 0) + ")", "Variações", "Como farmar ✓", "Como usar", "Sinergia" };
            int tx = 0;
            for (int i = 0; i < tabs.Length; i++)
            {
                string t = tabs[i];
                Chip tb = new Chip();
                tb.TextVal = tabNames[i];
                tb.Selected = (t == tab);
                int twd = 40 + tabNames[i].Length * 8;
                tb.Size = new Size(twd, 34); tb.Location = new Point(tx, y);
                tb.Click += delegate(object s, EventArgs e) { PopulateDetail(b, t); };
                detailContent.Controls.Add(tb);
                tabButtons[t] = tb;
                tx += twd + 10;
            }
            y += 48;

            int contentTop = y;
            int bottom = FillSection(b, tab, W, contentTop);
            detailContent.Height = Math.Max(detailPanel.ClientSize.Height, bottom + 40);
        }

        int FillSection(BuildDef b, string tab, int W, int y)
        {
            if (tab == "mods") return FillMods(b, W, y);
            if (tab == "variations") return FillVariations(b, W, y);
            if (tab == "farm") return FillFarm(b, W, y);
            if (tab == "how") return FillHow(b, W, y);
            if (tab == "synergy") return FillSynergy(b, W, y);
            return FillOverview(b, W, y);
        }

        Panel SectionBox(int x, int y, int w, int h)
        {
            RoundPanel p = new RoundPanel();
            p.Location = new Point(x, y); p.Size = new Size(w, h);
            p.Fill = Theme.Panel; p.Border = Theme.Line; p.Radius = 16;
            detailContent.Controls.Add(p);
            return p;
        }

        Label RichLabel(Control parent, string text, int x, int yy, int w, int h, float size, FontStyle st, Color c)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.BackColor = Color.Transparent;
            l.Text = text;
            l.Font = Theme.F(size, st);
            l.ForeColor = c;
            l.Location = new Point(x, yy);
            l.Size = new Size(w, h);
            parent.Controls.Add(l);
            return l;
        }

        int FillOverview(BuildDef b, int W, int y)
        {
            int leftW = 340;
            Panel box = SectionBox(0, y, leftW, 218);
            RichLabel(box, "PERFORMANCE ESTIMADA", 16, 12, leftW - 32, 20, 9, FontStyle.Bold, Theme.Faint);
            string[] names = new string[] { "Dano", "Sobrevivência", "Utilidade", "Vel. de Farm" };
            Color[] cols = new Color[] { Theme.Danger, Theme.Accent, Theme.Blue, Theme.Amber };
            for (int i = 0; i < 4; i++)
            {
                StatBar sb = new StatBar();
                sb.LabelText = names[i];
                sb.Value = (b.stats != null && b.stats.Count > i) ? b.stats[i] : 50;
                sb.BarColor = cols[i];
                sb.Location = new Point(16, 44 + i * 34);
                sb.Size = new Size(leftW - 32, 22);
                box.Controls.Add(sb);
            }
            if (!string.IsNullOrEmpty(b.dps))
            {
                string dpsTxt = "DPS base (sem mods): " + b.dps;
                if (b.disposition > 0) dpsTxt += "  •  Riven " + b.disposition.ToString("0.#", CultureInfo.InvariantCulture).Replace(".", ",") + "/5";
                RichLabel(box, dpsTxt, 16, 176, leftW - 32, 20, 10, FontStyle.Bold, Theme.Accent);
                RichLabel(box, "Dano = DPS real dos dados do jogo (percentil na categoria).", 16, 196, leftW - 32, 16, 8.5f, FontStyle.Regular, Theme.Faint);
            }

            Panel box2 = SectionBox(leftW + 14, y, W - leftW - 14, 218);
            RichLabel(box2, "RESUMO", 16, 12, 200, 20, 9, FontStyle.Bold, Theme.Faint);
            RichLabel(box2, b.synergy ?? "", 16, 38, W - leftW - 46, 80, 10, FontStyle.Regular, Theme.Text);
            RichLabel(box2, "Casa com:  " + (b.pairsWith ?? "—"), 16, 126, W - leftW - 46, 34, 9.5f, FontStyle.Bold, Theme.Accent);
            string tags = b.tags != null ? string.Join("  •  ", b.tags.ToArray()) : "";
            RichLabel(box2, tags, 16, 160, W - leftW - 46, 20, 9, FontStyle.Regular, Theme.Dim);

            int y2 = y + 232;
            Panel box3 = SectionBox(0, y2, W, 86);
            RichLabel(box3, "FARM DO ITEM (RESUMO)", 16, 10, 300, 18, 9, FontStyle.Bold, Theme.Faint);
            RichLabel(box3, b.itemFarm ?? "Consulte a aba \"Como farmar\" para o passo a passo item a item.", 16, 32, W - 32, 46, 10, FontStyle.Regular, Theme.Text);
            return y2 + 86;
        }

        RoundPanel ModSlot(int x, int y, int w, int h, ModDef m, string emptyText, bool isFree)
        {
            RoundPanel p = new RoundPanel();
            p.Location = new Point(x, y); p.Size = new Size(w, h);
            p.Radius = 16;
            p.Fill = isFree ? Theme.Panel : Theme.Panel2;
            p.Border = isFree ? Theme.Line : Theme.Panel3;
            detailContent.Controls.Add(p);

            if (m == null)
            {
                RichLabel(p, emptyText ?? "Slot livre", 12, 14, w - 24, 40, 10.5f, FontStyle.Bold, Theme.Faint);
                RichLabel(p, "Slot vazio — você pode preencher na sua versão.", 12, 52, w - 24, 30, 8.5f, FontStyle.Regular, Theme.Faint);
                return p;
            }

            Color pc = Theme.PolarityColor(m.polarity);
            RoundPanel pol = MakePill(string.IsNullOrEmpty(m.polarity) ? "—" : m.polarity, pc, Color.FromArgb(14, 14, 14), 34, 20, 9f);
            pol.Location = new Point(10, 10);
            p.Controls.Add(pol);

            RichLabel(p, m.name, 52, 8, w - 62, 24, 11, FontStyle.Bold, Theme.Text);
            RichLabel(p, "Custo " + m.drain + "  •  " + Theme.CategoryPt(m.category), 52, 32, w - 62, 16, 8.5f, FontStyle.Regular, Theme.Dim);
            Avatar modAv = new Avatar();
            modAv.Caption = Theme.Initials(m.name);
            modAv.AccentColor = Theme.PolarityColor(m.polarity);
            modAv.ModKey = m.name;
            modAv.Size = new Size(42, 42); modAv.Location = new Point(10, 52);
            p.Controls.Add(modAv);
            RichLabel(p, m.effect ?? "", 60, 54, w - 72, 44, 9, FontStyle.Regular, Theme.Dim);

            Label ranks = Theme.MakeLabel("■■■■■■■■■■", 7.5f, FontStyle.Regular, Theme.Accent);
            ranks.Location = new Point(12, h - 20);
            p.Controls.Add(ranks);

            ToolTip tip = sharedTip;
            tip.SetToolTip(p, m.name + "\n" + (m.effect ?? "") + "\n\nComo farmar: " + (m.farm ?? "—"));
            foreach (Control c in p.Controls) tip.SetToolTip(c, m.name + "\n\nComo farmar: " + (m.farm ?? "—"));
            return p;
        }

        int FillMods(BuildDef b, int W, int y)
        {
            int cols = 4;
            int gap = 12;
            int slotW = (W - (cols - 1) * gap) / cols;
            int slotH = 124;
            RichLabel(detailContent, "CONFIGURAÇÃO DE MODS — igual ao Arsenal do jogo (8 slots)", 0, y, W, 20, 10, FontStyle.Bold, Theme.Faint);
            y += 28;

            List<string> mods = b.mods ?? new List<string>();
            for (int i = 0; i < 8; i++)
            {
                int cx = (i % cols) * (slotW + gap);
                int cy = y + (i / cols) * (slotH + gap);
                if (i < mods.Count)
                {
                    ModDef m = DataStore.FindMod(db, mods[i]);
                    if (m == null) m = new ModDef { id = mods[i], name = mods[i], polarity = "-", drain = 0, category = b.category, effect = "Mod personalizado.", farm = "—" };
                    ModSlot(cx, cy, slotW, slotH, m, null, false);
                }
                else ModSlot(cx, cy, slotW, slotH, null, "Slot livre", true);
            }
            y += 2 * (slotH + gap) + 8;

            // Aura / Exilus
            ModDef aura = !string.IsNullOrEmpty(b.aura) ? DataStore.FindMod(db, b.aura) : null;
            ModDef exilus = !string.IsNullOrEmpty(b.exilus) ? DataStore.FindMod(db, b.exilus) : null;
            if (aura != null || exilus != null || b.category == "Warframe")
            {
                bool isFrame = b.category == "Warframe";
                RichLabel(detailContent, isFrame ? "AURA & EXILUS" : "EXILUS", 0, y, 300, 20, 10, FontStyle.Bold, Theme.Faint);
                y += 28;
                int half = (W - gap) / 2;
                if (isFrame)
                {
                    if (aura != null) ModSlot(0, y, half, 104, aura, null, false);
                    else ModSlot(0, y, half, 104, null, "Aura livre", true);
                    if (exilus != null) ModSlot(half + gap, y, half, 104, exilus, null, false);
                    else ModSlot(half + gap, y, half, 104, null, "Exilus livre", true);
                }
                else
                {
                    if (exilus != null) ModSlot(0, y, half, 104, exilus, null, false);
                    else ModSlot(0, y, half, 104, null, "Exilus livre", true);
                }
                y += 104 + gap;
            }

            // Arcanes
            if (b.arcanes != null && b.arcanes.Count > 0)
            {
                RichLabel(detailContent, "ARCANES", 0, y, 300, 20, 10, FontStyle.Bold, Theme.Faint);
                y += 28;
                int half = (W - gap) / 2;
                for (int i = 0; i < b.arcanes.Count; i++)
                {
                    ArcaneDef a = DataStore.FindArcane(db, b.arcanes[i]);
                    int ax = i == 0 ? 0 : half + gap;
                    if (i >= 2) break;
                    RoundPanel p = new RoundPanel();
                    p.Location = new Point(ax, y); p.Size = new Size(half, 86);
                    p.Fill = Theme.Panel; p.Border = Theme.Amber; p.Radius = 16;
                    detailContent.Controls.Add(p);
                    Avatar arcAv = new Avatar();
                    arcAv.Caption = Theme.Initials(a != null ? a.name : b.arcanes[i]);
                    arcAv.AccentColor = Theme.Amber;
                    arcAv.ModKey = a != null ? a.name : b.arcanes[i];
                    arcAv.Size = new Size(48, 48); arcAv.Location = new Point(12, 19);
                    p.Controls.Add(arcAv);
                    RichLabel(p, "◆ " + (a != null ? a.name : b.arcanes[i]), 70, 10, half - 82, 20, 11, FontStyle.Bold, Theme.Amber);
                    RichLabel(p, a != null ? a.effect : "", 70, 34, half - 82, 44, 9, FontStyle.Regular, Theme.Dim);
                    if (a != null)
                    {
                        ToolTip tip = sharedTip;
                        tip.SetToolTip(p, a.name + "\n\nComo farmar: " + a.farm);
                    }
                }
                y += 86 + gap;
            }

            // Forma / polaridades
            Panel box = SectionBox(0, y, W, 66);
            Dictionary<string, int> polCount = new Dictionary<string, int>();
            if (b.mods != null) foreach (string mid in b.mods) { ModDef m = DataStore.FindMod(db, mid); string p = m != null ? (m.polarity ?? "-") : "-"; polCount[p] = (polCount.ContainsKey(p) ? polCount[p] : 0) + 1; }
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in polCount) sb.Append("Polaridade " + kv.Key + ": ×" + kv.Value + "   ");
            int totalDrain = 0;
            if (b.mods != null) foreach (string mid in b.mods) { ModDef m = DataStore.FindMod(db, mid); if (m != null) totalDrain += m.drain; }
            ModDef auraM = !string.IsNullOrEmpty(b.aura) ? DataStore.FindMod(db, b.aura) : null;
            if (auraM != null) totalDrain += auraM.drain;
            ModDef exilusM = !string.IsNullOrEmpty(b.exilus) ? DataStore.FindMod(db, b.exilus) : null;
            if (exilusM != null) totalDrain += exilusM.drain;
            RichLabel(box, "FORMA NECESSÁRIA:  " + b.forma + "  •  Custo total: " + totalDrain + "  •  " + sb.ToString(), 16, 12, W - 32, 20, 10.5f, FontStyle.Bold, Theme.Amber);
            RichLabel(box, "Dica: instale Forma nas polaridades que se repetem acima para economizar capacidade. Passe o mouse sobre um mod para ver onde farmar.", 16, 36, W - 32, 20, 9, FontStyle.Regular, Theme.Dim);
            y += 66 + 12;

            // Rivens (só armas) — prioridade ranqueada p/ leigos entenderem o que buscar
            if (b.category != "Warframe")
            {
                bool exalted = IsExaltedItem(b.item);
                List<string> rp = GetRivenPriority(b);
                int lines = exalted ? 1 : Math.Max(0, rp.Count);
                int boxH = 52 + lines * 26 + 44;
                RoundPanel rbox = (RoundPanel)SectionBox(0, y, W, boxH);
                rbox.Border = exalted ? Theme.Line : Theme.Amber;
                RichLabel(rbox, "RIVENS — PRIORIDADE", 16, 12, W - 32, 20, 10.5f, FontStyle.Bold, Theme.Amber);
                if (exalted)
                {
                    RichLabel(rbox, "Arma exaltada: rivens não podem ser equipados nela — o poder vem dos mods acima e do Warframe.", 16, 38, W - 32, 40, 10, FontStyle.Regular, Theme.Text);
                }
                else
                {
                    for (int i = 0; i < rp.Count; i++)
                    {
                        int ly = 42 + i * 26;
                        RoundPanel badge = MakePill((i + 1) + "º", Theme.Amber, Color.FromArgb(8, 30, 27), 34, 20, 9.5f);
                        badge.Location = new Point(16, ly);
                        rbox.Controls.Add(badge);
                        RichLabel(rbox, rp[i], 60, ly + 1, W - 76, 20, 11, FontStyle.Bold, Theme.Text);
                    }
                    string note = !string.IsNullOrWhiteSpace(b.rivenNote) ? b.rivenNote : "Riven com 2-3 dessas stats já é excelente.";
                    RichLabel(rbox, note + "  Como ler: o 1º item é o que mais aumenta o dano desta build. Rivens vêm de Caças às Kuva Lich (Siphon/Flood) e rolam stats aleatórios — rerolle com Kuva até vir a combinação de cima.", 16, 42 + lines * 26, W - 32, 40, 9, FontStyle.Regular, Theme.Dim);
                }
                y += boxH;
            }
            return y;
        }

        bool IsExaltedItem(string item)
        {
            if (item == null) return false;
            string[] exalted = new string[] { "Regulators", "Regulators Prime", "Artemis Bow (Weapon)", "Exalted Blade (Weapon)", "Diwata", "Desert Wind", "Iron Staff", "Landslide Fists", "Pulmonars", "Shattered Lash (Weapon)", "Whipclaw (Weapon)", "Garuda Talons", "Garuda Prime Talons", "Valkyr Talons", "Noctua (Weapon)" };
            foreach (string e in exalted) if (string.Equals(item, e, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        List<string> GetRivenPriority(BuildDef b)
        {
            if (b.rivenPriority != null && b.rivenPriority.Count > 0) return b.rivenPriority;
            // fallback por categoria (builds antigas sem o campo)
            if (b.category == "Melee")
                return new List<string>(new string[] { "Chance Crítica", "Dano Crítico", "Velocidade de Ataque", "Chance de Status" });
            if (b.category == "Secondary")
                return new List<string>(new string[] { "Chance Crítica + Dano Crítico", "Multishot", "Chance de Status", "Cadência de Tiro" });
            return new List<string>(new string[] { "Chance Crítica + Dano Crítico", "Multishot", "Chance de Status", "Cadência de Tiro" });
        }

        int FillVariations(BuildDef b, int W, int y)
        {
            RichLabel(detailContent, "VARIAÇÕES DESTE ITEM — mesma categoria, builds diferentes", 0, y, W, 20, 10, FontStyle.Bold, Theme.Faint);
            y += 30;
            List<BuildDef> vars = new List<BuildDef>();
            foreach (BuildDef x in allBuilds)
            {
                string gx = x.group ?? x.item; string gb = b.group ?? b.item;
                if (gx == gb) vars.Add(x);
            }
            if (vars.Count <= 1)
            {
                Panel box = SectionBox(0, y, W, 80);
                RichLabel(box, "Só existe esta variação cadastrada para " + b.item + ".\nCrie a sua versão em \"+ Nova Build\" e ela aparecerá aqui como variação.", 16, 16, W - 32, 48, 10.5f, FontStyle.Regular, Theme.Dim);
                return y + 80;
            }
            int cols = 2; int gap = 12;
            int cw = (W - gap) / 2;
            int cy = y;
            int col = 0;
            foreach (BuildDef v in vars)
            {
                RoundPanel card = new RoundPanel();
                card.Location = new Point(col * (cw + gap), cy);
                card.Size = new Size(cw, 96);
                card.Fill = v.id == b.id ? Theme.Panel2 : Theme.Panel;
                card.Border = v.id == b.id ? Theme.Accent : Theme.Line;
                detailContent.Controls.Add(card);

                Avatar av = new Avatar();
                av.Caption = Theme.Initials(v.item); av.AccentColor = Theme.CategoryColor(v.category);
                av.ItemKey = v.item;
                av.Size = new Size(46, 46); av.Location = new Point(12, 12);
                card.Controls.Add(av);
                RichLabel(card, v.name, 68, 10, cw - 150, 20, 11.5f, FontStyle.Bold, Theme.Text);
                RichLabel(card, v.variant + "  •  TIER " + v.tier + "  •  " + v.forma + " Forma(s)", 68, 32, cw - 150, 18, 9, FontStyle.Bold, Theme.Accent);
                RichLabel(card, v.pairsWith ?? "", 68, 54, cw - 150, 34, 9, FontStyle.Regular, Theme.Dim);

                Button open = Theme.MakeButton(v.id == b.id ? "Atual" : "Abrir →", v.id == b.id ? Theme.Panel3 : Theme.Accent, v.id == b.id ? Theme.Dim : Color.FromArgb(8, 30, 27), 9.5f);
                open.Size = new Size(84, 32); open.Location = new Point(cw - 96, 32);
                BuildDef captured = v;
                open.Click += delegate { PopulateDetail(captured, "mods"); detailPanel.AutoScrollPosition = new Point(0, 0); };
                card.Controls.Add(open);

                col++;
                if (col >= cols) { col = 0; cy += 108; }
            }
            if (col > 0) cy += 108;
            return cy;
        }

        void AddFarmItem(FlowLayoutPanel host, BuildDef b, string key, string title, string source, int width, string imgKey, bool imgIsMod)
        {
            string fullKey = b.id + "|" + key;
            bool done = user.farmChecked != null && user.farmChecked.Contains(fullKey);

            RoundPanel row = new RoundPanel();
            row.Width = width; row.Height = 52; row.Fill = Theme.Panel; row.Border = Theme.Line; row.Radius = 12;
            row.Margin = new Padding(0, 0, 0, 8);
            host.Controls.Add(row);

            if (imgKey != null)
            {
                Avatar av = new Avatar();
                av.Caption = Theme.Initials(imgKey);
                av.AccentColor = imgIsMod ? Theme.Accent : Theme.CategoryColor(b.category);
                if (imgIsMod) av.ModKey = imgKey; else av.ItemKey = imgKey;
                av.Size = new Size(32, 32); av.Location = new Point(8, 10);
                row.Controls.Add(av);
            }

            FarmCheck chk = new FarmCheck();
            chk.TextVal = title;
            chk.ForeColor = done ? Theme.Faint : Theme.Text;
            chk.Location = new Point(imgKey != null ? 46 : 10, 6); chk.Size = new Size(width - (imgKey != null ? 58 : 22), 24);
            chk.Checked = done;
            chk.CheckedChanged += delegate
            {
                if (user.farmChecked == null) user.farmChecked = new List<string>();
                if (chk.Checked) { if (!user.farmChecked.Contains(fullKey)) user.farmChecked.Add(fullKey); }
                else user.farmChecked.Remove(fullKey);
                DataStore.SaveUser(user);
               chk.ForeColor = chk.Checked ? Theme.Faint : Theme.Text;
                UpdateFarmProgress(b);
            };
            row.Controls.Add(chk);

            Label src = Theme.MakeLabel(source ?? "", 8.5f, FontStyle.Regular, Theme.Dim);
            src.AutoSize = false;
            src.Location = new Point(imgKey != null ? 74 : 38, 28); src.Size = new Size(width - (imgKey != null ? 86 : 50), 18);
            row.Controls.Add(src);
        }

        void UpdateFarmProgress(BuildDef b)
        {
            if (lblFarmProgress == null) return;
            int total = FarmTotal(b);
            int done = 0;
            foreach (string k in FarmKeys(b)) if (user.farmChecked != null && user.farmChecked.Contains(b.id + "|" + k)) done++;
            lblFarmProgress.Text = done + " de " + total + " itens farmados  (" + (total > 0 ? (done * 100 / total) : 0) + "%)";
            if (farmProgressFill != null && farmProgressFill.Parent != null)
            {
                int w = farmProgressFill.Parent.Width;
                farmProgressFill.Width = total > 0 ? (int)(w * done / (double)total) : 0;
            }
        }

        List<string> FarmKeys(BuildDef b)
        {
            List<string> keys = new List<string>();
            keys.Add("item");
            if (!string.IsNullOrEmpty(b.aura)) keys.Add("aura:" + b.aura);
            if (!string.IsNullOrEmpty(b.exilus)) keys.Add("exilus:" + b.exilus);
            if (b.mods != null) foreach (string m in b.mods) keys.Add("mod:" + m);
            if (b.arcanes != null) foreach (string a in b.arcanes) keys.Add("arc:" + a);
            for (int i = 0; i < b.forma; i++) keys.Add("forma" + i);
            return keys;
        }

        int FarmTotal(BuildDef b) { return FarmKeys(b).Count; }

        void AddFarmHeader(FlowLayoutPanel host, string text, int width)
        {
            Panel row = new Panel();
            row.Width = width; row.Height = 28; row.BackColor = Theme.Bg;
            row.Margin = new Padding(0, 10, 0, 2);
            host.Controls.Add(row);
            Label l = Theme.MakeLabel(text, 10.5f, FontStyle.Bold, Theme.Accent);
            l.Location = new Point(2, 4);
            row.Controls.Add(l);
        }

        int FillFarm(BuildDef b, int W, int y)
        {
            RichLabel(detailContent, "PLANO DE FARM — marque conforme for pegando cada peça", 0, y, W, 20, 10, FontStyle.Bold, Theme.Faint);
            y += 28;

            Panel track = new Panel();
            track.Location = new Point(0, y); track.Size = new Size(W, 16);
            track.BackColor = Theme.Panel3;
            detailContent.Controls.Add(track);
            farmProgressFill = new Panel();
            farmProgressFill.Location = new Point(0, 0); farmProgressFill.Size = new Size(0, 16);
            farmProgressFill.BackColor = Theme.Accent;
            track.Controls.Add(farmProgressFill);

            lblFarmProgress = Theme.MakeLabel("", 10, FontStyle.Bold, Theme.Accent);
            lblFarmProgress.Location = new Point(0, y + 20);
            detailContent.Controls.Add(lblFarmProgress);
            y += 48;

            farmList = new FlowLayoutPanel();
            farmList.Location = new Point(0, y);
            farmList.Size = new Size(W, 10);
            farmList.FlowDirection = FlowDirection.TopDown;
            farmList.WrapContents = false;
            farmList.AutoSize = true;
            detailContent.Controls.Add(farmList);

            int headers = 0;
            AddFarmHeader(farmList, "◆ ITEM BASE", W); headers++;
            AddFarmItem(farmList, b, "item", "Item base: " + b.item, b.itemFarm ?? "", W, b.item, false);
            ModDef aura = !string.IsNullOrEmpty(b.aura) ? DataStore.FindMod(db, b.aura) : null;
            if (aura != null) AddFarmItem(farmList, b, "aura:" + b.aura, "Aura: " + aura.name, aura.farm, W, aura.name, true);
            ModDef ex = !string.IsNullOrEmpty(b.exilus) ? DataStore.FindMod(db, b.exilus) : null;
            if (ex != null) AddFarmItem(farmList, b, "exilus:" + b.exilus, "Exilus: " + ex.name, ex.farm, W, ex.name, true);

            if (b.mods != null && b.mods.Count > 0) { AddFarmHeader(farmList, "◆ MODS (" + b.mods.Count + ")", W); headers++; }
            if (b.mods != null) foreach (string mid in b.mods)
            {
                ModDef m = DataStore.FindMod(db, mid);
                AddFarmItem(farmList, b, "mod:" + mid, m != null ? m.name : mid, m != null ? m.farm : "—", W, m != null ? m.name : mid, true);
            }
            if (b.arcanes != null && b.arcanes.Count > 0) { AddFarmHeader(farmList, "◆ ARCANES (" + b.arcanes.Count + ")", W); headers++; }
            if (b.arcanes != null) foreach (string aid in b.arcanes)
            {
                ArcaneDef a = DataStore.FindArcane(db, aid);
                AddFarmItem(farmList, b, "arc:" + aid, "Arcane: " + (a != null ? a.name : aid), a != null ? a.farm : "—", W, a != null ? a.name : aid, true);
            }
            if (b.forma > 0) { AddFarmHeader(farmList, "◆ FORMA (" + b.forma + ")", W); headers++; }
            for (int i = 0; i < b.forma; i++)
                AddFarmItem(farmList, b, "forma" + i, "Forma Orokin #" + (i + 1) + " (polaridade do slot)", "Blueprint de Forma: Foundry / drop de Relíquias Prime. Instale no item polarizando o slot.", W, null, false);

            UpdateFarmProgress(b);
            return y + 60 + FarmTotal(b) * 62 + headers * 42;
        }

        int FillHow(BuildDef b, int W, int y)
        {
            RichLabel(detailContent, "ROTAÇÃO PASSO A PASSO — como jogar com esta build", 0, y, W, 20, 10, FontStyle.Bold, Theme.Faint);
            y += 30;
            string txt = string.IsNullOrWhiteSpace(b.howToUse) ? "Sem explicação cadastrada para esta build ainda.\nEdite a build (ou crie a sua) e descreva a rotação passo a passo aqui." : b.howToUse;
            string[] steps = txt.Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int textW = Math.Max(200, W - 110);
            int stepNum = 0;
            foreach (string rawStep in steps)
            {
                string step = rawStep.Trim();
                if (step.Length == 0) continue;
                // remove numeração digitada "1)" / "1." para virar selo próprio
                string body = step;
                int sp = body.IndexOf(')');
                if (sp > 0 && sp < 4 && char.IsDigit(body[0])) body = body.Substring(sp + 1).Trim();
                else if (body.Length > 2 && char.IsDigit(body[0]) && body[1] == '.') body = body.Substring(2).Trim();
                int cpl = Math.Max(30, textW / 8);
                int lines = Math.Max(1, (body.Length + cpl - 1) / cpl);
                int ph = 22 + lines * 20;
                RoundPanel card = new RoundPanel();
                card.Location = new Point(0, y); card.Size = new Size(W, ph);
                card.Fill = Theme.Panel; card.Border = Theme.Line; card.Radius = 14;
                detailContent.Controls.Add(card);
                stepNum++;
                RoundPanel badge = MakePill(stepNum + "", Theme.Accent, Color.FromArgb(8, 30, 27), 28, 28, 12f);
                badge.Location = new Point(14, Math.Max(8, (ph - 28) / 2));
                card.Controls.Add(badge);
                RichLabel(card, body, 56, 8, textW + 40, ph - 14, 11, FontStyle.Regular, Theme.Text);
                y += ph + 10;
            }
            return y;
        }

        int FillSynergy(BuildDef b, int W, int y)
        {
            Panel box = SectionBox(0, y, W, 150);
            RichLabel(box, "COM O QUE ESTA BUILD \"CASA\"", 16, 12, W - 32, 20, 10, FontStyle.Bold, Theme.Faint);
            RichLabel(box, b.pairsWith ?? "—", 16, 38, W - 32, 26, 14, FontStyle.Bold, Theme.Accent);
            RichLabel(box, b.synergy ?? "", 16, 72, W - 32, 66, 10.5f, FontStyle.Regular, Theme.Text);
            y += 164;

            RichLabel(detailContent, "BUILDS QUE COMBINAM — clique para abrir", 0, y, W, 20, 10, FontStyle.Bold, Theme.Faint);
            y += 30;
            if (b.pairBuilds == null || b.pairBuilds.Count == 0)
            {
                RichLabel(detailContent, "Nenhuma build parceira cadastrada.", 0, y, W, 20, 10, FontStyle.Regular, Theme.Dim);
                return y + 30;
            }
            int x = 0;
            int cardW = 320, cardH = 66;
            foreach (string pid in b.pairBuilds)
            {
                BuildDef pb = null;
                foreach (BuildDef x2 in allBuilds) if (x2.id == pid) pb = x2;
                if (pb == null) continue;
                RoundPanel card = new RoundPanel();
                card.Location = new Point(x, y); card.Size = new Size(cardW, cardH);
                card.Fill = Theme.Panel2; card.Border = Theme.Line; card.Radius = 14;
                detailContent.Controls.Add(card);
                Avatar av = new Avatar();
                av.Caption = Theme.Initials(pb.item);
                av.AccentColor = Theme.CategoryColor(pb.category);
                av.ItemKey = pb.item;
                av.Size = new Size(46, 46); av.Location = new Point(10, 10);
                card.Controls.Add(av);
                RichLabel(card, pb.item, 66, 10, cardW - 140, 20, 12, FontStyle.Bold, Theme.Text);
                RichLabel(card, pb.name, 66, 32, cardW - 130, 18, 9.5f, FontStyle.Regular, Theme.Dim);
                Label open = Theme.MakeLabel("Abrir →", 10, FontStyle.Bold, Theme.Accent);
                open.AutoSize = false;
                open.TextAlign = ContentAlignment.MiddleRight;
                open.Location = new Point(cardW - 86, 22); open.Size = new Size(74, 22);
                card.Controls.Add(open);
                AttachOpen(card, pb);
                x += cardW + 12;
                if (x > W - cardW) { x = 0; y += cardH + 12; }
            }
            return y + cardH + 14;
        }

        // ---------------- ações ----------------
        BuildDef CloneBuild(BuildDef b)
        {
            BuildDef c = new BuildDef();
            c.id = "minha-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            c.name = b.name + " (minha versão)";
            c.item = b.item; c.category = b.category; c.tier = b.tier; c.variant = b.variant;
            c.group = b.group; c.pairsWith = b.pairsWith; c.itemFarm = b.itemFarm;
            c.aura = b.aura; c.exilus = b.exilus; c.forma = b.forma;
            c.mods = b.mods != null ? new List<string>(b.mods) : new List<string>();
            c.arcanes = b.arcanes != null ? new List<string>(b.arcanes) : new List<string>();
            c.stats = b.stats != null ? new List<int>(b.stats) : new List<int>(new int[] { 50, 50, 50, 50 });
            c.tags = b.tags != null ? new List<string>(b.tags) : new List<string>();
            c.synergy = b.synergy; c.howToUse = b.howToUse;
            c.pairBuilds = b.pairBuilds != null ? new List<string>(b.pairBuilds) : new List<string>();
            return c;
        }

        void OpenImportDialog()
        {
            Form dlg = new Form();
            dlg.Text = "Importar build pelo código";
            dlg.Size = new Size(560, 320);
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.BackColor = Theme.Bg;
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.MaximizeBox = false; dlg.MinimizeBox = false;

            Label l1 = Theme.MakeLabel("Cole o código de compartilhamento (começa com MIAU1.):", 10.5f, FontStyle.Bold, Theme.Text);
            l1.Location = new Point(18, 16); dlg.Controls.Add(l1);
            Label l2 = Theme.MakeLabel("A build entra como uma build sua, em \"Minhas builds\" — mods desconhecidos são ignorados com aviso.", 9, FontStyle.Regular, Theme.Dim);
            l2.Location = new Point(18, 42); dlg.Controls.Add(l2);

            TextBox txt = Theme.MakeSearch("");
            txt.Multiline = true; txt.ScrollBars = ScrollBars.Vertical;
            txt.Font = Theme.F(9, FontStyle.Regular);
            txt.Location = new Point(18, 68); txt.Size = new Size(524, 130);
            dlg.Controls.Add(txt);

            Button btnOk = Theme.MakeButton("Importar build", Theme.Accent, Color.FromArgb(8, 30, 27), 10.5f);
            btnOk.Size = new Size(150, 36); btnOk.Location = new Point(392, 214);
            dlg.Controls.Add(btnOk);
            Button btnCancel = Theme.MakeButton("Cancelar", Theme.Panel3, Theme.Text, 10.5f);
            btnCancel.Size = new Size(110, 36); btnCancel.Location = new Point(272, 214);
            btnCancel.Click += delegate { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
            dlg.Controls.Add(btnCancel);

            btnOk.Click += delegate
            {
                string err;
                BuildDef nb = DataStore.DecodeBuildCode(txt.Text, out err);
                if (nb == null)
                {
                    MessageBox.Show(err ?? "Código inválido.", "Importar build", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                int dropped = 0;
                List<string> kept = new List<string>();
                foreach (string mid in nb.mods)
                {
                    if (DataStore.FindMod(db, mid) != null) kept.Add(mid);
                    else dropped++;
                }
                nb.mods = kept;
                if (nb.aura != null && DataStore.FindMod(db, nb.aura) == null) { nb.aura = ""; dropped++; }
                if (nb.exilus != null && DataStore.FindMod(db, nb.exilus) == null) { nb.exilus = ""; dropped++; }
                List<string> keptArc = new List<string>();
                if (nb.arcanes != null) foreach (string aid in nb.arcanes) { if (DataStore.FindArcane(db, aid) != null) keptArc.Add(aid); else dropped++; }
                nb.arcanes = keptArc;
                nb.id = "minha-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                nb.IsMine = true;
                if (string.IsNullOrWhiteSpace(nb.group)) nb.group = nb.category == "Warframe" ? nb.item : WeaponGroupFallback(nb.item);
                user.myBuilds.Add(nb);
                DataStore.SaveUser(user);
                RebuildAllBuilds(); ApplyFavorites();
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
                RefreshGrid();
                OpenBuild(nb);
                SetStatus("Build importada: " + nb.item + " — " + nb.name + (dropped > 0 ? " (" + dropped + " mod(s) desconhecido(s) ignorado(s))" : ""));
            };
            dlg.ShowDialog(this);
        }

        static string WeaponGroupFallback(string item)
        {
            string g = item ?? "";
            foreach (string p in new string[] { "Kuva ", "Tenet ", "Coda ", "Prisma ", "Sancti ", "Secura ", "Telos ", "Vaykor ", "Synoid ", "Rakta ", "Mara ", "Dex " })
            {
                if (g.StartsWith(p)) { g = g.Substring(p.Length); break; }
            }
            foreach (string s in new string[] { " Prime", " Vandal", " Wraith" })
            {
                if (g.EndsWith(s)) g = g.Substring(0, g.Length - s.Length);
            }
            return g;
        }

        void OpenBuilder(BuildDef existing)
        {
            BuilderForm bf = new BuilderForm(db, existing);
            if (bf.ShowDialog(this) == DialogResult.OK && bf.Result != null)
            {
                BuildDef nb = bf.Result;
                nb.IsMine = true;
                // substitui se for edição
                user.myBuilds.RemoveAll(delegate(BuildDef x) { return x.id == nb.id; });
                user.myBuilds.Add(nb);
                DataStore.SaveUser(user);
                RebuildAllBuilds(); ApplyFavorites();
                RefreshGrid();
                OpenBuild(nb);
                SetStatus("Build salva! Ela fica em \"Minhas builds\" e no arquivo " + Path.GetFileName(DataStore.UserFile()) + " (portátil).");
            }
        }

        void DeleteMine(BuildDef b)
        {
            if (MessageBox.Show("Excluir a build \"" + b.name + "\"?\nIsso não afeta as builds da comunidade.", "Excluir minha build", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            user.myBuilds.RemoveAll(delegate(BuildDef x) { return x.id == b.id; });
            DataStore.SaveUser(user);
            RebuildAllBuilds(); ApplyFavorites();
            CloseDetail();
            SetStatus("Build excluída.");
        }

        void ExportBuild(BuildDef b)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("MIAUFRAME — Warframe Builds");
            sb.AppendLine("==========================");
            sb.AppendLine(b.item + "  —  " + b.name);
            sb.AppendLine("Categoria: " + Theme.CategoryPt(b.category) + " | Tier " + b.tier + " | " + b.variant + " | Forma: " + b.forma);
            sb.AppendLine("Casa com: " + (b.pairsWith ?? ""));
            sb.AppendLine("");
            ModDef aura = !string.IsNullOrEmpty(b.aura) ? DataStore.FindMod(db, b.aura) : null;
            if (aura != null) sb.AppendLine("Aura: " + aura.name + "  —  Farmar: " + aura.farm);
            ModDef ex = !string.IsNullOrEmpty(b.exilus) ? DataStore.FindMod(db, b.exilus) : null;
            if (ex != null) sb.AppendLine("Exilus: " + ex.name + "  —  Farmar: " + ex.farm);
            sb.AppendLine("");
            sb.AppendLine("MODS:");
            if (b.mods != null) foreach (string mid in b.mods)
            {
                ModDef m = DataStore.FindMod(db, mid);
                sb.AppendLine(" - " + (m != null ? m.name : mid) + (m != null ? "  (farm: " + m.farm + ")" : ""));
            }
            if (b.arcanes != null && b.arcanes.Count > 0)
            {
                sb.AppendLine("");
                sb.AppendLine("ARCANES:");
                foreach (string aid in b.arcanes) { ArcaneDef a = DataStore.FindArcane(db, aid); sb.AppendLine(" - " + (a != null ? a.name : aid) + (a != null ? "  (farm: " + a.farm + ")" : "")); }
            }
            sb.AppendLine("");
            sb.AppendLine("COMO FARMAR O ITEM: " + (b.itemFarm ?? ""));
            sb.AppendLine("");
            sb.AppendLine("COMO USAR:");
            sb.AppendLine(b.howToUse ?? "");
            sb.AppendLine("");
            sb.AppendLine("SINERGIA: " + (b.synergy ?? ""));

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "Texto (*.txt)|*.txt";
            dlg.FileName = (b.item + " - " + b.name).Replace(" ", "_").Replace("/", "-") + ".txt";
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                SetStatus("Build exportada para " + dlg.FileName);
            }
        }

        void SetStatus(string s) { if (lblGridCount != null) lblGridCount.Text = s; }

        // ---------------- configurações / ajuda ----------------
        void OpenSettings()
        {
            SettingsForm sf = new SettingsForm(user.updateUrl, user.dataUrl);
            if (sf.ShowDialog(this) == DialogResult.OK)
            {
                user.updateUrl = sf.UpdateUrl;
                user.dataUrl = sf.DataUrl;
                DataStore.SaveUser(user);
                SetStatus("URLs salvas. Use \"⬆ Novo App\" e \"⟳ Dados do jogo\" no topo para atualizar.");
            }
        }

        void OpenHelp()
        {
            Form h = new Form();
            h.Text = "Como usar — MiauFrame";
            h.Size = new Size(640, 620);
            h.StartPosition = FormStartPosition.CenterParent;
            h.BackColor = Theme.Bg;
            TextBox tb = new TextBox();
            tb.Multiline = true; tb.ReadOnly = true;
            tb.Dock = DockStyle.Fill;
            tb.BackColor = Theme.Panel; tb.ForeColor = Theme.Text;
            tb.Font = Theme.F(10.5f, FontStyle.Regular);
            tb.Text =
"COMO USAR O MIAUFRAME\r\n" +
"\r\n" +
"1) GRADE (tela inicial)\r\n" +
"   • Cada card é uma build pronta: item + nome da build, tier (S/A/B),\r\n" +
"     quantas Forma(s), e 'casa com' quem ela combina.\r\n" +
"   • Use a busca (Ctrl+F) e os filtros da esquerda (categoria, tier,\r\n" +
"     Steel Path/Incarnon, ordenação). A estrela ☆ favorita a build.\r\n" +
"\r\n" +
"2) ABRIR UMA BUILD (clique no card)\r\n" +
"   • MODS: grade 4x2 igual ao Arsenal do jogo (polaridade colorida,\r\n" +
"     custo, efeito). Passe o mouse sobre um mod para ver onde farmar.\r\n" +
"     Aura, Exilus e Arcanes ficam logo abaixo.\r\n" +
"   • VARIAÇÕES: outras builds do mesmo item (ex.: as duas do Volt).\r\n" +
"   • COMO FARMAR: checklist item a item (item base, cada mod, arcane\r\n" +
"     e Forma) com a fonte de drop. Marque conforme pegar — o progresso\r\n" +
"     salva sozinho neste computador/pendrive.\r\n" +
"   • COMO USAR: rotação passo a passo da build.\r\n" +
"   • SINERGIA: com que Warframe/arma ela casa e builds parceiras.\r\n" +
"\r\n" +
"3) CRIAR SUA BUILD (+ Nova Build ou Ctrl+N)\r\n" +
"   • Dê nome, escolha item/categoria/tier, clique nos mods do catálogo\r\n" +
"     da esquerda para preencher os 8 slots (clique no slot p/ remover).\r\n" +
"     Escolha Aura, Exilus e 2 Arcanes, escreva sinergia e rotação.\r\n" +
"   • Salve: ela aparece em 'Minhas builds' e na aba Variações do item.\r\n" +
"\r\n" +
"4) ATUALIZAÇÕES (o app acompanha o jogo)\r\n" +
"   • '⟳ Dados do jogo': baixa a builds.json nova do GitHub (mods/builds\r\n" +
"     do meta atual) sem trocar o exe.\r\n" +
"   • '⬆ Novo App': baixa o exe novo pelo manifest.json, confere o\r\n" +
"     SHA256 e se atualiza sozinho.\r\n" +
"   • As duas URLs se colam uma vez em ⚙ (veja o README do repositório).\r\n" +
"\r\n" +
"5) PORTÁTIL: pode rodar do pendrive. Seus favoritos, checklist e suas\r\n" +
"   builds ficam no arquivo warframeforge-user.json ao lado do exe\r\n" +
"   (se a pasta não for gravável, em %AppData%\\WarframeBuildForge).\r\n" +
"\r\n" +
"Atalhos: Ctrl+F busca • Ctrl+N nova build • Esc volta para a grade.\r\n" +
"Projeto de fã, sem vínculo com a Digital Extremes. Warframe é marca de seus donos.";
            h.Controls.Add(tb);
            h.ShowDialog(this);
        }

        // ---------------- atualizações ----------------
        void DownloadData(bool manual)
        {
            if (string.IsNullOrWhiteSpace(user.dataUrl))
            {
                if (manual)
                {
                    if (MessageBox.Show("Nenhuma URL de dados configurada.\n\nAbrir as configurações para colar a URL da builds.json (GitHub raw) agora?", "Atualizar dados", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) OpenSettings();
                }
                return;
            }
            SetStatus("Baixando builds.json do GitHub...");
            string url = user.dataUrl;
            Thread t = new Thread(delegate()
            {
                try
                {
                    string json = DataStore.DownloadString(url);
                    BuildDatabase nd = DataStore.ParseDb(json);
                    if (nd == null) throw new Exception("O arquivo baixado não é uma builds.json válida.");
                    File.WriteAllText(Path.Combine(DataStore.AppDataDir, "builds.json"), json, new UTF8Encoding(false));
                    BeginInvoke(new Action(delegate()
                    {
                        db = nd;
                        RebuildAllBuilds(); ApplyFavorites();
                        if (current != null) PopulateDetail(current, currentTab); else RefreshGrid();
                        UpdateCatCounts();
                        SetDbInfo("Base v" + (db.version ?? "?") + " (atualizada)", "Base v" + (db.version ?? "?") + " • baixada agora\n" + (db.gameNote ?? ""));
                        SetStatus("Dados atualizados! Base v" + db.version + " (" + db.builds.Count + " builds). Meta do jogo renovado sem trocar o exe.");
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(delegate() { SetStatus("Falha ao baixar dados: " + ex.Message); if (manual) MessageBox.Show("Não consegui baixar a builds.json.\nVerifique sua internet e a URL em ⚙.\n\n" + ex.Message, "Atualizar dados", MessageBoxButtons.OK, MessageBoxIcon.Error); }));
                }
            });
            t.IsBackground = true; t.Start();
        }

        void CheckAppUpdate(bool manual)
        {
            if (string.IsNullOrWhiteSpace(user.updateUrl))
            {
                if (manual && MessageBox.Show("Nenhuma URL de atualização configurada.\n\nAbrir as configurações para colar a URL do manifest.json agora?", "Novo App", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) OpenSettings();
                return;
            }
            if (manual) SetStatus("Verificando nova versão do app...");
            string url = user.updateUrl;
            Thread t = new Thread(delegate()
            {
                UpdateManifest man = null;
                try { man = DataStore.ParseManifest(DataStore.DownloadString(url)); } catch { }
                if (man == null || string.IsNullOrEmpty(man.version))
                {
                    if (manual) BeginInvoke(new Action(delegate() { SetStatus("Não consegui ler o manifest de atualização."); }));
                    return;
                }
                if (DataStore.CompareVersions(man.version, DataStore.CurrentVersion) <= 0)
                {
                    if (manual) BeginInvoke(new Action(delegate() { SetStatus("Você já está na versão mais nova (v" + DataStore.CurrentVersion + ")."); MessageBox.Show("O app já está atualizado (v" + DataStore.CurrentVersion + ").", "Novo App", MessageBoxButtons.OK, MessageBoxIcon.Information); }));
                    return;
                }
                string ver = man.version; string dl = man.downloadUrl; string sha = man.sha256; string notes = man.notes;
                BeginInvoke(new Action(delegate()
                {
                    string msg = "Nova versão do app disponível: v" + ver + " (você está no v" + DataStore.CurrentVersion + ").\n\n" + (notes ?? "") + "\nBaixar e atualizar agora? O app vai fechar e reabrir sozinho.";
                    if (MessageBox.Show(msg, "Novo App", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { SetStatus("Atualização adiada."); return; }
                    SetStatus("Baixando o exe novo...");
                    Thread t2 = new Thread(delegate()
                    {
                        try
                        {
                            string tmp = DataStore.DownloadFileToTemp(dl, ".exe");
                            if (!string.IsNullOrWhiteSpace(sha))
                            {
                                string got = DataStore.Sha256OfFile(tmp);
                                if (!got.Equals(sha.Trim(), StringComparison.OrdinalIgnoreCase)) throw new Exception("O SHA256 do arquivo baixado não bateu com o manifesto. Atualização cancelada por segurança.");
                            }
                            BeginInvoke(new Action(delegate()
                            {
                                DataStore.ApplyExeUpdate(tmp);
                                MessageBox.Show("Atualização aplicada! O app vai fechar e reabrir já na versão nova.", "Novo App", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                Application.Exit();
                            }));
                        }
                        catch (Exception ex)
                        {
                            BeginInvoke(new Action(delegate() { SetStatus("Falha na atualização: " + ex.Message); MessageBox.Show("Falha ao baixar/atualizar:\n" + ex.Message, "Novo App", MessageBoxButtons.OK, MessageBoxIcon.Error); }));
                        }
                    });
                    t2.IsBackground = true; t2.Start();
                }));
            });
            t.IsBackground = true; t.Start();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            formShown = true;
            LayoutMain();
            if (layoutTop != null) layoutTop();
            if (grid != null && grid.Controls.Count == 0) BeginInvoke(new Action(delegate { if (grid.Controls.Count == 0) RefreshGrid(); }));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            // teclas 1-6 trocam de aba no detalhe (se não estiver digitando num campo)
            if (detailPanel != null && detailPanel.Visible && current != null && !(ActiveControl is TextBox) && !e.Control && !e.Alt)
            {
                string[] tabOrder = new string[] { "overview", "mods", "variations", "farm", "how", "synergy" };
                int idx = -1;
                if (e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D6) idx = (int)e.KeyCode - (int)Keys.D1;
                if (idx >= 0 && idx < tabOrder.Length)
                {
                    PopulateDetail(current, tabOrder[idx]);
                    e.Handled = true;
                    return;
                }
            }
            if (e.Control && e.KeyCode == Keys.F) { txtSearch.Focus(); txtSearch.SelectAll(); e.Handled = true; }
            else if (e.Control && e.KeyCode == Keys.N) { OpenBuilder(null); e.Handled = true; }
            else if (e.KeyCode == Keys.Escape && detailPanel.Visible) { CloseDetail(); e.Handled = true; }
        }
    }

    // TextBox com placeholder (o .NET antigo não tem PlaceholderText)
    public static class TextBoxPlaceholder
    {
        public static void PlaceholderTextCompat(this TextBox tb, string text)
        {
            tb.Text = text;
            tb.ForeColor = Theme.Faint;
            tb.GotFocus += delegate { if (tb.Text == text) { tb.Text = ""; tb.ForeColor = Theme.Text; } };
            tb.LostFocus += delegate { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.Text = text; tb.ForeColor = Theme.Faint; } };
        }
        public static string RealText(this TextBox tb, string placeholder)
        {
            return tb.Text == placeholder ? "" : tb.Text;
        }
    }

    public class SettingsForm : Form
    {
        TextBox txtUpdate, txtData;
        public string UpdateUrl { get { return txtUpdate.Text.Trim(); } }
        public string DataUrl { get { return txtData.Text.Trim(); } }
        public SettingsForm(string updateUrl, string dataUrl)
        {
            Text = "Configurações — URLs de atualização (GitHub)";
            Size = new Size(620, 300);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;

            Label l1 = Theme.MakeLabel("URL do manifest.json (atualização do APP):", 10, FontStyle.Bold, Theme.Text);
            l1.Location = new Point(20, 18); Controls.Add(l1);
            txtUpdate = Theme.MakeSearch(""); txtUpdate.Location = new Point(20, 44); txtUpdate.Size = new Size(560, 28); txtUpdate.Text = updateUrl ?? ""; Controls.Add(txtUpdate);
            Label l2 = Theme.MakeLabel("Ex.: https://raw.githubusercontent.com/SEU-USUARIO/SEU-REPO/main/manifest.json", 8.5f, FontStyle.Regular, Theme.Dim);
            l2.Location = new Point(20, 76); Controls.Add(l2);

            Label l3 = Theme.MakeLabel("URL da builds.json (dados/meta do jogo):", 10, FontStyle.Bold, Theme.Text);
            l3.Location = new Point(20, 112); Controls.Add(l3);
            txtData = Theme.MakeSearch(""); txtData.Location = new Point(20, 138); txtData.Size = new Size(560, 28); txtData.Text = dataUrl ?? ""; Controls.Add(txtData);
            Label l4 = Theme.MakeLabel("Ex.: https://raw.githubusercontent.com/SEU-USUARIO/SEU-REPO/main/builds.json", 8.5f, FontStyle.Regular, Theme.Dim);
            l4.Location = new Point(20, 170); Controls.Add(l4);

            Button ok = Theme.MakeButton("Salvar", Theme.Accent, Color.FromArgb(8, 30, 27), 10f);
            ok.Size = new Size(120, 36); ok.Location = new Point(460, 214);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);
            Button cancel = Theme.MakeButton("Cancelar", Theme.Panel3, Theme.Text, 10f);
            cancel.Size = new Size(120, 36); cancel.Location = new Point(330, 214);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);
        }
    }
}
