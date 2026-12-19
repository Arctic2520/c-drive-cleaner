using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace CDriveCleaner
{
    internal static class Fmt
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Bytes(long bytes)
        {
            if (bytes < 0) { return "-" + Bytes(Math.Abs(bytes)); }
            double v = (double)bytes;
            if (v >= 1099511627776.0) { return (v / 1099511627776.0).ToString("N2", Inv) + " TB"; }
            if (v >= 1073741824.0) { return (v / 1073741824.0).ToString("N2", Inv) + " GB"; }
            if (v >= 1048576.0) { return (v / 1048576.0).ToString("N1", Inv) + " MB"; }
            if (v >= 1024.0) { return (v / 1024.0).ToString("N0", Inv) + " KB"; }
            return v.ToString("N0", Inv) + " B";
        }

        public static string SignedBytes(long? bytes)
        {
            if (!bytes.HasValue) { return "—"; }
            if (bytes.Value > 0) { return "+" + Bytes(bytes.Value); }
            return Bytes(bytes.Value);
        }

        public static string Gb(long bytes)
        {
            return (bytes / 1073741824.0).ToString("N2", Inv);
        }

        public static string Count(long n)
        {
            return n.ToString("N0", Inv);
        }
    }

    internal static class Palette
    {
        public static readonly SolidColorBrush SafeForeground = Make("#64E7DB");
        public static readonly SolidColorBrush SafeBackground = Make("#123838");
        public static readonly SolidColorBrush CautionForeground = Make("#FFD489");
        public static readonly SolidColorBrush CautionBackground = Make("#3B2B16");
        public static readonly SolidColorBrush DirectoryBar = Make("#39D5EE");
        public static readonly SolidColorBrush FileBar = Make("#7F9CFF");
        public static readonly SolidColorBrush Teal = Make("#45D8C9");
        public static readonly SolidColorBrush Amber = Make("#F4B85C");
        public static readonly SolidColorBrush Warm = Make("#FF8C75");
        public static readonly SolidColorBrush Muted = Make("#6E85A0");

        public static SolidColorBrush Make(string hex)
        {
            Color color = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public static LinearGradientBrush Gradient(string startHex, string endHex)
        {
            LinearGradientBrush brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(1, 1);
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(startHex), 0));
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(endHex), 1));
            brush.Freeze();
            return brush;
        }
    }

    internal static class Json
    {
        public static Dictionary<string, object> ReadObject(string path)
        {
            System.Web.Script.Serialization.JavaScriptSerializer serializer =
                new System.Web.Script.Serialization.JavaScriptSerializer();
            serializer.MaxJsonLength = Int32.MaxValue;
            string raw = System.IO.File.ReadAllText(path, System.Text.Encoding.UTF8);
            return serializer.DeserializeObject(raw) as Dictionary<string, object>;
        }

        public static object Get(Dictionary<string, object> d, string key)
        {
            if (d == null) { return null; }
            object value;
            return d.TryGetValue(key, out value) ? value : null;
        }

        public static Dictionary<string, object> Obj(Dictionary<string, object> d, string key)
        {
            return Get(d, key) as Dictionary<string, object>;
        }

        public static string Str(Dictionary<string, object> d, string key)
        {
            object v = Get(d, key);
            return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static long Long(Dictionary<string, object> d, string key)
        {
            object v = Get(d, key);
            if (v == null) { return 0; }
            return Convert.ToInt64(v, CultureInfo.InvariantCulture);
        }

        public static int Int(Dictionary<string, object> d, string key)
        {
            object v = Get(d, key);
            if (v == null) { return 0; }
            return Convert.ToInt32(v, CultureInfo.InvariantCulture);
        }

        public static double Double(Dictionary<string, object> d, string key)
        {
            object v = Get(d, key);
            if (v == null) { return 0; }
            return Convert.ToDouble(v, CultureInfo.InvariantCulture);
        }

        public static bool Bool(Dictionary<string, object> d, string key)
        {
            object v = Get(d, key);
            if (v == null) { return false; }
            if (v is bool) { return (bool)v; }
            return Convert.ToBoolean(v, CultureInfo.InvariantCulture);
        }

        public static List<object> Arr(object v)
        {
            List<object> list = new List<object>();
            IEnumerable en = v as IEnumerable;
            if (en == null || v is string) { return list; }
            foreach (object o in en) { list.Add(o); }
            return list;
        }

        public static List<string> Strings(Dictionary<string, object> d, string key)
        {
            List<string> result = new List<string>();
            foreach (object o in Arr(Get(d, key))) { result.Add(o == null ? "" : Convert.ToString(o, CultureInfo.InvariantCulture)); }
            return result;
        }
    }

    internal sealed class VolumeInfo
    {
        public string Name = "";
        public string DriveFormat = "";
        public long TotalBytes;
        public long FreeBytes;
        public long UsedBytes;
    }

    internal sealed class CandidateInfo
    {
        public string Id = "";
        public string Title = "";
        public string Tier = "";
        public string Category = "";
        public string Description = "";
        public string Tradeoff = "";
        public bool RequiresAdmin;
        public bool IsAdministrator;
        public long EligibleBytes;
        public long EligibleFiles;
        public long TotalBytes;
        public long TotalFiles;
        public int AccessErrors;
        public int ReparseSkipped;
        public bool ReadComplete;
        public List<string> Roots = new List<string>();
        public List<string> ProcessesRunning = new List<string>();
    }

    internal sealed class ManualFinding
    {
        public string Id = "";
        public string Title = "";
        public long? Bytes;
        public string Hint = "";
    }

    internal sealed class InventoryDir
    {
        public string Name = "";
        public string Path = "";
        public long Bytes;
        public long Files;
        public int AccessErrors;
    }

    internal sealed class TopFile
    {
        public string Path = "";
        public long Bytes;
    }

    internal sealed class InventoryInfo
    {
        public double ElapsedSeconds;
        public int AccessErrors;
        public int ReparseSkipped;
        public long LargeFileThresholdMB;
        public List<InventoryDir> Directories = new List<InventoryDir>();
        public List<TopFile> TopFiles = new List<TopFile>();
    }

    internal sealed class ScanInfo
    {
        public string ScanId = "";
        public string CreatedAt = "";
        public bool IsAdministrator;
        public int MinimumAgeDays = 7;
        public VolumeInfo Volume = new VolumeInfo();
        public List<CandidateInfo> Candidates = new List<CandidateInfo>();
        public List<ManualFinding> ManualFindings = new List<ManualFinding>();
        public InventoryInfo Inventory;
        public string JsonPath = "";
        public string ReportPath = "";

        public static ScanInfo Load(string jsonPath, string reportPath)
        {
            ScanInfo info = new ScanInfo();
            info.JsonPath = jsonPath;
            info.ReportPath = reportPath;
            Dictionary<string, object> d = Json.ReadObject(jsonPath);
            info.ScanId = Json.Str(d, "ScanId");
            info.CreatedAt = Json.Str(d, "CreatedAt");
            info.IsAdministrator = Json.Bool(d, "IsAdministrator");
            info.MinimumAgeDays = Json.Int(d, "MinimumAgeDays");

            Dictionary<string, object> v = Json.Obj(d, "Volume");
            if (v != null)
            {
                info.Volume.Name = Json.Str(v, "Name");
                info.Volume.DriveFormat = Json.Str(v, "DriveFormat");
                info.Volume.TotalBytes = Json.Long(v, "TotalBytes");
                info.Volume.FreeBytes = Json.Long(v, "FreeBytes");
                info.Volume.UsedBytes = Json.Long(v, "UsedBytes");
            }

            foreach (object o in Json.Arr(Json.Get(d, "Candidates")))
            {
                Dictionary<string, object> c = o as Dictionary<string, object>;
                if (c == null) { continue; }
                CandidateInfo ci = new CandidateInfo();
                ci.Id = Json.Str(c, "Id");
                ci.Title = Json.Str(c, "Title");
                ci.Tier = Json.Str(c, "Tier");
                ci.Category = Json.Str(c, "Category");
                ci.Description = Json.Str(c, "Description");
                ci.Tradeoff = Json.Str(c, "Tradeoff");
                ci.RequiresAdmin = Json.Bool(c, "RequiresAdmin");
                ci.IsAdministrator = Json.Bool(c, "IsAdministrator");
                ci.EligibleBytes = Json.Long(c, "EligibleBytes");
                ci.EligibleFiles = Json.Long(c, "EligibleFiles");
                ci.TotalBytes = Json.Long(c, "TotalBytes");
                ci.TotalFiles = Json.Long(c, "TotalFiles");
                ci.AccessErrors = Json.Int(c, "AccessErrors");
                ci.ReparseSkipped = Json.Int(c, "ReparseSkipped");
                ci.ReadComplete = Json.Bool(c, "ReadComplete");
                ci.Roots = Json.Strings(c, "Roots");
                ci.ProcessesRunning = Json.Strings(c, "ProcessesRunning");
                info.Candidates.Add(ci);
            }

            foreach (object o in Json.Arr(Json.Get(d, "ManualFindings")))
            {
                Dictionary<string, object> m = o as Dictionary<string, object>;
                if (m == null) { continue; }
                ManualFinding mf = new ManualFinding();
                mf.Id = Json.Str(m, "Id");
                mf.Title = Json.Str(m, "Title");
                object b = Json.Get(m, "Bytes");
                if (b != null) { mf.Bytes = Convert.ToInt64(b, CultureInfo.InvariantCulture); }
                mf.Hint = Json.Str(m, "Hint");
                info.ManualFindings.Add(mf);
            }

            Dictionary<string, object> inv = Json.Obj(d, "Inventory");
            if (inv != null)
            {
                InventoryInfo ii = new InventoryInfo();
                ii.ElapsedSeconds = Json.Double(inv, "ElapsedSeconds");
                ii.AccessErrors = Json.Int(inv, "AccessErrors");
                ii.ReparseSkipped = Json.Int(inv, "ReparseSkipped");
                ii.LargeFileThresholdMB = Json.Long(inv, "LargeFileThresholdMB");
                foreach (object o in Json.Arr(Json.Get(inv, "Directories")))
                {
                    Dictionary<string, object> x = o as Dictionary<string, object>;
                    if (x == null) { continue; }
                    InventoryDir row = new InventoryDir();
                    row.Name = Json.Str(x, "Name");
                    row.Path = Json.Str(x, "Path");
                    row.Bytes = Json.Long(x, "Bytes");
                    row.Files = Json.Long(x, "Files");
                    row.AccessErrors = Json.Int(x, "AccessErrors");
                    ii.Directories.Add(row);
                }
                foreach (object o in Json.Arr(Json.Get(inv, "TopFiles")))
                {
                    Dictionary<string, object> x = o as Dictionary<string, object>;
                    if (x == null) { continue; }
                    TopFile tf = new TopFile();
                    tf.Path = Json.Str(x, "Path");
                    tf.Bytes = Json.Long(x, "Bytes");
                    ii.TopFiles.Add(tf);
                }
                info.Inventory = ii;
            }
            return info;
        }
    }

    internal sealed class CleanupSummaryInfo
    {
        public string Mode = "";
        public int ItemCount;
        public int CleanedOrPartialItems;
        public int PreviewItems;
        public int SkippedItems;
        public long TotalDeletedFiles;
        public long TotalDeletedBytes;
        public long TotalFailedFiles;
        public long TotalFailedBytes;
        public long? FreeBytesBefore;
        public long? FreeBytesAfter;
        public long? FreeBytesDelta;
    }

    internal sealed class CleanupItemInfo
    {
        public string Id = "";
        public string Title = "";
        public string Tier = "";
        public string Status = "";
        public long EligibleFiles;
        public long EligibleBytes;
        public long DeletedFiles;
        public long DeletedBytes;
        public long FailedFiles;
        public long FailedBytes;
        public int EnumerationErrors;
    }

    internal sealed class CleanupResultInfo
    {
        public string Mode = "";
        public string PlanPath = "";
        public string ScanId = "";
        public CleanupSummaryInfo Summary = new CleanupSummaryInfo();
        public List<CleanupItemInfo> Items = new List<CleanupItemInfo>();

        private static long? NullableLong(Dictionary<string, object> d, string key)
        {
            object v = Json.Get(d, key);
            if (v == null) { return null; }
            return Convert.ToInt64(v, CultureInfo.InvariantCulture);
        }

        public static CleanupResultInfo Load(string jsonPath)
        {
            CleanupResultInfo r = new CleanupResultInfo();
            Dictionary<string, object> d = Json.ReadObject(jsonPath);
            r.Mode = Json.Str(d, "Mode");
            r.PlanPath = Json.Str(d, "PlanPath");
            r.ScanId = Json.Str(d, "ScanId");
            Dictionary<string, object> s = Json.Obj(d, "Summary");
            if (s != null)
            {
                r.Summary.Mode = Json.Str(s, "Mode");
                r.Summary.ItemCount = Json.Int(s, "ItemCount");
                r.Summary.CleanedOrPartialItems = Json.Int(s, "CleanedOrPartialItems");
                r.Summary.PreviewItems = Json.Int(s, "PreviewItems");
                r.Summary.SkippedItems = Json.Int(s, "SkippedItems");
                r.Summary.TotalDeletedFiles = Json.Long(s, "TotalDeletedFiles");
                r.Summary.TotalDeletedBytes = Json.Long(s, "TotalDeletedBytes");
                r.Summary.TotalFailedFiles = Json.Long(s, "TotalFailedFiles");
                r.Summary.TotalFailedBytes = Json.Long(s, "TotalFailedBytes");
                r.Summary.FreeBytesBefore = NullableLong(s, "FreeBytesBefore");
                r.Summary.FreeBytesAfter = NullableLong(s, "FreeBytesAfter");
                r.Summary.FreeBytesDelta = NullableLong(s, "FreeBytesDelta");
            }
            foreach (object o in Json.Arr(Json.Get(d, "Items")))
            {
                Dictionary<string, object> x = o as Dictionary<string, object>;
                if (x == null) { continue; }
                CleanupItemInfo ci = new CleanupItemInfo();
                ci.Id = Json.Str(x, "Id");
                ci.Title = Json.Str(x, "Title");
                ci.Tier = Json.Str(x, "Tier");
                ci.Status = Json.Str(x, "Status");
                ci.EligibleFiles = Json.Long(x, "EligibleFiles");
                ci.EligibleBytes = Json.Long(x, "EligibleBytes");
                ci.DeletedFiles = Json.Long(x, "DeletedFiles");
                ci.DeletedBytes = Json.Long(x, "DeletedBytes");
                ci.FailedFiles = Json.Long(x, "FailedFiles");
                ci.FailedBytes = Json.Long(x, "FailedBytes");
                ci.EnumerationErrors = Json.Int(x, "EnumerationErrors");
                r.Items.Add(ci);
            }
            return r;
        }
    }

    internal sealed class CandidateVm : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        public readonly CandidateInfo Info;
        private bool _isSelected;

        public CandidateVm(CandidateInfo info)
        {
            Info = info;
            bool needsAdmin = info.RequiresAdmin && !info.IsAdministrator;
            bool running = info.ProcessesRunning != null && info.ProcessesRunning.Count > 0;
            Selectable = info.EligibleBytes > 0 && !needsAdmin && !running;
            if (needsAdmin) { FlagText = Localization.T("需管理员 · 将跳过"); }
            else if (running) { FlagText = Localization.F("{0} 正在运行 · 将跳过", FriendlyRunning(info.ProcessesRunning)); }
            else { FlagText = ""; }
        }

        private static string FriendlyRunning(List<string> names)
        {
            List<string> parts = new List<string>();
            foreach (string name in names)
            {
                if (String.Equals(name, "msedge", StringComparison.OrdinalIgnoreCase)) { parts.Add("Edge"); }
                else if (String.Equals(name, "chrome", StringComparison.OrdinalIgnoreCase)) { parts.Add("Chrome"); }
                else if (String.Equals(name, "firefox", StringComparison.OrdinalIgnoreCase)) { parts.Add("Firefox"); }
                else { parts.Add(name); }
            }
            return String.Join(" / ", parts.ToArray());
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected == value) { return; }
                _isSelected = value;
                PropertyChangedEventHandler h = PropertyChanged;
                if (h != null) { h(this, new PropertyChangedEventArgs("IsSelected")); }
            }
        }
        public bool Selectable { get; private set; }
        public string Id { get { return Info.Id; } }
        public string Title { get { return Localization.TargetTitle(Info); } }
        public string Description { get { return Localization.TargetDescription(Info); } }
        public string Tradeoff { get { return Localization.TargetTradeoff(Info); } }
        public string Tier { get { return Info.Tier; } }
        public string TierLabel { get { return Localization.T(Info.Tier == "caution" ? "谨慎" : "安全"); } }
        public SolidColorBrush TierBackground { get { return Info.Tier == "caution" ? Palette.CautionBackground : Palette.SafeBackground; } }
        public SolidColorBrush TierForeground { get { return Info.Tier == "caution" ? Palette.CautionForeground : Palette.SafeForeground; } }
        public string EligibleText { get { return Fmt.Bytes(Info.EligibleBytes); } }
        public string DetailAmountText { get { return Localization.F("{0} 个文件 · 共 {1}", Fmt.Count(Info.EligibleFiles), Fmt.Bytes(Info.TotalBytes)); } }
        public string FlagText { get; private set; }
        public Visibility FlagVisibility { get { return String.IsNullOrEmpty(FlagText) ? Visibility.Collapsed : Visibility.Visible; } }
        public string TooltipText
        {
            get
            {
                return Title + "  (" + Info.Id + ")\n" + Description + "\n" + Tradeoff +
                       "\n" + Localization.F("符合条件：{0} · {1} 个文件\n目录总占用：{2} · 共 {3} 个文件",
                           Fmt.Bytes(Info.EligibleBytes), Fmt.Count(Info.EligibleFiles),
                           Fmt.Bytes(Info.TotalBytes), Fmt.Count(Info.TotalFiles));
            }
        }
    }

    internal sealed class UsageRowVm
    {
        public string Name { get; set; }
        public string FullPath { get; set; }
        public string SizeText { get; set; }
        public double Percent { get; set; }
        public SolidColorBrush BarBrush { get; set; }
    }
}
