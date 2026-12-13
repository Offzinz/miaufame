using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace WarframeBuildForge
{
    public static class DataStore
    {
        public const string CurrentVersion = "1.8.0";
        public const string DefaultUpdateUrl = "https://raw.githubusercontent.com/Offzinz/miaufame/main/manifest.json";
        public const string DefaultDataUrl = "https://raw.githubusercontent.com/Offzinz/miaufame/main/builds.json";

        public static string ExeDir
        {
            get
            {
                try { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
                catch { return Environment.CurrentDirectory; }
            }
        }

        public static string AppDataDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WarframeBuildForge");
                try { Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }

        // Pasta de dados do usuário: ao lado do exe (portátil). Se não der pra escrever, cai pro AppData.
        public static string DataDir()
        {
            string exe = ExeDir;
            try
            {
                string probe = Path.Combine(exe, ".write_test.tmp");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return exe;
            }
            catch { return AppDataDir; }
        }

        public static string UserFile() { return Path.Combine(DataDir(), "warframeforge-user.json"); }

        static JavaScriptSerializer Js()
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 20 * 1024 * 1024;
            return js;
        }

        public static string ReadEmbeddedDb()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] names = asm.GetManifestResourceNames();
            // preferir a versão compactada (builds.json.gz) — exe menor
            foreach (string name in names)
            {
                if (name.EndsWith("builds.json.gz", StringComparison.OrdinalIgnoreCase))
                {
                    using (Stream s = asm.GetManifestResourceStream(name))
                    using (System.IO.Compression.GZipStream gz = new System.IO.Compression.GZipStream(s, System.IO.Compression.CompressionMode.Decompress))
                    using (StreamReader r = new StreamReader(gz, Encoding.UTF8))
                        return r.ReadToEnd();
                }
            }
            foreach (string name in names)
            {
                if (name.EndsWith("builds.json"))
                {
                    using (Stream s = asm.GetManifestResourceStream(name))
                    using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                        return r.ReadToEnd();
                }
            }
            return null;
        }

        public static System.Drawing.Image GetAppIconImage()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string name in asm.GetManifestResourceNames())
                {
                    if (name.EndsWith("icon.png", StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(name))
                        using (System.Drawing.Image tmp = System.Drawing.Image.FromStream(s))
                            return new System.Drawing.Bitmap(tmp);
                    }
                }
            }
            catch { }
            return null;
        }

        public static System.Drawing.Icon GetFormIcon()
        {
            try
            {
                System.Drawing.Image img = GetAppIconImage();
                if (img != null) return System.Drawing.Icon.FromHandle(((System.Drawing.Bitmap)img).GetHicon());
            }
            catch { }
            return null;
        }

        public static System.Drawing.Icon GetAppIcon()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string name in asm.GetManifestResourceNames())
                {
                    if (name.EndsWith("icon.ico", StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(name))
                            return new System.Drawing.Icon(s);
                    }
                }
            }
            catch { }
            return null;
        }

        // Parser JSON mínimo e rápido (o JavaScriptSerializer tipado leva ~10s com 744 builds)
        class MiniJson
        {
            string s; int i; int len;
            public MiniJson(string text) { s = text; len = text.Length; i = 0; }
            void Ws() { while (i < len && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }
            char Peek() { Ws(); return i < len ? s[i] : '\0'; }
            public object Parse()
            {
                object v = Value();
                return v;
            }
            object Value()
            {
                char c = Peek();
                if (c == '{') return Obj();
                if (c == '[') return Arr();
                if (c == '"') return Str();
                if (c == 't') { i += 4; return true; }
                if (c == 'f') { i += 5; return false; }
                if (c == 'n') { i += 4; return null; }
                return Num();
            }
            Dictionary<string, object> Obj()
            {
                Dictionary<string, object> d = new Dictionary<string, object>();
                i++; // {
                if (Peek() == '}') { i++; return d; }
                while (true)
                {
                    string key = Str();
                    if (Peek() != ':') throw new Exception("json: esperado ':'");
                    i++;
                    d[key] = Value();
                    char c = Peek();
                    if (c == ',') { i++; continue; }
                    if (c == '}') { i++; break; }
                    throw new Exception("json: esperado ',' ou '}'");
                }
                return d;
            }
            List<object> Arr()
            {
                List<object> l = new List<object>();
                i++; // [
                if (Peek() == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value());
                    char c = Peek();
                    if (c == ',') { i++; continue; }
                    if (c == ']') { i++; break; }
                    throw new Exception("json: esperado ',' ou ']'");
                }
                return l;
            }
            string Str()
            {
                StringBuilder sb = new StringBuilder();
                i++; // "
                while (i < len)
                {
                    char c = s[i++];
                    if (c == '"') break;
                    if (c == '\\')
                    {
                        if (i >= len) break;
                        char e = s[i++];
                        switch (e)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'u':
                                if (i + 4 <= len)
                                {
                                    int code = int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                                    sb.Append((char)code);
                                    i += 4;
                                }
                                break;
                            default: sb.Append(e); break;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }
            double Num()
            {
                int start = i;
                while (i < len && ((s[i] >= '0' && s[i] <= '9') || s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E')) i++;
                return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
            }
        }

        static string JStr(Dictionary<string, object> d, string key)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null) return v.ToString();
            return null;
        }
        static int JInt(Dictionary<string, object> d, string key)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v != null)
            {
                try { return Convert.ToInt32(v); } catch { return 0; }
            }
            return 0;
        }
        static List<string> JStrList(Dictionary<string, object> d, string key)
        {
            List<string> r = new List<string>();
            object v;
            if (d != null && d.TryGetValue(key, out v) && v is List<object>)
                foreach (object o in (List<object>)v) if (o != null) r.Add(o.ToString());
            return r;
        }
        static List<int> JIntList(Dictionary<string, object> d, string key)
        {
            List<int> r = new List<int>();
            object v;
            if (d != null && d.TryGetValue(key, out v) && v is List<object>)
                foreach (object o in (List<object>)v) if (o != null) { try { r.Add(Convert.ToInt32(o)); } catch { } }
            return r;
        }

        static BuildDatabase ParseDbFast(string json)
        {
            object rootObj = new MiniJson(json).Parse();
            Dictionary<string, object> root = rootObj as Dictionary<string, object>;
            if (root == null) return null;
            BuildDatabase db = new BuildDatabase();
            db.version = JStr(root, "version");
            db.dbVersion = JInt(root, "dbVersion");
            db.updatedAt = JStr(root, "updatedAt");
            db.gameNote = JStr(root, "gameNote");
            db.mods = new List<ModDef>();
            object mv;
            if (root.TryGetValue("mods", out mv) && mv is List<object>)
                foreach (object o in (List<object>)mv)
                {
                    Dictionary<string, object> md = o as Dictionary<string, object>;
                    if (md == null) continue;
                    ModDef m = new ModDef();
                    m.id = JStr(md, "id"); m.name = JStr(md, "name"); m.polarity = JStr(md, "polarity");
                    m.drain = JInt(md, "drain"); m.category = JStr(md, "category"); m.effect = JStr(md, "effect"); m.farm = JStr(md, "farm");
                    db.mods.Add(m);
                }
            db.arcanes = new List<ArcaneDef>();
            object av;
            if (root.TryGetValue("arcanes", out av) && av is List<object>)
                foreach (object o in (List<object>)av)
                {
                    Dictionary<string, object> ad = o as Dictionary<string, object>;
                    if (ad == null) continue;
                    ArcaneDef a = new ArcaneDef();
                    a.id = JStr(ad, "id"); a.name = JStr(ad, "name"); a.effect = JStr(ad, "effect"); a.farm = JStr(ad, "farm");
                    db.arcanes.Add(a);
                }
            db.builds = new List<BuildDef>();
            object bv;
            if (root.TryGetValue("builds", out bv) && bv is List<object>)
                foreach (object o in (List<object>)bv)
                {
                    Dictionary<string, object> bd = o as Dictionary<string, object>;
                    if (bd == null) continue;
                    BuildDef b = new BuildDef();
                    b.id = JStr(bd, "id"); b.name = JStr(bd, "name"); b.item = JStr(bd, "item");
                    b.category = JStr(bd, "category"); b.tier = JStr(bd, "tier"); b.variant = JStr(bd, "variant");
                    b.group = JStr(bd, "group"); b.pairsWith = JStr(bd, "pairsWith"); b.pairBuilds = JStrList(bd, "pairBuilds");
                    b.itemFarm = JStr(bd, "itemFarm"); b.aura = JStr(bd, "aura"); b.exilus = JStr(bd, "exilus");
                    b.arcanes = JStrList(bd, "arcanes"); b.forma = JInt(bd, "forma"); b.mods = JStrList(bd, "mods");
                    b.stats = JIntList(bd, "stats"); b.tags = JStrList(bd, "tags"); b.synergy = JStr(bd, "synergy"); b.howToUse = JStr(bd, "howToUse");
                    b.rivenPriority = JStrList(bd, "rivenPriority"); b.rivenNote = JStr(bd, "rivenNote");
                    b.dps = JStr(bd, "dps");
                    object dispV;
                    if (bd.TryGetValue("disposition", out dispV) && dispV != null) { try { b.disposition = Convert.ToDouble(dispV); } catch { } }
                    db.builds.Add(b);
                }
            if (db.builds.Count == 0) return null;
            return db;
        }

        public static BuildDatabase ParseDb(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { BuildDatabase fast = ParseDbFast(json); if (fast != null) return fast; } catch { }
            try
            {
                BuildDatabase db = Js().Deserialize<BuildDatabase>(json);
                if (db == null || db.builds == null) return null;
                if (db.mods == null) db.mods = new List<ModDef>();
                if (db.arcanes == null) db.arcanes = new List<ArcaneDef>();
                return db;
            }
            catch { return null; }
        }

        static int ExtractDbVersion(string json)
        {
            if (string.IsNullOrEmpty(json)) return 0;
            int i = json.IndexOf("\"dbVersion\"", StringComparison.Ordinal);
            if (i < 0) return 0;
            int colon = json.IndexOf(':', i);
            if (colon < 0) return 0;
            int v = 0; bool any = false;
            for (int k = colon + 1; k < json.Length && k < colon + 20; k++)
            {
                char c = json[k];
                if (c >= '0' && c <= '9') { v = v * 10 + (c - '0'); any = true; }
                else if (any) break;
            }
            return v;
        }

        // Escolhe a base mais nova entre: AppData (download), ao lado do exe (zip portátil) e embutida no exe.
        // A versão é comparada sem deserializar (rápido); só a vencedora é deserializada, uma vez.
        public static BuildDatabase LoadDatabase(out string source)
        {
            source = "embutida no exe";
            string embedded = null;
            try { embedded = ReadEmbeddedDb(); } catch { }
            int bestVer = ExtractDbVersion(embedded);
            string bestJson = embedded;
            string bestSource = "embutida no exe";

            string[] candidates = new string[] {
                Path.Combine(AppDataDir, "builds.json"),
                Path.Combine(ExeDir, "builds.json")
            };
            foreach (string path in candidates)
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    int ver = ExtractDbVersion(text);
                    if (ver >= bestVer)
                    {
                        bestVer = ver; bestJson = text;
                        bestSource = path.Contains("Application Data") || path.Contains("AppData") ? "base baixada (AppData)" : "builds.json ao lado do exe";
                    }
                }
                catch { }
            }

            BuildDatabase best = ParseDb(bestJson);
            if (best == null && bestJson != embedded) best = ParseDb(embedded);
            if (best == null)
            {
                best = new BuildDatabase();
                best.version = CurrentVersion; best.dbVersion = 0;
                best.mods = new List<ModDef>(); best.arcanes = new List<ArcaneDef>(); best.builds = new List<BuildDef>();
            }
            else source = bestSource;
            return best;
        }

        public static UserData LoadUser()
        {
            try
            {
                string p = UserFile();
                if (File.Exists(p))
                {
                    UserData u = Js().Deserialize<UserData>(File.ReadAllText(p, Encoding.UTF8));
                    if (u != null)
                    {
                        if (u.favorites == null) u.favorites = new List<string>();
                        if (u.farmChecked == null) u.farmChecked = new List<string>();
                        if (u.myBuilds == null) u.myBuilds = new List<BuildDef>();
                        if (string.IsNullOrWhiteSpace(u.updateUrl)) u.updateUrl = DefaultUpdateUrl;
                        if (string.IsNullOrWhiteSpace(u.dataUrl)) u.dataUrl = DefaultDataUrl;
                        return u;
                    }
                }
            }
            catch { }
            UserData fresh = new UserData();
            fresh.updateUrl = DefaultUpdateUrl;
            fresh.dataUrl = DefaultDataUrl;
            return fresh;
        }

        public static void SaveUser(UserData u)
        {
            try { File.WriteAllText(UserFile(), Js().Serialize(u), new UTF8Encoding(false)); } catch { }
        }

        public static ModDef FindMod(BuildDatabase db, string id)
        {
            if (db == null || string.IsNullOrEmpty(id)) return null;
            foreach (ModDef m in db.mods) if (m.id == id) return m;
            foreach (ModDef m in db.mods) if (m.name != null && m.name.Equals(id, StringComparison.OrdinalIgnoreCase)) return m;
            return null;
        }

        public static ArcaneDef FindArcane(BuildDatabase db, string id)
        {
            if (db == null || string.IsNullOrEmpty(id)) return null;
            foreach (ArcaneDef a in db.arcanes) if (a.id == id) return a;
            foreach (ArcaneDef a in db.arcanes) if (a.name != null && a.name.Equals(id, StringComparison.OrdinalIgnoreCase)) return a;
            return null;
        }

        // ---------- imagens dos itens (embarcadas em images.zip no exe, extraídas sob demanda) ----------
        static System.IO.Compression.ZipArchive zipArchive;
        static Dictionary<string, System.IO.Compression.ZipArchiveEntry> zipEntries;
        static readonly object zipLock = new object();
        static Dictionary<string, System.Drawing.Image> imageCache = new Dictionary<string, System.Drawing.Image>(StringComparer.OrdinalIgnoreCase);

        public static string Slugify(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string n = s.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char c in n)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (c >= 'A' && c <= 'Z') sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        static void EnsureZip()
        {
            if (zipEntries != null) return;
            zipEntries = new Dictionary<string, System.IO.Compression.ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                string resName = null;
                foreach (string name in asm.GetManifestResourceNames())
                    if (name.EndsWith("images.zip", StringComparison.OrdinalIgnoreCase)) { resName = name; break; }
                if (resName == null) return;
                Stream s = asm.GetManifestResourceStream(resName);
                zipArchive = new System.IO.Compression.ZipArchive(s, System.IO.Compression.ZipArchiveMode.Read);
                foreach (System.IO.Compression.ZipArchiveEntry entry in zipArchive.Entries)
                {
                    string key = Path.GetFileNameWithoutExtension(entry.FullName);
                    zipEntries[key] = entry;
                }
            }
            catch { zipEntries = new Dictionary<string, System.IO.Compression.ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase); }
        }

        static System.Drawing.Image ImageFromZip(string slug)
        {
            lock (zipLock)
            {
                EnsureZip();
                System.IO.Compression.ZipArchiveEntry entry;
                if (zipEntries == null || !zipEntries.TryGetValue(slug, out entry) || entry == null) return null;
                using (Stream es = entry.Open())
                using (System.Drawing.Image tmp = System.Drawing.Image.FromStream(es))
                    return new System.Drawing.Bitmap(tmp);
            }
        }

        public static System.Drawing.Image GetItemImage(string item)
        {
            string slug = Slugify(item);
            if (slug == "") return null;
            if (imageCache.ContainsKey(slug)) return imageCache[slug];
            System.Drawing.Image img = null;
            try
            {
                // 1) pasta images/ ao lado do exe (atualizável sem recompilar)
                string extPath = Path.Combine(ExeDir, "images", slug + ".jpg");
                if (File.Exists(extPath))
                {
                    using (System.Drawing.Image tmp = System.Drawing.Image.FromFile(extPath))
                        img = new System.Drawing.Bitmap(tmp);
                }
                else
                {
                    img = ImageFromZip(slug);
                }
            }
            catch { img = null; }
            imageCache[slug] = img;
            return img;
        }

        // ---------- imagens de mods/arcanes (mods.zip embarcado + pasta images-mods/) ----------
        static System.IO.Compression.ZipArchive modZipArchive;
        static Dictionary<string, System.IO.Compression.ZipArchiveEntry> modZipEntries;
        static readonly object modZipLock = new object();
        static Dictionary<string, System.Drawing.Image> modImageCache = new Dictionary<string, System.Drawing.Image>(StringComparer.OrdinalIgnoreCase);

        static void EnsureModZip()
        {
            if (modZipEntries != null) return;
            modZipEntries = new Dictionary<string, System.IO.Compression.ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                string resName = null;
                foreach (string name in asm.GetManifestResourceNames())
                    if (name.EndsWith("mods.zip", StringComparison.OrdinalIgnoreCase)) { resName = name; break; }
                if (resName == null) return;
                Stream s = asm.GetManifestResourceStream(resName);
                modZipArchive = new System.IO.Compression.ZipArchive(s, System.IO.Compression.ZipArchiveMode.Read);
                foreach (System.IO.Compression.ZipArchiveEntry entry in modZipArchive.Entries)
                {
                    string key = Path.GetFileNameWithoutExtension(entry.FullName);
                    modZipEntries[key] = entry;
                }
            }
            catch { modZipEntries = new Dictionary<string, System.IO.Compression.ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase); }
        }

        public static System.Drawing.Image GetModImage(string modName)
        {
            string slug = Slugify(modName);
            if (slug == "") return null;
            if (modImageCache.ContainsKey(slug)) return modImageCache[slug];
            System.Drawing.Image img = null;
            try
            {
                string extPath = Path.Combine(ExeDir, "images-mods", slug + ".jpg");
                if (File.Exists(extPath))
                {
                    using (System.Drawing.Image tmp = System.Drawing.Image.FromFile(extPath))
                        img = new System.Drawing.Bitmap(tmp);
                }
                else
                {
                    lock (modZipLock)
                    {
                        EnsureModZip();
                        System.IO.Compression.ZipArchiveEntry entry;
                        if (modZipEntries != null && modZipEntries.TryGetValue(slug, out entry) && entry != null)
                        {
                            using (Stream es = entry.Open())
                            using (System.Drawing.Image tmp = System.Drawing.Image.FromStream(es))
                                img = new System.Drawing.Bitmap(tmp);
                        }
                    }
                }
            }
            catch { img = null; }
            modImageCache[slug] = img;
            return img;
        }

        // ---------- código de compartilhamento de build (MIAU1....) ----------
        static List<string> ObjStrList(object v)
        {
            List<string> r = new List<string>();
            System.Collections.IEnumerable en = v as System.Collections.IEnumerable;
            if (en != null && !(v is string)) foreach (object o in en) if (o != null) r.Add(o.ToString());
            return r;
        }

        public static string EncodeBuildCode(BuildDef b)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["name"] = b.name; d["item"] = b.item; d["category"] = b.category; d["tier"] = b.tier;
            d["variant"] = b.variant; d["group"] = b.group; d["pairsWith"] = b.pairsWith;
            d["pairBuilds"] = b.pairBuilds; d["itemFarm"] = b.itemFarm; d["aura"] = b.aura; d["exilus"] = b.exilus;
            d["arcanes"] = b.arcanes; d["forma"] = b.forma; d["mods"] = b.mods; d["stats"] = b.stats;
            d["tags"] = b.tags; d["synergy"] = b.synergy; d["howToUse"] = b.howToUse;
            d["rivenPriority"] = b.rivenPriority; d["rivenNote"] = b.rivenNote; d["dps"] = b.dps; d["disposition"] = b.disposition;
            JavaScriptSerializer js = new JavaScriptSerializer();
            string json = js.Serialize(d);
            string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
            return "MIAU1." + b64.Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        public static BuildDef DecodeBuildCode(string code, out string error)
        {
            error = null;
            try
            {
                string t = (code ?? "").Trim();
                if (!t.StartsWith("MIAU1.")) { error = "Código inválido: deve começar com MIAU1."; return null; }
                string b64 = t.Substring(6).Replace('-', '+').Replace('_', '/');
                while (b64.Length % 4 != 0) b64 += "=";
                string json = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = 4 * 1024 * 1024;
                Dictionary<string, object> d = js.Deserialize<Dictionary<string, object>>(json);
                if (d == null) { error = "Código inválido (conteúdo vazio)."; return null; }
                Func<string, string> gs = delegate(string k) { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : null; };
                BuildDef b = new BuildDef();
                b.name = gs("name"); b.item = gs("item"); b.category = gs("category"); b.tier = gs("tier");
                b.variant = gs("variant"); b.group = gs("group"); b.pairsWith = gs("pairsWith");
                b.pairBuilds = ObjStrList(d.ContainsKey("pairBuilds") ? d["pairBuilds"] : null);
                b.itemFarm = gs("itemFarm"); b.aura = gs("aura"); b.exilus = gs("exilus");
                b.arcanes = ObjStrList(d.ContainsKey("arcanes") ? d["arcanes"] : null);
                object fv;
                b.forma = (d.TryGetValue("forma", out fv) && fv != null) ? Convert.ToInt32(fv) : 0;
                b.mods = ObjStrList(d.ContainsKey("mods") ? d["mods"] : null);
                b.stats = new List<int>();
                object sv;
                if (d.TryGetValue("stats", out sv) && sv is System.Collections.IEnumerable)
                    foreach (object o in (System.Collections.IEnumerable)sv) { try { b.stats.Add(Convert.ToInt32(o)); } catch { } }
                while (b.stats.Count < 4) b.stats.Add(50);
                if (b.stats.Count > 4) b.stats = b.stats.GetRange(0, 4);
                b.tags = ObjStrList(d.ContainsKey("tags") ? d["tags"] : null);
                b.synergy = gs("synergy"); b.howToUse = gs("howToUse");
                b.rivenPriority = ObjStrList(d.ContainsKey("rivenPriority") ? d["rivenPriority"] : null);
                b.rivenNote = gs("rivenNote"); b.dps = gs("dps");
                object dv;
                b.disposition = (d.TryGetValue("disposition", out dv) && dv != null) ? Convert.ToDouble(dv) : 0;
                if (string.IsNullOrWhiteSpace(b.item) || string.IsNullOrWhiteSpace(b.category)) { error = "Código inválido: faltam item/categoria."; return null; }
                if (b.category != "Warframe" && b.category != "Primary" && b.category != "Secondary" && b.category != "Melee") { error = "Categoria desconhecida no código."; return null; }
                if (string.IsNullOrWhiteSpace(b.tier)) b.tier = "B";
                if (string.IsNullOrWhiteSpace(b.name)) b.name = b.item + " (importada)";
                if (b.mods.Count > 8) b.mods = b.mods.GetRange(0, 8);
                return b;
            }
            catch (Exception ex)
            {
                error = "Não consegui ler o código: " + ex.Message;
                return null;
            }
        }

        public static string DownloadString(string url)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (WebClient wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers.Add("User-Agent", "MiauFrame/" + CurrentVersion);
                return wc.DownloadString(url);
            }
        }

        public static string DownloadFileToTemp(string url, string suffix)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            string tmp = Path.Combine(Path.GetTempPath(), "wbf_" + Guid.NewGuid().ToString("N") + suffix);
            using (WebClient wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "MiauFrame/" + CurrentVersion);
                wc.DownloadFile(url, tmp);
            }
            return tmp;
        }

        public static string Sha256OfFile(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder();
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static UpdateManifest ParseManifest(string json)
        {
            try { return Js().Deserialize<UpdateManifest>(json); } catch { return null; }
        }

        public static int CompareVersions(string a, string b)
        {
            int[] pa = ParseVer(a), pb = ParseVer(b);
            for (int i = 0; i < 3; i++)
            {
                if (pa[i] > pb[i]) return 1;
                if (pa[i] < pb[i]) return -1;
            }
            return 0;
        }

        static int[] ParseVer(string v)
        {
            int[] r = new int[] { 0, 0, 0 };
            if (string.IsNullOrEmpty(v)) return r;
            string[] parts = v.Trim().TrimStart('v', 'V').Split('.');
            for (int i = 0; i < Math.Min(3, parts.Length); i++)
            {
                int n;
                string digits = "";
                foreach (char c in parts[i]) { if (char.IsDigit(c)) digits += c; else break; }
                if (int.TryParse(digits, out n)) r[i] = n;
            }
            return r;
        }

        // Aplica o exe novo: um .bat espera o app fechar, troca o exe e reabre.
        public static void ApplyExeUpdate(string newExePath)
        {
            string exe = Assembly.GetExecutingAssembly().Location;
            string bat = Path.Combine(Path.GetTempPath(), "wbf_update_" + Guid.NewGuid().ToString("N") + ".bat");
            string script =
                "@echo off\r\n" +
                "timeout /t 2 /nobreak >nul\r\n" +
                "copy /Y \"" + newExePath + "\" \"" + exe + "\" >nul\r\n" +
                "start \"\" \"" + exe + "\"\r\n" +
                "del \"%~f0\"\r\n";
            File.WriteAllText(bat, script, Encoding.Default);
            System.Diagnostics.Process.Start(bat);
        }
    }
}
