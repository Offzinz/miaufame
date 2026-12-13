using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace WarframeBuildForge
{
    public class BuilderForm : Form
    {
        BuildDatabase db;
        public BuildDef Result;
        BuildDef editing;

        TextBox txtName, txtItem, txtPairs, txtTag, txtFarm, txtSynergy, txtHow, txtSearchCatalog;
        DarkCombo cmbCategory, cmbTier, cmbAura, cmbExilus, cmbArc1, cmbArc2;
        NumericUpDown numForma;
        ListBox lstCatalog;
        Avatar previewAv;
        Label previewName;
        Label lblCapacity;
        Panel slotsPanel;
        List<Button> slotButtons = new List<Button>();
        List<string> slots = new List<string>();
        List<ModDef> catalogAll = new List<ModDef>();

        public BuilderForm(BuildDatabase database, BuildDef existing)
        {
            db = database;
            editing = existing;
            Text = existing != null && existing.IsMine ? "Editar minha build" : (existing != null ? "Criar minha versão desta build" : "Nova build");
            Size = new Size(1120, 760);
            MinimumSize = new Size(980, 680);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            Font = Theme.F(9.5f, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.Sizable;

            BuildCatalog();

            Panel scroll = new Panel();
            scroll.Dock = DockStyle.Fill; scroll.AutoScroll = true; scroll.BackColor = Theme.Bg;
            Controls.Add(scroll);
            Panel content = new Panel();
            content.Width = 1080; content.Height = 1040; content.BackColor = Theme.Bg;
            scroll.Controls.Add(content);
            scroll.Resize += delegate { content.Width = Math.Max(980, scroll.ClientSize.Width - 8); LayoutSlots(content); };

            int x = 18, y = 14;

            Label title = Theme.MakeLabel(Text, 16, FontStyle.Bold, Theme.Text);
            title.Location = new Point(x, y); content.Controls.Add(title); y += 34;
            Label hint = Theme.MakeLabel("Escolha os mods no catálogo (clique adiciona no primeiro slot livre; clique no slot remove). Depois escreva sinergia e rotação.", 9.5f, FontStyle.Regular, Theme.Dim);
            hint.Location = new Point(x, y); content.Controls.Add(hint); y += 28;

            // esquerda: dados
            int leftW = 470;
            y = AddField(content, x, y, leftW, "Nome da build *", out txtName);
            y = AddField(content, x, y, leftW, "Item (Warframe ou arma) *  — ex.: Saryn Prime, Nataruk, Hate", out txtItem);
            y += 2;
            cmbCategory = AddCombo(content, x, y, leftW, "Categoria", new string[] { "Warframe", "Primary", "Secondary", "Melee" }); y += 52;
            cmbTier = AddCombo(content, x, y, leftW, "Tier", new string[] { "S", "A", "B", "C" }); y += 52;

            Label lf = Theme.MakeLabel("Forma (quantidade usada)", 9, FontStyle.Bold, Theme.Dim);
            lf.Location = new Point(x, y); content.Controls.Add(lf);
            numForma = new NumericUpDown();
            numForma.Minimum = 0; numForma.Maximum = 8; numForma.Value = 3;
            numForma.Location = new Point(x, y + 20); numForma.Width = 90;
            numForma.BackColor = Theme.Panel2; numForma.ForeColor = Theme.Text;
            content.Controls.Add(numForma);
            y += 56;

            y = AddField(content, x, y, leftW, "Casa com (sinergia rápida) — ex.: Dante (Overguard)", out txtPairs);
            y = AddField(content, x, y, leftW, "Tags separadas por vírgula — ex.: Steel Path, Incarnon, Farm", out txtTag);
            y = AddField(content, x, y, leftW, "Como farmar o item (resumo)", out txtFarm);

            cmbAura = AddCombo(content, x, y, leftW, "Aura (Warframes)", AuraNames()); y += 52;
            cmbExilus = AddCombo(content, x, y, leftW, "Mod Exilus", ExilusNames()); y += 52;
            cmbArc1 = AddCombo(content, x, y, leftW, "Arcane 1", ArcaneNames()); y += 52;
            cmbArc2 = AddCombo(content, x, y, leftW, "Arcane 2", ArcaneNames()); y += 56;

            y = AddBigField(content, x, y, leftW, "Sinergia / explicação (por que esta build funciona)", out txtSynergy, 76);
            y = AddBigField(content, x, y, leftW, "Como usar (rotação passo a passo, um passo por linha)", out txtHow, 110);

            // direita: catálogo + slots
            int rx = x + leftW + 24;
            int rw = 560;
            Label lh = Theme.MakeLabel("SLOTS DE MODS (8) — clique num slot para remover", 10, FontStyle.Bold, Theme.Accent);
            lh.Location = new Point(rx, 96); content.Controls.Add(lh);
            lblCapacity = Theme.MakeLabel("", 9.5f, FontStyle.Bold, Theme.Accent);
            lblCapacity.AutoSize = false;
            lblCapacity.TextAlign = ContentAlignment.MiddleRight;
            lblCapacity.Location = new Point(rx + 340, 97); lblCapacity.Size = new Size(rw - 340, 20);
            content.Controls.Add(lblCapacity);

            slotsPanel = new Panel();
            slotsPanel.Location = new Point(rx, 122); slotsPanel.Size = new Size(rw, 252);
            slotsPanel.BackColor = Theme.Bg;
            content.Controls.Add(slotsPanel);
            LayoutSlots(content);

            Label lc = Theme.MakeLabel("CATÁLOGO DE MODS — clique para adicionar", 10, FontStyle.Bold, Theme.Accent);
            lc.Location = new Point(rx, 384); content.Controls.Add(lc);

            txtSearchCatalog = Theme.MakeSearch("");
            txtSearchCatalog.Location = new Point(rx, 408); txtSearchCatalog.Size = new Size(rw, 28);
            txtSearchCatalog.TextChanged += delegate { RefreshCatalog(); };
            content.Controls.Add(txtSearchCatalog);

            lstCatalog = new ListBox();
            lstCatalog.Location = new Point(rx, 444); lstCatalog.Size = new Size(rw - 84, 210);
            lstCatalog.BackColor = Theme.Panel; lstCatalog.ForeColor = Theme.Text;
            lstCatalog.Font = Theme.F(9.5f, FontStyle.Regular);
            lstCatalog.IntegralHeight = false;
            lstCatalog.Click += delegate
            {
                ModDef m = lstCatalog.SelectedItem as ModDef;
                if (m != null) AddToSlots(m.id);
            };
            content.Controls.Add(lstCatalog);

            previewAv = new Avatar();
            previewAv.Size = new Size(72, 72); previewAv.Location = new Point(rx + rw - 76, 444);
            previewAv.Caption = "?"; previewAv.AccentColor = Theme.Accent;
            content.Controls.Add(previewAv);
            previewName = Theme.MakeLabel("Selecione um mod para ver a foto", 8.5f, FontStyle.Regular, Theme.Dim);
            previewName.AutoSize = false;
            previewName.TextAlign = ContentAlignment.TopCenter;
            previewName.Location = new Point(rx + rw - 84, 522); previewName.Size = new Size(88, 44);
            content.Controls.Add(previewName);
            lstCatalog.SelectedIndexChanged += delegate
            {
                ModDef m = lstCatalog.SelectedItem as ModDef;
                if (m == null) return;
                previewAv.ItemImage = null;
                previewAv.ModKey = m.name;
                previewAv.Caption = Theme.Initials(m.name);
                previewAv.AccentColor = Theme.PolarityColor(m.polarity);
                previewAv.Invalidate();
                previewName.Text = m.name;
            };
            RefreshCatalog();

            // botões fixos no rodapé (fora da rolagem)
            Panel bottomBar = new Panel();
            bottomBar.Dock = DockStyle.Bottom; bottomBar.Height = 58; bottomBar.BackColor = Theme.Panel;
            Controls.Add(bottomBar);
            bottomBar.SendToBack();

            Button save = Theme.MakeButton("Salvar build", Theme.Accent, Color.FromArgb(8, 30, 27), 11f);
            save.Size = new Size(170, 40);
            save.Click += delegate { TrySave(); };
            bottomBar.Controls.Add(save);

            Button cancel = Theme.MakeButton("Cancelar", Theme.Panel3, Theme.Text, 11f);
            cancel.Size = new Size(130, 40);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            bottomBar.Controls.Add(cancel);

            bottomBar.Resize += delegate
            {
                int bw = bottomBar.ClientSize.Width;
                save.Location = new Point(bw - 186, 9);
                cancel.Location = new Point(bw - 326, 9);
            };

            Prefill(existing);
            RefreshSlots();
        }

        void BuildCatalog()
        {
            catalogAll = new List<ModDef>();
            if (db.mods != null) catalogAll.AddRange(db.mods);
            slots = new List<string>();
            for (int i = 0; i < 8; i++) slots.Add("");
        }

        string[] AuraNames()
        {
            List<string> l = new List<string>();
            l.Add("(nenhuma)");
            foreach (ModDef m in catalogAll) if (m.IsAura) l.Add(m.name);
            return l.ToArray();
        }

        string[] ExilusNames()
        {
            List<string> l = new List<string>();
            l.Add("(nenhum)");
            foreach (ModDef m in catalogAll) if (m.IsExilus) l.Add(m.name);
            return l.ToArray();
        }

        string[] ArcaneNames()
        {
            List<string> l = new List<string>();
            l.Add("(nenhum)");
            if (db.arcanes != null) foreach (ArcaneDef a in db.arcanes) l.Add(a.name);
            return l.ToArray();
        }

        int AddField(Panel parent, int x, int y, int w, string label, out TextBox tb)
        {
            Label l = Theme.MakeLabel(label, 9, FontStyle.Bold, Theme.Dim);
            l.Location = new Point(x, y); parent.Controls.Add(l);
            tb = Theme.MakeSearch("");
            tb.Location = new Point(x, y + 20); tb.Size = new Size(w, 28);
            parent.Controls.Add(tb);
            return y + 56;
        }

        int AddBigField(Panel parent, int x, int y, int w, string label, out TextBox tb, int h)
        {
            Label l = Theme.MakeLabel(label, 9, FontStyle.Bold, Theme.Dim);
            l.Location = new Point(x, y); parent.Controls.Add(l);
            tb = Theme.MakeSearch("");
            tb.Multiline = true; tb.ScrollBars = ScrollBars.Vertical;
            tb.Location = new Point(x, y + 20); tb.Size = new Size(w, h);
            parent.Controls.Add(tb);
            return y + 28 + h;
        }

        DarkCombo AddCombo(Panel parent, int x, int y, int w, string label, string[] items)
        {
            Label l = Theme.MakeLabel(label, 9, FontStyle.Bold, Theme.Dim);
            l.Location = new Point(x, y); parent.Controls.Add(l);
            DarkCombo c = new DarkCombo();
            c.Items.AddRange(items);
            c.Location = new Point(x, y + 20); c.Size = new Size(w, 28);
            c.SelectedIndex = 0;
            parent.Controls.Add(c);
            return c;
        }

        void LayoutSlots(Panel content)
        {
            if (slotsPanel == null) return;
            for (int i = slotButtons.Count - 1; i >= 0; i--) slotsPanel.Controls.Remove(slotButtons[i]);
            slotButtons.Clear();
            int cols = 4, gap = 10;
            int sw = Math.Max(110, (slotsPanel.Width - (cols - 1) * gap) / cols);
            int sh = 112;
            for (int i = 0; i < 8; i++)
            {
                int idx = i;
                Button b = MakeSlotButton(idx);
                b.Location = new Point((i % cols) * (sw + gap), (i / cols) * (sh + gap));
                b.Size = new Size(sw, sh);
                b.Click += delegate { slots[idx] = ""; RefreshSlots(); };
                slotsPanel.Controls.Add(b);
                slotButtons.Add(b);
            }
            RefreshSlots();
        }

        Button MakeSlotButton(int idx)
        {
            Button b = new Button();
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Theme.Line;
            b.BackColor = Theme.Panel2;
            b.ForeColor = Theme.Text;
            b.Font = Theme.F(9f, FontStyle.Bold);
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.Cursor = Cursors.Hand;
            return b;
        }

        void RefreshSlots()
        {
            for (int i = 0; i < slotButtons.Count && i < 8; i++)
            {
                string id = slots[i];
                Button b = slotButtons[i];
                if (string.IsNullOrEmpty(id))
                {
                    b.Text = "Slot " + (i + 1) + "\n\n(vazio)";
                    b.ForeColor = Theme.Faint;
                    b.BackColor = Theme.Panel;
                }
                else
                {
                    ModDef m = DataStore.FindMod(db, id);
                    string nm = m != null ? m.name : id;
                    string pol = m != null ? m.polarity : "-";
                    string eff = m != null ? Shorten(m.effect, 52) : "";
                    b.Text = "[" + pol + "] " + nm + "\n\n" + eff;
                    b.ForeColor = Theme.Text;
                    b.BackColor = Theme.Panel2;
                    b.FlatAppearance.BorderColor = Theme.PolarityColor(pol);
                }
            }
            UpdateCapacity();
        }

        void UpdateCapacity()
        {
            if (lblCapacity == null) return;
            int total = 0;
            foreach (string id in slots)
            {
                if (string.IsNullOrEmpty(id)) continue;
                ModDef m = DataStore.FindMod(db, id);
                if (m != null) total += m.drain;
            }
            string auraId = ComboId(cmbAura, false);
            string exilusId = ComboId(cmbExilus, false);
            ModDef am = !string.IsNullOrEmpty(auraId) ? DataStore.FindMod(db, auraId) : null;
            if (am != null) total += am.drain;
            ModDef em = !string.IsNullOrEmpty(exilusId) ? DataStore.FindMod(db, exilusId) : null;
            if (em != null) total += em.drain;
            int formaN = numForma != null ? (int)numForma.Value : 0;
            string txt = "Custo: " + total + "/30";
            Color col = Theme.Accent;
            if (total > 60) { txt += " — acima do limite mesmo com Forma!"; col = Theme.Danger; }
            else if (total > 30 && formaN > 0) { txt += " (com Forma nas polaridades certas)"; col = Theme.Amber; }
            else if (total > 30) { txt += " — precisa de Forma!"; col = Theme.Amber; }
            lblCapacity.Text = txt;
            lblCapacity.ForeColor = col;
        }

        static string Shorten(string s, int n)
        {
            if (s == null) return "";
            return s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        }

        void AddToSlots(string id)
        {
            // se já está num slot, remove a ocorrência anterior (mover)
            slots.Remove(id);
            while (slots.Count < 8) slots.Add("");
            for (int i = 0; i < 8; i++)
            {
                if (string.IsNullOrEmpty(slots[i])) { slots[i] = id; RefreshSlots(); return; }
            }
            MessageBox.Show("Todos os 8 slots estão cheios. Clique em um slot para liberar um espaço.", "Slots cheios", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void RefreshCatalog()
        {
            string catSel = cmbCategory != null ? cmbCategory.SelectedItem.ToString() : "Warframe";
            string q = txtSearchCatalog != null ? txtSearchCatalog.Text.Trim().ToLowerInvariant() : "";
            lstCatalog.Items.Clear();
            foreach (ModDef m in catalogAll)
            {
                if (m.IsAura) continue;
                string cats = m.category ?? "";
                bool basic = cats.IndexOf("Exilus") >= 0 || cats.IndexOf(catSel) >= 0 || cats.IndexOf("Warframe") >= 0 && catSel == "Warframe";
                // mostra mods da categoria escolhida + qualquer um que case com a busca
                bool matchCat = cats.IndexOf(catSel) >= 0;
                bool inSearch = q != "" && ((m.name ?? "").ToLowerInvariant().Contains(q) || (m.effect ?? "").ToLowerInvariant().Contains(q) || cats.ToLowerInvariant().Contains(q));
                if (!matchCat && !inSearch) continue;
                if (q != "" && !inSearch && !matchCat) continue;
                lstCatalog.Items.Add(m);
            }
            // handler de troca de categoria precisa existir; ligado via evento abaixo na primeira vez
        }

        void Prefill(BuildDef b)
        {
            if (b == null) return;
            txtName.Text = b.name ?? "";
            txtItem.Text = b.item ?? "";
            SetCombo(cmbCategory, b.category);
            SetCombo(cmbTier, b.tier);
            numForma.Value = Math.Max(0, Math.Min(8, b.forma));
            txtPairs.Text = b.pairsWith ?? "";
            txtFarm.Text = b.itemFarm ?? "";
            txtSynergy.Text = b.synergy ?? "";
            txtHow.Text = b.howToUse ?? "";
            txtTag.Text = b.tags != null ? string.Join(", ", b.tags.ToArray()) : "";
            if (!string.IsNullOrEmpty(b.aura)) { ModDef a = DataStore.FindMod(db, b.aura); if (a != null) SetCombo(cmbAura, a.name); }
            if (!string.IsNullOrEmpty(b.exilus)) { ModDef e = DataStore.FindMod(db, b.exilus); if (e != null) SetCombo(cmbExilus, e.name); }
            if (b.arcanes != null && b.arcanes.Count > 0) { ArcaneDef a = DataStore.FindArcane(db, b.arcanes[0]); if (a != null) SetCombo(cmbArc1, a.name); }
            if (b.arcanes != null && b.arcanes.Count > 1) { ArcaneDef a = DataStore.FindArcane(db, b.arcanes[1]); if (a != null) SetCombo(cmbArc2, a.name); }
            slots = new List<string>();
            if (b.mods != null) slots.AddRange(b.mods);
            while (slots.Count < 8) slots.Add("");
            if (slots.Count > 8) slots = slots.GetRange(0, 8);
            RefreshCatalog();
            RefreshSlots();
        }

        void SetCombo(DarkCombo c, string val)
        {
            if (c == null || string.IsNullOrEmpty(val)) return;
            for (int i = 0; i < c.Items.Count; i++)
                if (c.Items[i].ToString().Equals(val, StringComparison.OrdinalIgnoreCase)) { c.SelectedIndex = i; return; }
        }

        string ComboId(DarkCombo c, bool arcane)
        {
            if (c == null || c.SelectedIndex <= 0 || c.SelectedItem == null) return "";
            string name = c.SelectedItem.ToString();
            if (arcane)
            {
                ArcaneDef a = DataStore.FindArcane(db, name);
                return a != null ? a.id : name;
            }
            ModDef m = DataStore.FindMod(db, name);
            return m != null ? m.id : name;
        }

        void TrySave()
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtItem.Text))
            {
                MessageBox.Show("Preencha pelo menos o nome da build e o item (Warframe/arma).", "Campos obrigatórios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            BuildDef b = new BuildDef();
            b.id = (editing != null && editing.IsMine) ? editing.id : "minha-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            b.name = txtName.Text.Trim();
            b.item = txtItem.Text.Trim();
            b.category = cmbCategory.SelectedItem.ToString();
            b.tier = cmbTier.SelectedItem.ToString();
            b.variant = "Personalizada";
            b.group = b.item;
            b.forma = (int)numForma.Value;
            b.pairsWith = txtPairs.Text.Trim();
            b.itemFarm = txtFarm.Text.Trim();
            b.synergy = txtSynergy.Text.Trim();
            b.howToUse = txtHow.Text.Trim();
            b.aura = ComboId(cmbAura, false);
            b.exilus = ComboId(cmbExilus, false);
            b.arcanes = new List<string>();
            string a1 = ComboId(cmbArc1, true); if (a1 != "") b.arcanes.Add(a1);
            string a2 = ComboId(cmbArc2, true); if (a2 != "" && a2 != a1) b.arcanes.Add(a2);
            b.mods = new List<string>();
            foreach (string s in slots) if (!string.IsNullOrEmpty(s)) b.mods.Add(s);
            b.tags = new List<string>();
            foreach (string t in txtTag.Text.Split(',')) { string tt = t.Trim(); if (tt != "") b.tags.Add(tt); }
            if (!b.tags.Contains("Minha build")) b.tags.Add("Minha build");
            b.stats = new List<int>(new int[] { 60, 60, 60, 60 });
            if (editing != null && editing.stats != null && editing.stats.Count == 4) b.stats = new List<int>(editing.stats);
            b.pairBuilds = editing != null && editing.pairBuilds != null ? new List<string>(editing.pairBuilds) : new List<string>();
            Result = b;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (cmbCategory != null) cmbCategory.SelectedIndexChanged += delegate { RefreshCatalog(); };
            if (cmbAura != null) cmbAura.SelectedIndexChanged += delegate { UpdateCapacity(); };
            if (cmbExilus != null) cmbExilus.SelectedIndexChanged += delegate { UpdateCapacity(); };
            if (numForma != null) numForma.ValueChanged += delegate { UpdateCapacity(); };
        }
    }
}
