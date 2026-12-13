using System;
using System.Collections.Generic;

namespace WarframeBuildForge
{
    public class ModDef
    {
        public string id { get; set; }
        public string name { get; set; }
        public string polarity { get; set; }
        public int drain { get; set; }
        public string category { get; set; }
        public string effect { get; set; }
        public string farm { get; set; }
        public bool IsExilus { get { return category != null && category.IndexOf("Exilus", StringComparison.OrdinalIgnoreCase) >= 0; } }
        public bool IsAura { get { return category != null && category.IndexOf("Aura", StringComparison.OrdinalIgnoreCase) >= 0; } }
        public override string ToString() { return name; }
    }

    public class ArcaneDef
    {
        public string id { get; set; }
        public string name { get; set; }
        public string effect { get; set; }
        public string farm { get; set; }
        public override string ToString() { return name; }
    }

    public class BuildDef
    {
        public string id { get; set; }
        public string name { get; set; }
        public string item { get; set; }
        public string category { get; set; }
        public string tier { get; set; }
        public string variant { get; set; }
        public string group { get; set; }
        public string pairsWith { get; set; }
        public List<string> pairBuilds { get; set; }
        public string itemFarm { get; set; }
        public string aura { get; set; }
        public string exilus { get; set; }
        public List<string> arcanes { get; set; }
        public int forma { get; set; }
        public List<string> mods { get; set; }
        public List<int> stats { get; set; }
        public List<string> tags { get; set; }
        public string synergy { get; set; }
        public string howToUse { get; set; }
        public List<string> rivenPriority { get; set; }
        public string rivenNote { get; set; }
        public string dps { get; set; }
        public double disposition { get; set; }

        // runtime (não vem do JSON da comunidade)
        [NonSerialized]
        public bool IsMine;
        [NonSerialized]
        public bool IsFavorite;
    }

    public class BuildDatabase
    {
        public string version { get; set; }
        public int dbVersion { get; set; }
        public string updatedAt { get; set; }
        public string gameNote { get; set; }
        public List<ModDef> mods { get; set; }
        public List<ArcaneDef> arcanes { get; set; }
        public List<BuildDef> builds { get; set; }
    }

    public class UserData
    {
        public List<string> favorites { get; set; }
        public List<string> farmChecked { get; set; }
        public List<BuildDef> myBuilds { get; set; }
        public string updateUrl { get; set; }
        public string dataUrl { get; set; }
        public bool listView { get; set; }
        public string tierFilter { get; set; }
        public bool steelOn { get; set; }
        public int sortMode { get; set; }
        public int windowW { get; set; }
        public int windowH { get; set; }
        public bool windowMaximized { get; set; }
        public UserData()
        {
            favorites = new List<string>();
            farmChecked = new List<string>();
            myBuilds = new List<BuildDef>();
            updateUrl = "";
            dataUrl = "";
            listView = false;
            tierFilter = "";
            steelOn = false;
            sortMode = 0;
            windowW = 0;
            windowH = 0;
            windowMaximized = false;
        }
    }

    public class UpdateManifest
    {
        public string version { get; set; }
        public string downloadUrl { get; set; }
        public string sha256 { get; set; }
        public string notes { get; set; }
        public string dataUrl { get; set; }
    }
}
