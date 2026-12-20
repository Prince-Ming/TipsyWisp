// TipsyWisp - Desktop companion & real-time AI quota spirit for Pukey Goddess Shot Trick pet.
// Features:
// - Bubbling, sloshing in-game pink shot glass orbiting Femme Soule (GPT 5h liquid + weekly coaster bar)
// - Animated 2/3-full bubbling shot glass system tray icon & matching multi-res .ico
// - Toggleable 1:1 in-game 3-eyed goat-skull wooden scoreboard (bottom-left) OR frameless serif inline text following glass (3s)
// - Persistent user preferences (orbit style, cozy closer radius, size, popup toggle)
// - GPT auto-polling every minute; Gemini usage check (pauses auto-poll on failure, silent manual refresh)
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Obj = System.Collections.Generic.Dictionary<string, object>;

static class Native {
  [DllImport("user32")] public static extern bool DestroyIcon(IntPtr hIcon);
  public delegate void LocationHandler(IntPtr hook, uint evt, IntPtr hwnd, int obj, int child, uint tid, uint timestamp);
  [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, LocationHandler cb, uint pid, uint tid, uint flags);
  [DllImport("user32")] public static extern bool UnhookWinEvent(IntPtr hook);
  public delegate bool Visitor(IntPtr h, IntPtr p);
  [StructLayout(LayoutKind.Sequential)] public struct R { public int l, t, r, b; }
  [DllImport("user32")] public static extern bool EnumWindows(Visitor f, IntPtr p);
  [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
  [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
  [DllImport("user32")] public static extern uint GetDpiForWindow(IntPtr h);
  [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr z, int x, int y, int w, int h1, uint f);
  [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int n);
  [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
  [DllImport("user32")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
  [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr g);
  [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
  [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
  [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref Point pt, ref Size s, IntPtr src, ref Point zero, int key, ref int blend, int flags);

  public static bool Pet(IntPtr h) {
    return h != IntPtr.Zero && IsWindowVisible(h) && !IsIconic(h) && IsPetHandle(h);
  }
  public static bool IsPetHandle(IntPtr h) {
    var s = new StringBuilder(256); GetClassName(h, s, 256);
    if (!s.ToString().StartsWith("HwndWrapper[pukeygoddess-pet;", StringComparison.OrdinalIgnoreCase)) return false;
    GetWindowText(h, s, 256); return s.ToString() == "pukeygoddess-pet";
  }
  public static IntPtr Find() {
    IntPtr result = IntPtr.Zero;
    EnumWindows(delegate(IntPtr h, IntPtr p) { if (!Pet(h)) return true; result = h; return false; }, IntPtr.Zero);
    return result;
  }
  public static bool IsAbove(IntPtr upper, IntPtr lower) {
    if (upper == IntPtr.Zero || lower == IntPtr.Zero) return true;
    IntPtr cur = GetWindow(lower, 3);
    int steps = 0;
    while (cur != IntPtr.Zero && steps < 40) {
      if (cur == upper) return true;
      cur = GetWindow(cur, 3);
      steps++;
    }
    return false;
  }
}

class Layer : Form {
  public bool displayed;
  Point last;
  public Layer() {
    FormBorderStyle = FormBorderStyle.None;
    ShowInTaskbar = false;
    StartPosition = FormStartPosition.Manual;
    AutoScaleMode = AutoScaleMode.None;
  }
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams {
    get { var cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x80 | 0x20 | 0x08000000 | 8; return cp; }
  }
  public void Off() { if (displayed) { Native.ShowWindow(Handle, 0); displayed = false; } }
  public void Put(Point p, Bitmap b, bool forceTop) {
    if (b != null) {
      IntPtr screen = Native.GetDC(IntPtr.Zero), mem = Native.CreateCompatibleDC(screen), bmp = b.GetHbitmap(Color.FromArgb(0)), old = Native.SelectObject(mem, bmp);
      try {
        Point zero = Point.Empty; Size size = b.Size; int blend = 0x01ff0000;
        if (!Native.UpdateLayeredWindow(Handle, screen, ref p, ref size, mem, ref zero, 0, ref blend, 2))
          throw new System.ComponentModel.Win32Exception();
      } finally {
        Native.SelectObject(mem, old); Native.DeleteObject(bmp); Native.DeleteDC(mem); Native.ReleaseDC(IntPtr.Zero, screen);
      }
      if (!displayed || forceTop)
        Native.SetWindowPos(Handle, new IntPtr(-1), p.X, p.Y, 0, 0, 0x51);
    } else {
      if (!displayed || forceTop)
        Native.SetWindowPos(Handle, new IntPtr(-1), p.X, p.Y, 0, 0, 0x51);
      else if (p != last)
        Native.SetWindowPos(Handle, IntPtr.Zero, p.X, p.Y, 0, 0, 0x215);
    }
    displayed = true; last = p;
  }
}

// Persistent user preferences saved automatically across restarts
class UserPrefs {
  public bool circleMode = true;
  public double gap = 0.055;     // Cozy default: 0.01 (贴近) / 0.055 (默认) / 0.12 (稍远)
  public bool large = false;
  public bool showPopup = true;  // true: bottom-left scoreboard; false: 3s inline serif text beside glass

  static readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TipsyWisp", "prefs.json");

  public static UserPrefs Load() {
    var p = new UserPrefs();
    try {
      if (!File.Exists(path)) return p;
      var js = new JavaScriptSerializer();
      var d = js.DeserializeObject(File.ReadAllText(path, new UTF8Encoding(false))) as Obj;
      if (d == null) return p;
      object o;
      if (d.TryGetValue("circleMode", out o) && o is bool) p.circleMode = (bool)o;
      if (d.TryGetValue("large", out o) && o is bool) p.large = (bool)o;
      if (d.TryGetValue("showPopup", out o) && o is bool) p.showPopup = (bool)o;
      if (d.TryGetValue("gap", out o)) {
        double g = Convert.ToDouble(o);
        if (!Double.IsNaN(g) && g >= 0.0 && g <= 0.35) p.gap = g;
      }
    } catch { }
    return p;
  }

  public void Save() {
    try {
      Directory.CreateDirectory(Path.GetDirectoryName(path));
      var d = new Obj {
        { "circleMode", circleMode },
        { "gap", gap },
        { "large", large },
        { "showPopup", showPopup }
      };
      var js = new JavaScriptSerializer();
      File.WriteAllText(path, js.Serialize(d), new UTF8Encoding(false));
    } catch { }
  }
}

class WindowLimit {
  public double left;
  public long reset;
  public bool idle;
  public bool Valid { get { return idle || reset <= 0 || reset > DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }
  public string Detail() {
    if (idle) return "满额待用";
    if (!Valid) return "等待刷新";
    return reset > 0 ? DateTimeOffset.FromUnixTimeSeconds(reset).ToOffset(TimeSpan.FromHours(8)).ToString("MM/dd HH:mm") : "—";
  }
}

class Usage {
  public WindowLimit five, week;
  public DateTime checkedAt;
  public string error;
  public string note;
  public static object Field(Obj d, string key) {
    if (d == null) return null;
    object o;
    if (d.TryGetValue(key, out o)) return o;
    foreach (var kv in d) {
      if (String.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) return kv.Value;
    }
    return null;
  }
  public static object AnyField(Obj d, params string[] keys) {
    foreach (string k in keys) {
      object o = Field(d, k);
      if (o != null) return o;
    }
    return null;
  }
  public static Usage Fail(string msg) { return new Usage { error = msg }; }
}

static class CodexQuota {
  public static Usage Parse(Obj result) {
    Obj all = Usage.Field(result, "rateLimitsByLimitId") as Obj;
    Obj data = Usage.Field(all, "codex") as Obj ?? Usage.Field(result, "rateLimits") as Obj;
    if (data == null || ((Usage.Field(data, "limitId") as string) ?? "codex") != "codex") throw new Exception();
    var u = new Usage { checkedAt = DateTime.UtcNow.AddHours(8) };
    foreach (string key in new[] { "primary", "secondary" }) {
      Obj v = Usage.Field(data, key) as Obj;
      if (Usage.Field(v, "usedPercent") == null) continue;
      double used = Convert.ToDouble(v["usedPercent"]);
      if (Double.IsNaN(used) || Double.IsInfinity(used)) continue;
      var l = new WindowLimit {
        left = Math.Max(0, Math.Min(100, 100 - used)),
        reset = Convert.ToInt64(Usage.Field(v, "resetsAt"))
      };
      int min = Convert.ToInt32(Usage.Field(v, "windowDurationMins"));
      if (min == 300) u.five = l;
      if (min == 10080) u.week = l;
    }
    if (u.five == null && u.week == null) throw new Exception();
    return u;
  }
  public static string Locate() {
    using (var root = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")) {
      if (root == null) return null;
      string best = null; Version latest = new Version(0, 0);
      foreach (string n in root.GetSubKeyNames()) {
        if (!n.StartsWith("OpenAI.Codex_") || !n.EndsWith("__2p2nqsd0c76g0")) continue;
        Version v; if (!Version.TryParse(n.Split('_')[1], out v) || v < latest) continue;
        using (var k = root.OpenSubKey(n)) {
          string path = k == null ? null : k.GetValue("PackageRootFolder") as string;
          if (path == null) continue;
          var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps", n);
          if (!String.Equals(folder, path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
          string exe = Path.Combine(folder, @"app\resources\codex.exe");
          if (File.Exists(exe)) { best = exe; latest = v; }
        }
      }
      return best;
    }
  }
  public static Usage Fetch() {
    try {
      string path = Locate(); if (path == null) return Usage.Fail("未找到 ChatGPT 内置 Codex");
      var si = new ProcessStartInfo(path, "app-server") {
        UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
        RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
        WorkingDirectory = Path.GetDirectoryName(path)
      };
      using (var p = new Process { StartInfo = si }) {
        p.ErrorDataReceived += delegate { };
        p.Start(); p.BeginErrorReadLine();
        using (var timeout = new System.Threading.Timer(delegate { try { if (!p.HasExited) p.Kill(); } catch { } }, null, 22000, Timeout.Infinite)) {
          try {
            var js = new JavaScriptSerializer();
            p.StandardInput.AutoFlush = true;
            p.StandardInput.WriteLine(@"{""method"":""initialize"",""id"":1,""params"":{""clientInfo"":{""name"":""tipsywisp"",""title"":""TipsyWisp"",""version"":""1.0""}}}");
            string line;
            while ((line = p.StandardOutput.ReadLine()) != null) {
              if (line.IndexOf("\"id\"") < 0) continue;
              var reply = js.DeserializeObject(line) as Obj;
              if (reply == null || reply.ContainsKey("method")) continue;
              string id = Convert.ToString(Usage.Field(reply, "id"));
              if (reply.ContainsKey("error")) {
                string msg = Convert.ToString(Usage.Field(reply["error"] as Obj, "message")).ToLowerInvariant();
                return Usage.Fail(msg.Contains("auth") || msg.Contains("login") ? "请确认 Codex 已登录" : "额度查询失败");
              }
              if (id == "1") {
                p.StandardInput.WriteLine(@"{""method"":""initialized"",""params"":{}}");
                p.StandardInput.WriteLine(@"{""method"":""account/rateLimits/read"",""params"":{},""id"":2}");
              } else if (id == "2") { return Parse(reply["result"] as Obj); }
            }
            return Usage.Fail("未连上 Codex 服务");
          } finally {
            try { p.StandardInput.Close(); if (!p.WaitForExit(1600)) p.Kill(); } catch { }
          }
        }
      }
    } catch { return Usage.Fail("暂无法读取 GPT"); }
  }
}

static class GeminiQuota {
  static readonly string proxyFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RoseTogether", "proxy.txt");

  public static string LoadProxy() {
    try { if (File.Exists(proxyFile)) return File.ReadAllText(proxyFile, new UTF8Encoding(false)).Trim(); } catch { }
    return "";
  }
  public static void SaveProxy(string proxy) {
    Directory.CreateDirectory(Path.GetDirectoryName(proxyFile));
    File.WriteAllText(proxyFile, (proxy ?? "").Trim(), new UTF8Encoding(false));
  }

  static IEnumerable<string> SearchDirs() {
    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var dirs = new List<string>();
    Action<string> add = delegate(string d) {
      if (String.IsNullOrWhiteSpace(d)) return;
      string clean = Environment.ExpandEnvironmentVariables(d.Trim().Trim('"'));
      if (clean.Length > 0 && seen.Add(clean)) dirs.Add(clean);
    };
    string envPath = Environment.GetEnvironmentVariable("PATH") ?? "";
    foreach (string part in envPath.Split(';')) add(part);
    try {
      string userPath = Registry.GetValue(@"HKEY_CURRENT_USER\Environment", "Path", null) as string;
      if (userPath != null) foreach (string part in userPath.Split(';')) add(part);
    } catch { }
    string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    add(Path.Combine(local, @"agy\bin"));
    add(Path.Combine(profile, @".local\bin"));
    add(Path.Combine(profile, @".antigravity\bin"));
    add(Path.Combine(local, @"Programs\antigravity-cli"));
    add(Path.Combine(roaming, @"Antigravity\bin"));
    return dirs;
  }

  public static string Locate() {
    foreach (string dir in SearchDirs()) {
      foreach (string name in new[] { "agy.exe", "agy.cmd", "agy.bat" }) {
        try {
          string full = Path.Combine(dir, name);
          if (File.Exists(full)) return full;
        } catch { }
      }
    }
    return null;
  }

  static bool TryParseReset(object raw, out long unix, out bool isIdle) {
    unix = 0; isIdle = false;
    if (raw == null) { isIdle = true; return true; }
    if (raw is int || raw is long || raw is double || raw is decimal) {
      long v = Convert.ToInt64(raw);
      if (v <= 86400) { isIdle = true; return true; }
      if (v > 100000000000L) v /= 1000L;
      unix = v; return true;
    }
    string s = Convert.ToString(raw).Trim();
    if (s.Length == 0 || s == "0" || String.Equals(s, "null", StringComparison.OrdinalIgnoreCase)) { isIdle = true; return true; }
    DateTimeOffset dto;
    if (DateTimeOffset.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out dto)) {
      if (dto.Year <= 1971) { isIdle = true; return true; }
      unix = dto.ToUnixTimeSeconds();
      return true;
    }
    return false;
  }

  static bool TryReadRemainingPercent(Obj bucket, out double pct) {
    pct = 0;
    object disabledObj = Usage.AnyField(bucket, "disabled", "isDisabled", "is_disabled");
    bool disabled = disabledObj is bool && (bool)disabledObj;

    object frac = Usage.AnyField(bucket, "remainingFraction", "remaining_fraction");
    if (frac != null) {
      double f = Convert.ToDouble(frac);
      if (!Double.IsNaN(f) && !Double.IsInfinity(f)) {
        pct = f <= 1.0001 ? f * 100.0 : f;
        pct = Math.Max(0, Math.Min(100, pct));
        if (disabled && pct > 0) pct = 0;
        return true;
      }
    }
    object rem = Usage.AnyField(bucket, "remainingPercent", "remaining_percent", "remaining");
    if (rem != null) {
      double r = Convert.ToDouble(rem);
      if (!Double.IsNaN(r) && !Double.IsInfinity(r)) {
        pct = r <= 1.0001 && r > 0 && Usage.Field(bucket, "remaining") != null ? r * 100.0 : r;
        pct = Math.Max(0, Math.Min(100, pct));
        return true;
      }
    }
    object used = Usage.AnyField(bucket, "usedPercent", "used_percent", "usedFraction", "used_fraction");
    if (used != null) {
      double u = Convert.ToDouble(used);
      if (!Double.IsNaN(u) && !Double.IsInfinity(u)) {
        double p = u <= 1.0001 && (Usage.Field(bucket, "usedFraction") != null || Usage.Field(bucket, "used_fraction") != null) ? u * 100.0 : u;
        pct = Math.Max(0, Math.Min(100, 100.0 - p));
        return true;
      }
    }
    return false;
  }

  static string StripAnsi(string s) {
    if (String.IsNullOrEmpty(s)) return "";
    return Regex.Replace(s, @"\x1B\[[0-9;?]*[A-Za-z]", "");
  }

  static object ExtractJson(string raw) {
    string clean = StripAnsi(raw).Trim();
    if (clean.Length == 0) return null;
    var js = new JavaScriptSerializer();
    try { return js.DeserializeObject(clean); } catch { }
    string[] lines = clean.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    for (int i = lines.Length - 1; i >= 0; i--) {
      string ln = lines[i].Trim();
      if (ln.StartsWith("{") && ln.EndsWith("}")) {
        try { return js.DeserializeObject(ln); } catch { }
      }
    }
    int a = clean.IndexOf('{'), b = clean.LastIndexOf('}');
    if (a >= 0 && b > a) {
      try { return js.DeserializeObject(clean.Substring(a, b - a + 1)); } catch { }
    }
    return null;
  }

  public static Usage ParseJson(string raw) {
    Obj root = ExtractJson(raw) as Obj;
    if (root == null) return null;

    object errObj = Usage.Field(root, "error");
    if (errObj != null) return Usage.Fail("查询失败");

    Obj cmd = Usage.Field(root, "command") as Obj;
    Obj data = (cmd != null ? Usage.Field(cmd, "data") as Obj : null) ?? Usage.Field(root, "data") as Obj ?? root;

    IEnumerable groups = Usage.AnyField(data, "groups", "modelGroups", "model_groups", "quotas") as IEnumerable;
    Obj chosenGroup = null;
    if (groups != null) {
      Obj firstGroup = null;
      foreach (object item in groups) {
        Obj g = item as Obj;
        if (g == null) continue;
        if (firstGroup == null) firstGroup = g;
        string label = (Convert.ToString(Usage.AnyField(g, "displayName", "display_name", "name", "model_group", "description")) ?? "").ToLowerInvariant();
        if (label.Contains("gemini")) { chosenGroup = g; break; }
        IEnumerable bks = Usage.Field(g, "buckets") as IEnumerable;
        if (bks != null) {
          foreach (object bi in bks) {
            Obj bo = bi as Obj;
            string bid = (Convert.ToString(Usage.AnyField(bo, "bucketId", "bucket_id", "id")) ?? "").ToLowerInvariant();
            if (bid.Contains("gemini")) { chosenGroup = g; break; }
          }
          if (chosenGroup != null) break;
        }
      }
      if (chosenGroup == null) chosenGroup = firstGroup;
    }

    IEnumerable buckets = chosenGroup != null ? Usage.Field(chosenGroup, "buckets") as IEnumerable : Usage.Field(data, "buckets") as IEnumerable;
    var u = new Usage { checkedAt = DateTime.UtcNow.AddHours(8) };

    if (buckets != null) {
      foreach (object bi in buckets) {
        Obj b = bi as Obj;
        if (b == null) continue;
        double pct;
        if (!TryReadRemainingPercent(b, out pct)) continue;
        long reset; bool idle;
        TryParseReset(Usage.AnyField(b, "resetTime", "reset_time", "resetsAt", "resets_at", "reset"), out reset, out idle);
        if (pct >= 99.95 && reset <= 0) idle = true;
        var lim = new WindowLimit { left = pct, reset = reset, idle = idle };

        string tag = (Convert.ToString(Usage.AnyField(b, "window", "limit_type", "limitType", "bucketId", "bucket_id", "id", "displayName", "display_name")) ?? "").ToLowerInvariant();
        if (tag.Contains("5h") || tag.Contains("five") || tag.Contains("5_hour") || tag.Contains("hour") || tag.Contains("300")) {
          if (u.five == null) u.five = lim;
        } else if (tag.Contains("week") || tag.Contains("7d") || tag.Contains("10080")) {
          if (u.week == null) u.week = lim;
        } else {
          if (u.five == null) u.five = lim;
          else if (u.week == null) u.week = lim;
        }
      }
    }

    if (u.five != null || u.week != null) return u;
    string summary = Convert.ToString(Usage.AnyField(data, "summary", "planSummary", "message", "text"));
    if (!String.IsNullOrWhiteSpace(summary)) { u.note = summary.Trim(); return u; }
    return null;
  }

  static bool RunAgy(string exePath, string args, out string stdout, out string stderr) {
    stdout = ""; stderr = "";
    bool isScript = exePath.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || exePath.EndsWith(".bat", StringComparison.OrdinalIgnoreCase);
    var si = new ProcessStartInfo(isScript ? "cmd.exe" : exePath, isScript ? "/c \"\"" + exePath + "\" " + args + "\"" : args) {
      UseShellExecute = false,
      CreateNoWindow = true,
      WindowStyle = ProcessWindowStyle.Hidden,
      RedirectStandardOutput = true,
      RedirectStandardError = true,
      StandardOutputEncoding = Encoding.UTF8,
      StandardErrorEncoding = Encoding.UTF8
    };
    string proxy = LoadProxy();
    if (proxy.Length > 0) {
      si.EnvironmentVariables["HTTP_PROXY"] = proxy;
      si.EnvironmentVariables["HTTPS_PROXY"] = proxy;
      si.EnvironmentVariables["ALL_PROXY"] = proxy;
    }
    using (var p = new Process { StartInfo = si }) {
      var outSb = new StringBuilder();
      var errSb = new StringBuilder();
      p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) outSb.AppendLine(e.Data); };
      p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) errSb.AppendLine(e.Data); };
      p.Start();
      p.BeginOutputReadLine();
      p.BeginErrorReadLine();
      if (!p.WaitForExit(22000)) { try { p.Kill(); } catch { } return false; }
      p.WaitForExit();
      stdout = outSb.ToString();
      stderr = errSb.ToString();
      return true;
    }
  }

  public static Usage Fetch() {
    try {
      string exe = Locate();
      if (exe == null) return Usage.Fail("未安装 agy");
      string stdout, stderr;
      if (!RunAgy(exe, "usage --json", out stdout, out stderr))
        return Usage.Fail("超时");
      Usage parsed = ParseJson(stdout);
      if (parsed != null) return parsed;
      return Usage.Fail("不可用");
    } catch {
      return Usage.Fail("不可用");
    }
  }
}

static class Paint {
  public static Color C(string hex) { return ColorTranslator.FromHtml(hex); }
  public static Color A(int alpha, Color c) { return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B); }

  // Bright milky pastel sakura pink ("白亮粉") matching the recalibrated pet!
  public static Color LiquidTop(WindowLimit l, bool stale) {
    if (l == null || !l.Valid || stale) return C("#C2AEB8");
    if (l.left <= 10) return C("#F07888");
    if (l.left <= 30) return C("#F69AA8");
    return C("#FFC2DD");
  }
  public static Color LiquidBottom(WindowLimit l, bool stale) {
    if (l == null || !l.Valid || stale) return C("#8E7A84");
    if (l.left <= 10) return C("#C94258");
    if (l.left <= 30) return C("#DE6E86");
    return C("#EE96BE");
  }
  public static Color LiquidBack(WindowLimit l, bool stale) {
    if (l == null || !l.Valid || stale) return C("#AE9AA4");
    if (l.left <= 10) return C("#F5A2AC");
    if (l.left <= 30) return C("#FABAC4");
    return C("#FFE0EE");
  }
  public static Color BaseBarColor(WindowLimit l, bool stale) {
    if (l == null || !l.Valid || stale) return C("#AE9CA6");
    if (l.left <= 10) return C("#EE7484");
    if (l.left <= 30) return C("#F49EAE");
    return C("#E69CE0");
  }
  public static string Percent(WindowLimit l) {
    return l == null || !l.Valid ? "—" : l.left.ToString("0.#") + "%";
  }
  public static string BigNum(WindowLimit l) {
    return l == null || !l.Valid ? "—" : ((int)Math.Round(l.left)).ToString();
  }

  static void Text(Graphics g, string s, float x, float y, float size, Color c, bool bold) {
    using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
    using (var brush = new SolidBrush(c))
      g.DrawString(s, f, brush, x, y, StringFormat.GenericTypographic);
  }
  static void TextCenter(Graphics g, string s, float cx, float y, float size, Color c, bool bold) {
    using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
    using (var brush = new SolidBrush(c))
    using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center })
      g.DrawString(s, f, brush, cx, y, sf);
  }
  static void TextRight(Graphics g, string s, float rightX, float y, float size, Color c, bool bold) {
    using (var f = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
    using (var brush = new SolidBrush(c))
    using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Far })
      g.DrawString(s, f, brush, rightX, y, sf);
  }
  static void SerifCenter(Graphics g, string s, float cx, float y, float size, Color c, bool bold) {
    using (var f = new Font("Georgia", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
    using (var brush = new SolidBrush(c))
    using (var sf = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center })
      g.DrawString(s, f, brush, cx, y, sf);
  }
  static void DrawBigScore(Graphics g, WindowLimit lim, float cx, float y, Color numCol, Color pctCol) {
    string num = Paint.BigNum(lim);
    using (var fNum = new Font("Georgia", 34f, FontStyle.Bold, GraphicsUnit.Pixel))
    using (var fPct = new Font("Georgia", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
    using (var bNum = new SolidBrush(numCol))
    using (var bPct = new SolidBrush(pctCol)) {
      bool hasPct = lim != null && lim.Valid;
      float wNum = g.MeasureString(num, fNum, 200, StringFormat.GenericTypographic).Width;
      float wPct = hasPct ? g.MeasureString("%", fPct, 50, StringFormat.GenericTypographic).Width + 2.5f : 0f;
      float startX = cx - (wNum + wPct) * 0.5f;
      g.DrawString(num, fNum, bNum, startX, y, StringFormat.GenericTypographic);
      if (hasPct)
        g.DrawString("%", fPct, bPct, startX + wNum + 2.5f, y + 19.5f, StringFormat.GenericTypographic);
    }
  }
  // Outlined comic-style serif/sans text with ZERO background box (for frameless inline hover mode!)
  static void OutlinedString(Graphics g, string s, FontFamily fam, FontStyle style, float emSize, float x, float y, Color fill, Color outline, float strokeW) {
    using (var p = new GraphicsPath()) {
      p.AddString(s, fam, (int)style, emSize, new PointF(x, y), StringFormat.GenericTypographic);
      using (var pen = new Pen(outline, strokeW) { LineJoin = LineJoin.Round })
        g.DrawPath(pen, p);
      using (var br = new SolidBrush(fill))
        g.FillPath(br, p);
    }
  }
  static GraphicsPath Box(float x, float y, float w, float h, float r) {
    var p = new GraphicsPath();
    r = Math.Min(r, Math.Min(w, h) * 0.5f);
    float d = 2 * r;
    if (d <= 0.1f) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
    p.AddArc(x, y, d, d, 180, 90);
    p.AddArc(x + w - d, y, d, d, 270, 90);
    p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
    p.AddArc(x, y + h - d, d, d, 90, 90);
    p.CloseFigure();
    return p;
  }
  static void Fill(Graphics g, GraphicsPath p, Color c) { using (var b = new SolidBrush(c)) g.FillPath(b, p); }
  static void Line(Graphics g, GraphicsPath p, Color c, float t) {
    using (var pen = new Pen(c, t) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
      g.DrawPath(pen, p);
  }
  static void Dot(Graphics g, float x, float y, float r, Color c) {
    using (var b = new SolidBrush(c)) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
  }
  static void Bubble(Graphics g, float x, float y, float r, int alpha, Color tint) {
    using (var b = new SolidBrush(A((int)(alpha * 0.42f), tint)))
      g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
    using (var pen = new Pen(A(alpha, C("#FFF6FC")), Math.Max(0.6f, r * 0.34f)))
      g.DrawEllipse(pen, x - r, y - r, r * 2, r * 2);
    if (r >= 1.15f)
      Dot(g, x - r * 0.32f, y - r * 0.32f, r * 0.28f, A(Math.Min(255, alpha + 25), Color.White));
  }
  static void Sparkle(Graphics g, float cx, float cy, float r, Color c) {
    using (var p = new GraphicsPath()) {
      float k = r * 0.28f;
      p.AddPolygon(new[] {
        new PointF(cx, cy - r), new PointF(cx + k, cy - k),
        new PointF(cx + r, cy), new PointF(cx + k, cy + k),
        new PointF(cx, cy + r), new PointF(cx - k, cy + k),
        new PointF(cx - r, cy), new PointF(cx - k, cy - k)
      });
      Fill(g, p, c);
    }
  }

  // Draws the in-game bubbling shot glass (56x66 logical space, or square-centered for icons when iconMode=true)
  public static Bitmap ShotGlass(Usage u, bool stale, int width, int height, float tiltDeg, float sloshSlope, float animPhase, bool ghostAura, bool airBubbles) {
    int n = width < 100 ? 4 : 2;
    var result = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
    using (var hi = new Bitmap(n * width, n * height, PixelFormat.Format32bppPArgb))
    using (var g = Graphics.FromImage(hi)) {
      g.ScaleTransform((n * width) / 56f, (n * height) / 66f);
      g.SmoothingMode = SmoothingMode.AntiAlias;
      g.PixelOffsetMode = PixelOffsetMode.HighQuality;

      Color ink = C("#1F1118");       // Deep plum-black ink matching the recalibrated game palette
      Color rimLight = C("#FFF5FA");
      Color glassTint = C("#F7DCE8");
      bool ok = u.five != null && u.five.Valid;
      bool wk = u.week != null && u.week.Valid;
      Color liqTop = LiquidTop(u.five, stale);
      Color liqBot = LiquidBottom(u.five, stale);
      Color liqBack = LiquidBack(u.five, stale);
      Color wkCol = BaseBarColor(u.week, stale);

      if (ghostAura) {
        using (var auraPath = new GraphicsPath()) {
          auraPath.AddEllipse(5, 13, 46, 46);
          using (var pgb = new PathGradientBrush(auraPath)) {
            pgb.CenterColor = A(64, stale ? C("#B894B0") : C("#E682B4"));
            pgb.SurroundColors = new[] { Color.FromArgb(0, 230, 130, 180) };
            g.FillPath(pgb, auraPath);
          }
        }
        float s1y = 17.0f + (float)Math.Sin(animPhase * 1.1f) * 2.0f;
        float s2y = 35.0f + (float)Math.Cos(animPhase * 1.3f) * 2.0f;
        Sparkle(g, 8.2f, s1y, 2.8f, A(230, C("#FFEBF6")));
        Sparkle(g, 48.0f, s2y, 2.2f, A(205, C("#F2A8D4")));
      }

      var rootState = g.Save();
      g.TranslateTransform(28f, 37f);
      g.RotateTransform(tiltDeg);
      g.TranslateTransform(-28f, -37f);

      using (var outer = new GraphicsPath()) {
        outer.AddLine(14.0f, 18.0f, 42.0f, 18.0f);
        outer.AddLine(42.0f, 18.0f, 38.4f, 48.4f);
        outer.AddQuadBezier(38.4f, 48.4f, 38.0f, 50.6f, 35.4f, 50.6f);
        outer.AddLine(35.4f, 50.6f, 20.6f, 50.6f);
        outer.AddQuadBezier(20.6f, 50.6f, 18.0f, 50.6f, 17.6f, 48.4f);
        outer.CloseFigure();
        using (var bgGrad = new LinearGradientBrush(new PointF(14, 18), new PointF(42, 51), A(240, glassTint), A(230, C("#E8BFD2"))))
          g.FillPath(bgGrad, outer);
      }

      using (var cavity = new GraphicsPath()) {
        cavity.AddLine(16.6f, 20.0f, 39.4f, 20.0f);
        cavity.AddLine(39.4f, 20.0f, 36.6f, 43.4f);
        cavity.AddQuadBezier(36.6f, 43.4f, 36.2f, 45.0f, 34.0f, 45.0f);
        cavity.AddLine(34.0f, 45.0f, 22.0f, 45.0f);
        cavity.AddQuadBezier(22.0f, 45.0f, 19.8f, 45.0f, 19.4f, 43.4f);
        cavity.CloseFigure();

        using (var cavGrad = new LinearGradientBrush(new PointF(0, 19), new PointF(0, 46), C("#482036"), C("#632D49")))
          g.FillPath(cavGrad, cavity);

        var clipState = g.Save();
        g.SetClip(cavity);

        if (ok && u.five.left > 0.2) {
          float frac = (float)(u.five.left / 100.0);
          float ly = 44.6f - 22.2f * frac;
          float maxSlope = Math.Min(3.4f, Math.Min(ly - 20.6f, 44.8f - ly) * 0.75f + 0.6f);
          float slope = Math.Max(-maxSlope, Math.Min(maxSlope, sloshSlope));
          float waveAmp = 0.85f + Math.Abs(slope) * 0.35f;

          using (var backLiq = new GraphicsPath()) {
            float yL = ly - slope * 0.72f - 0.8f;
            float yR = ly + slope * 0.72f - 0.8f;
            float w1 = (float)Math.Sin(animPhase * 2.6f + 1.4f) * waveAmp;
            float w2 = (float)Math.Cos(animPhase * 2.6f + 0.6f) * waveAmp;
            backLiq.AddBezier(15f, yL, 23f, (yL + ly) * 0.5f - w1, 33f, (yR + ly) * 0.5f + w2, 41f, yR);
            backLiq.AddLine(41f, yR, 41f, 47f);
            backLiq.AddLine(41f, 47f, 15f, 47f);
            backLiq.CloseFigure();
            Fill(g, backLiq, A(175, liqBack));
          }

          using (var frontLiq = new GraphicsPath()) {
            float yL = ly + slope;
            float yR = ly - slope;
            float w1 = (float)Math.Sin(animPhase * 3.0f) * waveAmp;
            float w2 = (float)Math.Sin(animPhase * 3.0f + 2.1f) * waveAmp;
            frontLiq.AddBezier(15f, yL, 23.5f, ly + slope * 0.35f + w1, 32.5f, ly - slope * 0.35f + w2, 41f, yR);
            frontLiq.AddLine(41f, yR, 41f, 47f);
            frontLiq.AddLine(41f, 47f, 15f, 47f);
            frontLiq.CloseFigure();
            using (var grad = new LinearGradientBrush(new PointF(0, ly - 3), new PointF(0, 46), liqTop, liqBot))
              g.FillPath(grad, frontLiq);

            using (var crest = new GraphicsPath()) {
              crest.AddBezier(16f, yL + 0.2f, 23.5f, ly + slope * 0.35f + w1 + 0.2f, 32.5f, ly - slope * 0.35f + w2 + 0.2f, 40f, yR + 0.2f);
              Line(g, crest, A(235, stale ? C("#E5C8DF") : C("#FFE0F2")), 1.5f);
            }
          }

          if (frac > 0.08f) {
            float span = Math.Max(3.2f, 43.8f - ly);
            float[,] bubSpec = {
              { 22.8f, 1.35f, 0.00f, 1.25f },
              { 28.4f, 1.05f, 0.27f, 0.95f },
              { 32.6f, 1.45f, 0.54f, 1.30f },
              { 25.5f, 0.95f, 0.78f, 0.85f },
              { 30.8f, 1.18f, 0.41f, 1.00f }
            };
            for (int i = 0; i < 5; i++) {
              float t = ((animPhase * 0.28f * bubSpec[i, 1] + bubSpec[i, 2]) % 1.0f + 1.0f) % 1.0f;
              float bx = bubSpec[i, 0] + (float)Math.Sin(animPhase * 2.8f + i * 2.1f) * 1.25f;
              float by = 44.0f - t * span;
              int ba = (int)(230 * Math.Sin(t * Math.PI));
              if (ba > 20) Bubble(g, bx, by, bubSpec[i, 3], ba, C("#FFD9F0"));
            }
          }

          using (var glow = new SolidBrush(A(85, C("#FFD0EB"))))
            g.FillEllipse(glow, 21.5f, 39.6f, 13.0f, 4.4f);
        } else if (!ok) {
          TextCenter(g, "?", 28.2f, 24.5f, 15f, rimLight, true);
        }

        using (var shine = new GraphicsPath()) {
          shine.AddPolygon(new[] {
            new PointF(18.4f, 21.8f), new PointF(20.9f, 21.8f),
            new PointF(22.4f, 41.6f), new PointF(20.5f, 41.6f)
          });
          Fill(g, shine, A(195, Color.White));
        }
        using (var shine2 = new GraphicsPath()) {
          shine2.AddPolygon(new[] {
            new PointF(35.8f, 22.6f), new PointF(37.0f, 22.6f),
            new PointF(35.8f, 33.4f), new PointF(34.8f, 33.4f)
          });
          Fill(g, shine2, A(120, Color.White));
        }
        g.Restore(clipState);
      }

      using (var thick = Box(20.0f, 45.8f, 16.0f, 3.2f, 1.3f))
        Fill(g, thick, A(190, C("#FFF2FA")));

      using (var outline = new GraphicsPath()) {
        outline.AddLine(14.0f, 18.0f, 42.0f, 18.0f);
        outline.AddLine(42.0f, 18.0f, 38.4f, 48.4f);
        outline.AddQuadBezier(38.4f, 48.4f, 38.0f, 50.6f, 35.4f, 50.6f);
        outline.AddLine(35.4f, 50.6f, 20.6f, 50.6f);
        outline.AddQuadBezier(20.6f, 50.6f, 18.0f, 50.6f, 17.6f, 48.4f);
        outline.CloseFigure();
        Line(g, outline, ink, 2.7f);
      }

      using (var rimFill = new SolidBrush(A(165, rimLight)))
        g.FillEllipse(rimFill, 14.1f, 15.8f, 27.8f, 4.5f);
      using (var rimPen = new Pen(ink, 2.35f))
        g.DrawEllipse(rimPen, 14.1f, 15.8f, 27.8f, 4.5f);

      // Rising fizzy bubbles escaping above the shot glass rim!
      if (airBubbles && ok && u.five.left > 0.2) {
        float[,] airBub = {
          { 22.8f, 0.05f, 2.15f, 1.00f },
          { 29.8f, 0.40f, 1.65f, 1.25f },
          { 34.8f, 0.72f, 1.35f, 0.92f }
        };
        for (int i = 0; i < 3; i++) {
          float t = ((animPhase * 0.25f * airBub[i, 3] + airBub[i, 1]) % 1.0f + 1.0f) % 1.0f;
          float bx = airBub[i, 0] + (float)Math.Sin(animPhase * 2.2f + i * 2.3f) * 2.4f;
          float by = 16.2f - t * 13.5f;
          int ba = (int)(240 * Math.Sin(t * Math.PI));
          float br = airBub[i, 2] * (0.78f + 0.42f * t);
          if (ba > 22) Bubble(g, bx, by, br, ba, C("#F5A6D4"));
        }
      }

      using (var coaster = Box(12.5f, 53.0f, 31.0f, 6.6f, 3.2f)) {
        Fill(g, coaster, ink);
        var cState = g.Save();
        using (var slot = Box(14.3f, 54.6f, 27.4f, 3.4f, 1.65f)) {
          Fill(g, slot, C("#5C2543"));
          g.SetClip(slot);
          if (wk) {
            float fw = 27.4f * (float)Math.Max(0, Math.Min(100, u.week.left)) / 100f;
            using (var br = new SolidBrush(wkCol))
              g.FillRectangle(br, 14.3f, 54.0f, fw, 4.6f);
          }
        }
        g.Restore(cState);
      }

      if (stale || !ok || !wk) {
        Dot(g, 43.2f, 51.0f, 3.2f, ink);
        Dot(g, 43.2f, 51.0f, 2.0f, C("#D8B8CE"));
      }

      g.Restore(rootState);

      using (var x = Graphics.FromImage(result)) {
        x.InterpolationMode = InterpolationMode.HighQualityBicubic;
        x.PixelOffsetMode = PixelOffsetMode.HighQuality;
        x.DrawImage(hi, new Rectangle(0, 0, width, height), 0, 0, n * width, n * height, GraphicsUnit.Pixel);
      }
    }
    return result;
  }

  // Renders square bubbling 2/3-full shot glass icon (for both .ico and animated system tray icon!)
  public static Bitmap IconFrame(int size, float animPhase) {
    var iconUsage = new Usage {
      five = new WindowLimit { left = 67 },
      week = new WindowLimit { left = 82 }
    };
    var sq = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
    int gw = (int)Math.Round(size * 0.90);
    int gh = size;
    using (var raw = ShotGlass(iconUsage, false, gw, gh, -3f, (float)Math.Sin(animPhase * 1.4f) * 1.6f, animPhase, false, true))
    using (var g = Graphics.FromImage(sq)) {
      g.InterpolationMode = InterpolationMode.HighQualityBicubic;
      g.DrawImage(raw, (size - gw) / 2, 0, gw, gh);
    }
    return sq;
  }

  // Frameless floating serif text label (ZERO box!) that glides beside the shot glass for 3s when popup is disabled
  public static Bitmap InlineLabel(Usage gpt, string gptErr, Usage gem, string gemErr, float sc) {
    bool hasGem = gem != null && (gem.five != null || gem.week != null) && gemErr == null;
    float W = 128f, H = hasGem ? 48f : 34f;
    var b = new Bitmap((int)Math.Ceiling(W * sc), (int)Math.Ceiling(H * sc), PixelFormat.Format32bppPArgb);
    using (var g = Graphics.FromImage(b)) {
      g.ScaleTransform(sc, sc);
      g.SmoothingMode = SmoothingMode.AntiAlias;
      g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

      Color ink = C("#150A10");
      Color ivory = C("#FAF3EE");
      bool gptOk = gpt.five != null && gpt.five.Valid && gptErr == null;
      Color mainCol = !gptOk ? C("#D4C2CC") : gpt.five.left <= 10 ? C("#F26678") : gpt.five.left <= 30 ? C("#F4968C") : ivory;

      using (var serif = new FontFamily("Georgia"))
      using (var sans = new FontFamily("Microsoft YaHei UI")) {
        string big = gpt.five != null && gpt.five.Valid ? Paint.BigNum(gpt.five) + "%" : "—";
        OutlinedString(g, big, serif, FontStyle.Bold, 20f, 3f, 2f, mainCol, ink, 3.6f);

        // Weekly right beside big number
        string wkStr = "周 " + Percent(gpt.week);
        OutlinedString(g, wkStr, sans, FontStyle.Bold, 11f, 56f, 9f, C("#F2BEE8"), ink, 2.8f);

        if (hasGem) {
          string gLine = "GEM " + Percent(gem.five) + " · 周" + Percent(gem.week);
          OutlinedString(g, gLine, serif, FontStyle.Bold, 10.5f, 4f, 29f, C("#A8EE9C"), ink, 2.6f);
        }
      }
    }
    return b;
  }

  static void DrawDemonSkull(Graphics g, float cx, float cy, float pulse) {
    Color ink = C("#110A0D");
    Color bone = C("#2F252A");
    Color boneHi = C("#463840");
    Color hornCol = C("#241B20");

    using (var lh = new GraphicsPath()) {
      lh.AddBezier(cx - 10f, cy - 3f, cx - 22f, cy - 11f, cx - 32f, cy - 4f, cx - 30f, cy + 5f);
      lh.AddBezier(cx - 30f, cy + 5f, cx - 28f, cy + 10f, cx - 22f, cy + 8f, cx - 23f, cy + 3f);
      lh.AddBezier(cx - 23f, cy + 3f, cx - 24f, cy - 1f, cx - 17f, cy - 3f, cx - 11f, cy + 3f);
      lh.CloseFigure();
      Fill(g, lh, hornCol); Line(g, lh, ink, 2.0f);
    }
    using (var rh = new GraphicsPath()) {
      rh.AddBezier(cx + 10f, cy - 3f, cx + 22f, cy - 11f, cx + 32f, cy - 4f, cx + 30f, cy + 5f);
      rh.AddBezier(cx + 30f, cy + 5f, cx + 28f, cy + 10f, cx + 22f, cy + 8f, cx + 23f, cy + 3f);
      rh.AddBezier(cx + 23f, cy + 3f, cx + 24f, cy - 1f, cx + 17f, cy - 3f, cx + 11f, cy + 3f);
      rh.CloseFigure();
      Fill(g, rh, hornCol); Line(g, rh, ink, 2.0f);
    }
    using (var rp = new Pen(C("#4D3E47"), 1.0f)) {
      g.DrawArc(rp, cx - 26f, cy - 6f, 8f, 6f, 190, 95);
      g.DrawArc(rp, cx + 18f, cy - 6f, 8f, 6f, 255, 95);
    }
    using (var skull = new GraphicsPath()) {
      skull.AddBezier(cx, cy - 12f, cx + 12f, cy - 12f, cx + 15f, cy - 2f, cx + 11f, cy + 7f);
      skull.AddBezier(cx + 11f, cy + 7f, cx + 8f, cy + 13f, cx + 5f, cy + 19f, cx, cy + 20.5f);
      skull.AddBezier(cx, cy + 20.5f, cx - 5f, cy + 19f, cx - 8f, cy + 13f, cx - 11f, cy + 7f);
      skull.AddBezier(cx - 11f, cy + 7f, cx - 15f, cy - 2f, cx - 12f, cy - 12f, cx, cy - 12f);
      skull.CloseFigure();
      Fill(g, skull, bone);
      var st = g.Save(); g.SetClip(skull);
      using (var hi = new SolidBrush(A(130, boneHi))) g.FillEllipse(hi, cx - 10f, cy - 12f, 20f, 11f);
      g.Restore(st);
      Line(g, skull, ink, 2.1f);
    }
    using (var np = new Pen(ink, 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
      g.DrawLine(np, cx - 1.5f, cy + 13.5f, cx - 0.6f, cy + 16.5f);
      g.DrawLine(np, cx + 1.5f, cy + 13.5f, cx + 0.6f, cy + 16.5f);
    }

    float glowAmt = 0.80f + 0.20f * (float)Math.Sin(pulse * 3.1f);
    PointF[] eyes = { new PointF(cx, cy - 3.8f), new PointF(cx - 6.8f, cy + 3.2f), new PointF(cx + 6.8f, cy + 3.2f) };
    float[] eyeR = { 2.4f, 2.8f, 2.8f };
    for (int i = 0; i < 3; i++) {
      float r = eyeR[i];
      float gr = r * (2.6f + 0.45f * glowAmt);
      using (var gp = new GraphicsPath()) {
        gp.AddEllipse(eyes[i].X - gr, eyes[i].Y - gr, gr * 2f, gr * 2f);
        using (var pgb = new PathGradientBrush(gp)) {
          pgb.CenterColor = A((int)(145 * glowAmt), C("#9BFF36"));
          pgb.SurroundColors = new[] { Color.FromArgb(0, 110, 255, 40) };
          g.FillPath(pgb, gp);
        }
      }
      Dot(g, eyes[i].X, eyes[i].Y, r + 0.7f, ink);
      Dot(g, eyes[i].X, eyes[i].Y, r, C("#A8F042"));
      Dot(g, eyes[i].X - 0.5f, eyes[i].Y - 0.5f, r * 0.45f, C("#EEFFB8"));
    }
  }

  static void DrawVerticalTube(Graphics g, float x, float y, float w, float h, WindowLimit lim, bool stale, Color botCol, Color topCol, Color glowCol) {
    Color ink = C("#110A0D");
    using (var track = Box(x, y, w, h, w * 0.45f)) {
      Fill(g, track, C("#150E11"));
      if (lim != null && lim.Valid && lim.left > 0.2) {
        float frac = (float)Math.Max(0, Math.Min(100, lim.left)) / 100f;
        float fh = Math.Max(4f, (h - 2f) * frac);
        float fy = y + h - 1f - fh;

        using (var gPath = Box(x - 2.5f, fy - 2f, w + 5f, fh + 4f, w * 0.7f))
          Fill(g, gPath, A(stale ? 28 : 55, glowCol));

        var st = g.Save();
        g.SetClip(track);
        using (var fill = Box(x + 0.6f, fy, w - 1.2f, fh + 2f, w * 0.35f))
        using (var br = new LinearGradientBrush(new PointF(x, fy), new PointF(x, y + h), stale ? C("#80727A") : topCol, stale ? C("#594E54") : botCol))
          g.FillPath(br, fill);
        using (var shine = Box(x + 1.5f, y + 2f, 1.5f, h - 4f, 0.7f))
          Fill(g, shine, A(115, Color.White));
        g.Restore(st);
      }
      Line(g, track, ink, 1.5f);
    }
  }

  // 1:1 Authentic Pukey Goddess Gothic Wooden Scoreboard (262 x 186 logical px)
  public static Bitmap Card(Usage gpt, string gptErr, Usage gem, string gemErr, float sc, float animClock) {
    const float W = 262f, H = 186f;
    var b = new Bitmap((int)Math.Ceiling(W * sc), (int)Math.Ceiling(H * sc), PixelFormat.Format32bppPArgb);
    using (var g = Graphics.FromImage(b)) {
      g.ScaleTransform(sc, sc);
      g.SmoothingMode = SmoothingMode.AntiAlias;
      g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

      Color ink = C("#110A0D");
      Color woodDark = C("#271D21");
      Color woodMid = C("#37292E");
      Color woodHi = C("#4C3940");
      Color slate = C("#171113");
      Color ivory = C("#F5EFEA");
      Color boneMuted = C("#B4A5A0");
      Color boneDim = C("#857774");

      float bx = 6f, by = 22f, bw = W - 12f, bh = H - 28f;

      using (var shadowPath = Box(bx + 2f, by + 3f, bw, bh, 7f))
        Fill(g, shadowPath, A(115, Color.Black));

      using (var frame = Box(bx, by, bw, bh, 6f)) {
        using (var wGrad = new LinearGradientBrush(new PointF(0, by), new PointF(0, by + bh), woodMid, woodDark))
          g.FillPath(wGrad, frame);
        var fst = g.Save(); g.SetClip(frame);
        using (var gp = new Pen(A(45, woodHi), 1f)) {
          g.DrawLine(gp, bx + 4, by + 4, bx + bw - 4, by + 4);
          g.DrawLine(gp, bx + 4, by + bh - 4, bx + bw - 4, by + bh - 4);
        }
        using (var topGlow = new SolidBrush(A(30, C("#F29CC9"))))
          g.FillRectangle(topGlow, bx, by, bw, 12f);
        g.Restore(fst);
        Line(g, frame, ink, 2.3f);
      }

      float[,] rivets = { { bx + 6f, by + 6f }, { bx + bw - 6f, by + 6f }, { bx + 6f, by + bh - 6f }, { bx + bw - 6f, by + bh - 6f } };
      for (int i = 0; i < 4; i++) {
        Dot(g, rivets[i, 0], rivets[i, 1], 2.0f, ink);
        Dot(g, rivets[i, 0] - 0.3f, rivets[i, 1] - 0.3f, 1.1f, C("#6E5A62"));
      }

      DrawVerticalTube(g, bx + 6.5f, by + 20f, 8.5f, bh - 34f, gpt.five, gptErr != null, C("#8A0A82"), C("#DC44D4"), C("#E84CE0"));
      DrawVerticalTube(g, bx + bw - 15.0f, by + 20f, 8.5f, bh - 34f, gem != null ? gem.five : null, gemErr != null, C("#0E8A1C"), C("#4AE044"), C("#5EFF4A"));

      float sx = bx + 20f, sy = by + 13f, sw = bw - 40f, sh = bh - 32f;
      using (var board = Box(sx, sy, sw, sh, 3.5f)) {
        using (var sGrad = new LinearGradientBrush(new PointF(0, sy), new PointF(0, sy + sh), C("#1C1518"), slate))
          g.FillPath(sGrad, board);
        Line(g, board, ink, 1.8f);
        using (var innerRim = Box(sx + 1.2f, sy + 1.2f, sw - 2.4f, sh - 2.4f, 2.8f))
          Line(g, innerRim, A(60, C("#9C8A92")), 0.8f);
      }

      float midX = sx + sw * 0.5f;
      using (var div = new Pen(A(185, C("#D4C8C0")), 1.25f))
        g.DrawLine(div, midX, sy + 10f, midX, sy + sh - 8f);

      float leftCx = sx + sw * 0.25f;
      float rightCx = sx + sw * 0.75f;

      // GPT column
      SerifCenter(g, "GPT", leftCx, sy + 9f, 12.5f, ivory, true);
      using (var uLine = new Pen(A(90, C("#D878C8")), 1.0f))
        g.DrawLine(uLine, sx + 14f, sy + 26f, midX - 14f, sy + 26f);

      bool gptOk = gpt.five != null && gpt.five.Valid && gptErr == null;
      Color gptBigCol = !gptOk ? boneMuted : gpt.five.left <= 10 ? C("#F25C6E") : gpt.five.left <= 30 ? C("#F29288") : ivory;
      DrawBigScore(g, gpt.five, leftCx, sy + 30f, gptBigCol, boneMuted);

      TextCenter(g, "5h · " + (gpt.five == null ? "—" : gpt.five.Detail()), leftCx, sy + 72f, 9.2f, boneMuted, false);
      using (var hDiv = new Pen(A(55, ivory), 0.9f))
        g.DrawLine(hDiv, sx + 10f, sy + 88f, midX - 10f, sy + 88f);
      TextCenter(g, "周余 " + Percent(gpt.week), leftCx, sy + 93f, 10.5f, C("#E8B0DE"), true);
      TextCenter(g, gpt.week == null ? "—" : gpt.week.Detail(), leftCx, sy + 108f, 8.8f, boneDim, false);

      // GEMINI column (silent clean dash when paused/unavailable, zero nagging prompts)
      SerifCenter(g, "GEMINI", rightCx, sy + 9f, 12.5f, ivory, true);
      using (var uLine = new Pen(A(90, C("#5CE058")), 1.0f))
        g.DrawLine(uLine, midX + 14f, sy + 26f, sx + sw - 14f, sy + 26f);

      bool gemHas = gem != null && (gem.five != null || gem.week != null);
      if (gemHas) {
        bool gemOk = gem.five != null && gem.five.Valid && gemErr == null;
        Color gemBigCol = !gemOk ? boneMuted : gem.five.left <= 10 ? C("#F25C6E") : gem.five.left <= 30 ? C("#F29288") : ivory;
        DrawBigScore(g, gem.five, rightCx, sy + 30f, gemBigCol, boneMuted);

        TextCenter(g, "5h · " + (gem.five == null ? "—" : gem.five.Detail()), rightCx, sy + 72f, 9.2f, boneMuted, false);
        using (var hDiv = new Pen(A(55, ivory), 0.9f))
          g.DrawLine(hDiv, midX + 10f, sy + 88f, sx + sw - 10f, sy + 88f);
        TextCenter(g, "周余 " + Percent(gem.week), rightCx, sy + 93f, 10.5f, C("#9EE896"), true);
        TextCenter(g, gem.week == null ? "—" : gem.week.Detail(), rightCx, sy + 108f, 8.8f, boneDim, false);
      } else {
        SerifCenter(g, "—", rightCx, sy + 32f, 30f, boneDim, true);
        TextCenter(g, "手动刷新查询", rightCx, sy + 82f, 8.8f, boneDim, false);
      }

      DateTime latest = gpt.checkedAt;
      if (gem != null && gem.checkedAt > latest) latest = gem.checkedAt;
      string time = latest == default(DateTime) ? "等待同步" : latest.ToString("HH:mm") + " 更新";
      Text(g, time, sx + 2f, by + bh - 15.5f, 8.8f, boneMuted, false);
      TextRight(g, "TipsyWisp · 3.5s", sx + sw - 2f, by + bh - 15.5f, 8.6f, boneDim, false);

      DrawDemonSkull(g, W * 0.5f, by - 4.5f, animClock);
    }
    return b;
  }

  static void AddQuadBezier(this GraphicsPath p, float x0, float y0, float cx, float cy, float x1, float y1) {
    float c1x = x0 + 2f / 3f * (cx - x0), c1y = y0 + 2f / 3f * (cy - y0);
    float c2x = x1 + 2f / 3f * (cx - x1), c2y = y1 + 2f / 3f * (cy - y1);
    p.AddBezier(x0, y0, c1x, c1y, c2x, c2y, x1, y1);
  }
}

// Writes a genuine multi-resolution PNG-in-ICO Windows icon file (16..256px)
static class IcoWriter {
  public static void Save(string path, int[] sizes) {
    var pngs = new List<byte[]>();
    foreach (int sz in sizes) {
      using (var bmp = Paint.IconFrame(sz, 1.15f))
      using (var ms = new MemoryStream()) {
        bmp.Save(ms, ImageFormat.Png);
        pngs.Add(ms.ToArray());
      }
    }
    using (var fs = File.Create(path))
    using (var bw = new BinaryWriter(fs)) {
      bw.Write((ushort)0);
      bw.Write((ushort)1);
      bw.Write((ushort)sizes.Length);
      int offset = 6 + 16 * sizes.Length;
      for (int i = 0; i < sizes.Length; i++) {
        int sz = sizes[i];
        bw.Write((byte)(sz >= 256 ? 0 : sz));
        bw.Write((byte)(sz >= 256 ? 0 : sz));
        bw.Write((byte)0);
        bw.Write((byte)0);
        bw.Write((ushort)1);
        bw.Write((ushort)32);
        bw.Write((uint)pngs[i].Length);
        bw.Write((uint)offset);
        offset += pngs[i].Length;
      }
      foreach (var data in pngs) bw.Write(data);
    }
  }
}

class PlayGuard : IDisposable {
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
  [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
  [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out Native.R rect);
  [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref Point pt);
  [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int Styles(IntPtr h, int n);
  [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint mask, bool inherit, uint pid);
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, uint flags, StringBuilder path, ref int length);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

  static readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
    "cs2","csgo","dota2","League of Legends","VALORANT-Win64-Shipping","Overwatch","GenshinImpact","YuanShen","StarRail","ZenlessZoneZero",
    "GTA5","GTA5_Enhanced","RDR2","eldenring","BlackMythWukong","b1-Win64-Shipping","TslGame","r5apex","r5apex_dx12","RainbowSix",
    "RainbowSix_Vulkan","FortniteClient-Win64-Shipping","bf6","cod","EscapeTheBackrooms","EscapeTheBackrooms-Win64-Shipping","Minecraft.Windows"
  };
  static readonly string file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RoseTogether", "games.txt");
  public bool manual, quiet;
  public static void Load() {
    try { if (File.Exists(file)) foreach (var s in File.ReadAllLines(file)) if (s.Length > 0) names.Add(s); } catch { }
  }
  public static void Add(string exe) {
    string n = Path.GetFileNameWithoutExtension(exe);
    if (String.IsNullOrEmpty(n) || names.Contains(n)) return;
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    File.AppendAllText(file, n + Environment.NewLine, new UTF8Encoding(false)); names.Add(n);
  }
  public static bool Recognized(string name, string cls) {
    return names.Contains(name) || name.EndsWith("-Win64-Shipping", StringComparison.OrdinalIgnoreCase)
      || cls == "UnrealWindow" || cls == "UnityWndClass" || cls == "Valve001" || (cls == "SDL_app" && name == "cs2")
      || (cls == "GLFW30" && String.Equals(name, "javaw", StringComparison.OrdinalIgnoreCase));
  }
  public static bool Full(Rectangle client, Rectangle screen) {
    return client.Left <= screen.Left + 2 && client.Top <= screen.Top + 2 && client.Right >= screen.Right - 2 && client.Bottom >= screen.Bottom - 2;
  }
  static string Exe(uint pid) {
    IntPtr p = OpenProcess(0x1000, false, pid);
    if (p == IntPtr.Zero) return "";
    try {
      int size = 2048; var buf = new StringBuilder(size);
      return QueryFullProcessImageName(p, 0, buf, ref size) ? Path.GetFileNameWithoutExtension(buf.ToString()) : "";
    } finally { CloseHandle(p); }
  }
  IntPtr foreground, lowered;
  uint lastPid, lowerPid;
  string name = "", cls = "";
  DateTime next, releaseAt;
  bool Detect() {
    int state;
    if (SHQueryUserNotificationState(out state) == 0 && state == 3) return true;
    IntPtr h = GetForegroundWindow();
    if (h == IntPtr.Zero || h == GetDesktopWindow() || h == GetShellWindow() || Native.IsIconic(h)) return false;
    uint pid; Native.GetWindowThreadProcessId(h, out pid);
    if (foreground != h || lastPid != pid) {
      foreground = h; lastPid = pid;
      var b = new StringBuilder(256); Native.GetClassName(h, b, 256); cls = b.ToString(); name = Exe(pid);
    }
    if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" ||
        (cls == "Windows.UI.Core.CoreWindow" && name == "StartMenuExperienceHost") || cls == "#32768") return false;
    if (Recognized(name, cls)) return true;
    Native.R rc; Point pt = Point.Empty;
    if (!GetClientRect(h, out rc) || !ClientToScreen(h, ref pt)) return false;
    return Full(new Rectangle(pt.X, pt.Y, rc.r, rc.b), Screen.FromHandle(h).Bounds);
  }
  void Restore() {
    if (lowered == IntPtr.Zero) return;
    uint pid; Native.GetWindowThreadProcessId(lowered, out pid);
    if (pid == lowerPid && Native.IsPetHandle(lowered))
      Native.SetWindowPos(lowered, new IntPtr(-1), 0, 0, 0, 0, 0x4213);
    lowered = IntPtr.Zero;
  }
  public void Invalidate() { next = DateTime.MinValue; releaseAt = DateTime.MinValue; }
  public bool Check(DateTime now, IntPtr pet) {
    if (now < next) return quiet;
    next = now.AddMilliseconds(155);
    if (manual || Detect()) releaseAt = now.AddMilliseconds(450);
    quiet = now < releaseAt;
    if (!quiet) Restore();
    else if (Native.Pet(pet) && (Styles(pet, -20) & 8) != 0) {
      lowered = pet; Native.GetWindowThreadProcessId(pet, out lowerPid);
      Native.SetWindowPos(pet, new IntPtr(1), 0, 0, 0, 0, 0x4213);
    }
    return quiet;
  }
  public void Dispose() { Restore(); }
}

// Smooth C-infinity cozy ghost orbit around the pet (ZERO teleports, closer cozy spacing, real fluid slosh!)
class GhostOrbit {
  bool ready, posReady;
  double cx, cy;
  double smoothGx, smoothGy;
  double angle = -2.25;
  double bobPhase;
  double speedMult = 1.0;
  double lastX, lastVx;
  double sloshAngle, sloshVel;
  public double TiltDeg { get; private set; }
  public float SloshSlope { get { return (float)sloshAngle; } }
  public float AnimPhase { get { return (float)bobPhase; } }

  public void Reset() { ready = false; posReady = false; sloshAngle = 0; sloshVel = 0; lastVx = 0; }

  public Point Step(Rectangle pet, Rectangle area, int glassW, int glassH, double gapScale, bool circleMode, bool calm, double dt, float dpiScale) {
    double tx = pet.Left + pet.Width * 0.5;
    double ty = pet.Top + pet.Height * 0.5;
    if (!ready || Math.Abs(tx - cx) > pet.Width * 3.5 || Math.Abs(ty - cy) > pet.Height * 3.5) {
      cx = tx; cy = ty; ready = true; posReady = false;
    } else {
      double follow = 1.0 - Math.Exp(-10.5 * dt);
      cx += (tx - cx) * follow;
      cy += (ty - cy) * follow;
    }

    double targetSpeed = calm ? 0.06 : 1.0;
    speedMult += (targetSpeed - speedMult) * (1.0 - Math.Exp(-8.0 * dt));

    bobPhase += dt * (2.55 * (0.45 + 0.55 * speedMult));
    double bob = Math.Sin(bobPhase) * (2.4 * dpiScale);

    // Tighter, cozier clearance right outside the pet's sprite silhouette (gapScale: 0.01 / 0.055 / 0.12)
    double padGap = Math.Max(1.5, 2.0 * dpiScale);
    double rx = pet.Width * (0.46 + gapScale) + glassW * 0.48 + padGap;
    double ry = pet.Height * (0.46 + gapScale * 0.65) + glassH * 0.48 + padGap;

    double targetX, targetY;
    if (circleMode) {
      angle += dt * 0.74 * speedMult;
      if (angle > Math.PI * 2.0) angle -= Math.PI * 2.0;

      double bottomClear = area.Bottom - (cy + ry + glassH * 0.5 + 3);
      double open = Math.Max(0.0, Math.Min(1.0, bottomClear / Math.Max(1.0, ry * 1.15)));

      double c = Math.Cos(angle);
      double s = Math.Sin(angle);

      double effCx = cx;
      double minCx = area.Left + rx + glassW * 0.5 + 3;
      double maxCx = area.Right - rx - glassW * 0.5 - 3;
      if (minCx < maxCx) effCx = Math.Max(minCx, Math.Min(maxCx, effCx));

      double fullX = effCx + rx * c;
      double fullY = cy + ry * s;

      // Cozy smooth C-infinity arched halo right above her horns & beside her hair
      double ryHalo = Math.Max(7.0, 9.0 * dpiScale);
      double topBase = pet.Height * (0.46 + gapScale * 0.50) + glassH * 0.48 + ryHalo + Math.Max(2.0, 3.0 * dpiScale);
      double c2 = c * c;
      double c4 = c2 * c2;
      double haloX = effCx + rx * c;
      double haloY = cy - topBase * (1.0 - 0.52 * c4) + ryHalo * s;

      targetX = haloX + (fullX - haloX) * open;
      targetY = haloY + (fullY - haloY) * open + bob;
    } else {
      bool preferLeft = cx > area.Left + area.Width * 0.55;
      double side = preferLeft ? -1.0 : 1.0;
      targetX = cx + side * rx;
      targetY = cy - pet.Height * 0.20 + bob * 1.2;
    }

    targetX = Math.Max(area.Left + glassW * 0.5 + 3, Math.Min(area.Right - glassW * 0.5 - 3, targetX));
    targetY = Math.Max(area.Top + glassH * 0.5 + 3, Math.Min(area.Bottom - glassH * 0.5 - 3, targetY));

    if (!posReady) {
      smoothGx = targetX; smoothGy = targetY; lastX = targetX; lastVx = 0; posReady = true;
    } else {
      double posLerp = 1.0 - Math.Exp(-14.0 * dt);
      smoothGx += (targetX - smoothGx) * posLerp;
      smoothGy += (targetY - smoothGy) * posLerp;
    }

    double vx = dt > 0.001 ? (smoothGx - lastX) / dt : 0;
    double ax = dt > 0.001 ? (vx - lastVx) / dt : 0;
    ax = Math.Max(-800.0, Math.Min(800.0, ax));
    lastX = smoothGx; lastVx = vx;

    double targetTilt = Math.Max(-8.5, Math.Min(8.5, vx * 0.045));
    TiltDeg += (targetTilt - TiltDeg) * (1.0 - Math.Exp(-8.5 * dt));

    double targetSlope = -ax * 0.0040 - TiltDeg * 0.25 + Math.Sin(bobPhase * 1.7) * 0.55;
    targetSlope = Math.Max(-3.2, Math.Min(3.2, targetSlope));
    sloshVel += (targetSlope - sloshAngle) * 34.0 * dt - sloshVel * 3.8 * dt;
    sloshAngle += sloshVel * dt;
    sloshAngle = Math.Max(-3.5, Math.Min(3.5, sloshAngle));

    int px = Companion.Clamp((int)Math.Round(smoothGx - glassW * 0.5), area.Left + 3, area.Right - glassW - 3);
    int py = Companion.Clamp((int)Math.Round(smoothGy - glassH * 0.5), area.Top + 3, area.Bottom - glassH - 3);
    return new Point(px, py);
  }
}

class Companion : ApplicationContext {
  Layer ring = new Layer(), tip = new Layer();
  NotifyIcon tray = new NotifyIcon();
  System.Windows.Forms.Timer loop = new System.Windows.Forms.Timer();
  IntPtr pet;

  readonly UserPrefs prefs;
  Usage gptUsage = new Usage(), gemUsage = new Usage();
  string gptProblem = "正在查询额度…", gemProblem = null;
  DateTime nextGpt, nextGem, search, grace;
  DateTime lastFrame = DateTime.UtcNow, lastGlassPaint = DateTime.MinValue, lastCardPaint = DateTime.MinValue, lastZCheck = DateTime.MinValue, lastTrayAnim = DateTime.MinValue;
  Task<Usage> pendingGpt, pendingGem;
  bool gemAutoPaused; // Once Gemini fails once, stop auto-polling; manual refresh still works silently!

  bool dirty = true, hidden, hover, expired;
  Point pos;
  int glassW, glassH;
  int lastTipW;
  Native.LocationHandler handler;
  IntPtr hook;
  Rectangle lastRect, bounds;
  float scale = 1f;
  bool pendingMove;
  readonly PlayGuard guard = new PlayGuard();
  readonly GhostOrbit orbit = new GhostOrbit();
  bool placed, requested;
  double requestedSec = 3.5;
  Rectangle shownCard;
  float animClock;

  // Pre-rendered 8-frame animated bubbling 2/3-full shot glass tray icon (zero GDI leaks!)
  Icon[] trayFrames;
  int trayFrameIdx;

  void InitTrayIcons() {
    trayFrames = new Icon[8];
    for (int i = 0; i < 8; i++) {
      using (var bmp = Paint.IconFrame(32, i * (float)(Math.PI * 2.0 / 8.0))) {
        IntPtr h = bmp.GetHicon();
        try { trayFrames[i] = (Icon)Icon.FromHandle(h).Clone(); }
        finally { Native.DestroyIcon(h); }
      }
    }
    tray.Icon = trayFrames[0];
  }

  void Watch(IntPtr target) {
    if (hook != IntPtr.Zero) { Native.UnhookWinEvent(hook); hook = IntPtr.Zero; }
    pet = target; lastRect = Rectangle.Empty; dirty = true; orbit.Reset();
    if (target == IntPtr.Zero) return;
    uint pid; Native.GetWindowThreadProcessId(target, out pid);
    if (pid != 0) hook = Native.SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, handler, pid, 0, 0);
  }

  void Location(IntPtr hk, uint evt, IntPtr h, int obj, int child, uint thread, uint stamp) {
    if (pet != h || hk != hook || obj != 0 || child != 0 || hidden || guard.quiet || pendingMove || !ring.displayed) return;
    pendingMove = true;
    try {
      Native.R r;
      if (Native.GetWindowRect(h, out r) && r.r - r.l >= 12 && r.b - r.t >= 12 && r.l > -31000)
        lastRect = Rectangle.FromLTRB(r.l, r.t, r.r, r.b);
    } catch { dirty = true; } finally { pendingMove = false; }
  }

  public static int Clamp(int v, int a, int b) { return Math.Max(a, Math.Min(b, v)); }

  void ConfigureProxy() {
    string cur = GeminiQuota.LoadProxy();
    using (var dlg = new Form { Text = "设置 Gemini 查询代理", Size = new Size(390, 165), FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterScreen, MaximizeBox = false, MinimizeBox = false }) {
      var lbl = new Label { Text = "填写本地 HTTP/SOCKS5 代理（如 http://127.0.0.1:7897），留空跟随系统：", Left = 14, Top = 14, Width = 348, Height = 34 };
      var tb = new TextBox { Text = cur, Left = 14, Top = 52, Width = 344 };
      var ok = new Button { Text = "保存", DialogResult = DialogResult.OK, Left = 200, Top = 88, Width = 75 };
      var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, Left = 283, Top = 88, Width = 75 };
      dlg.Controls.AddRange(new Control[] { lbl, tb, ok, cancel });
      dlg.AcceptButton = ok; dlg.CancelButton = cancel;
      if (dlg.ShowDialog() == DialogResult.OK) {
        try { GeminiQuota.SaveProxy(tb.Text); TriggerManualGemini(); }
        catch { MessageBox.Show("保存代理设置失败。"); }
      }
    }
  }

  void TriggerManualGemini() {
    gemAutoPaused = false;
    nextGem = DateTime.MinValue;
  }

  public Companion() {
    prefs = UserPrefs.Load();
    handler = Location;
    var menu = new ContextMenuStrip();
    PlayGuard.Load();

    menu.Items.Add("显示余量", null, delegate { requested = true; requestedSec = prefs.showPopup ? 4.0 : 3.0; });
    menu.Items.Add("立即刷新 GPT", null, delegate { nextGpt = DateTime.MinValue; });
    menu.Items.Add("手动查询 Gemini", null, delegate { TriggerManualGemini(); });

    var cupMenu = new ToolStripMenuItem("酒杯与显示"); menu.Items.Add(cupMenu);
    var popItem = new ToolStripMenuItem("悬停打开记分板弹窗（关闭则杯旁飘字 3 秒）") { CheckOnClick = true, Checked = prefs.showPopup };
    popItem.CheckedChanged += delegate {
      prefs.showPopup = popItem.Checked; prefs.Save();
      tip.Off(); placed = false; dirty = true;
    };
    cupMenu.DropDownItems.Add(popItem);
    cupMenu.DropDownItems.Add(new ToolStripSeparator());

    var mOrbit = new ToolStripMenuItem("幽灵环绕") { Checked = prefs.circleMode };
    var mFloat = new ToolStripMenuItem("轻柔悬浮") { Checked = !prefs.circleMode };
    mOrbit.Click += delegate { prefs.circleMode = true; prefs.Save(); mOrbit.Checked = true; mFloat.Checked = false; dirty = true; };
    mFloat.Click += delegate { prefs.circleMode = false; prefs.Save(); mOrbit.Checked = false; mFloat.Checked = true; dirty = true; };
    cupMenu.DropDownItems.Add(mOrbit);
    cupMenu.DropDownItems.Add(mFloat);
    cupMenu.DropDownItems.Add(new ToolStripSeparator());

    foreach (var pair in new[] { Tuple.Create("半径 · 贴近", 0.01), Tuple.Create("半径 · 默认", 0.055), Tuple.Create("半径 · 稍远", 0.12) }) {
      var pCopy = pair;
      var item = new ToolStripMenuItem(pCopy.Item1) { Checked = Math.Abs(pCopy.Item2 - prefs.gap) < 0.005 };
      cupMenu.DropDownItems.Add(item);
      item.Click += delegate {
        foreach (ToolStripItem ti in cupMenu.DropDownItems) {
          var mi = ti as ToolStripMenuItem;
          if (mi != null && mi.Text.StartsWith("半径")) mi.Checked = mi == item;
        }
        prefs.gap = pCopy.Item2; prefs.Save(); dirty = true;
      };
    }
    cupMenu.DropDownItems.Add(new ToolStripSeparator());
    var big = new ToolStripMenuItem("放大酒杯") { CheckOnClick = true, Checked = prefs.large };
    big.CheckedChanged += delegate { prefs.large = big.Checked; prefs.Save(); dirty = true; };
    cupMenu.DropDownItems.Add(big);

    var moreMenu = new ToolStripMenuItem("更多设置"); menu.Items.Add(moreMenu);
    var brightMenu = new ToolStripMenuItem("桌宠亮度"); moreMenu.DropDownItems.Add(brightMenu);
    int curTarget = Together.LoadTargetBrightness();
    foreach (var bp in new[] {
      Tuple.Create("100% · 实机校色原色（推荐）", 100),
      Tuple.Create("110% · 稍亮", 110),
      Tuple.Create("124% · 柔和提亮", 124)
    }) {
      var bpCopy = bp;
      var item = new ToolStripMenuItem(bpCopy.Item1) { Checked = bpCopy.Item2 == curTarget };
      brightMenu.DropDownItems.Add(item);
      item.Click += delegate {
        foreach (ToolStripMenuItem it in brightMenu.DropDownItems) it.Checked = it == item;
        Together.SaveTargetBrightness(bpCopy.Item2);
        if (Together.Active()) {
          MessageBox.Show("已设定桌宠目标亮度为 " + bpCopy.Item2 + "%，下次重启桌宠生效。", "TipsyWisp");
        } else {
          try { Together.ApplyBrightnessNow(bpCopy.Item2); } catch { }
        }
      };
    }
    var mode = new ToolStripMenuItem("游戏模式 · 手动保持") { CheckOnClick = true };
    mode.CheckedChanged += delegate { guard.manual = mode.Checked; guard.Invalidate(); };
    moreMenu.DropDownItems.Add(mode);
    moreMenu.DropDownItems.Add("添加窗口化游戏…", null, delegate {
      using (var picker = new OpenFileDialog { Title = "选择游戏主程序（只记录文件名，不会运行）", Filter = "Windows 程序|*.exe" }) {
        if (picker.ShowDialog() == DialogResult.OK) {
          try { PlayGuard.Add(picker.FileName); guard.Invalidate(); } catch { }
        }
      }
    });
    moreMenu.DropDownItems.Add(new ToolStripSeparator());
    var bindGpt = new ToolStripMenuItem("随 ChatGPT 启动自动拉起") { CheckOnClick = true, Checked = GptBinder.IsEnabled() };
    bindGpt.CheckedChanged += delegate {
      try { GptBinder.SetEnabled(bindGpt.Checked); }
      catch { MessageBox.Show("更新开机/随 GPT 启动绑定失败。", "TipsyWisp"); }
    };
    moreMenu.DropDownItems.Add(bindGpt);
    moreMenu.DropDownItems.Add("设置 Gemini 代理…", null, delegate { ConfigureProxy(); });
    moreMenu.DropDownItems.Add("打开 GPT 官网用量页", null, delegate { try { Process.Start(new ProcessStartInfo("https://chatgpt.com/codex/settings/usage") { UseShellExecute = true }); } catch { } });

    menu.Items.Add(new ToolStripSeparator());
    var hide = menu.Items.Add("暂时隐藏") as ToolStripMenuItem;
    hide.CheckOnClick = true; hide.CheckedChanged += delegate { hidden = hide.Checked; };
    menu.Items.Add("仅退出酒杯", null, delegate { ExitThread(); });

    tray.ContextMenuStrip = menu; InitTrayIcons(); tray.Text = "TipsyWisp · 等待桌宠"; tray.Visible = true;
    tray.DoubleClick += delegate { requested = true; requestedSec = prefs.showPopup ? 4.0 : 3.0; nextGpt = DateTime.MinValue; TriggerManualGemini(); };
    if (GptBinder.IsEnabled()) GptBinder.EnsureWatcherRunning(GptBinder.ExePath());
    loop.Interval = 16; loop.Tick += delegate { Tick(); }; loop.Start();
  }

  void UpdateUsage(DateTime now) {
    // 1. GPT (Codex): automatic every 3 minutes (unchanged!)
    if (pendingGpt != null && pendingGpt.IsCompleted) {
      Usage result = pendingGpt.Result; pendingGpt = null;
      if (result.error == null) { gptUsage = result; gptProblem = null; }
      else gptProblem = result.error;
      nextGpt = now.AddMinutes(1); dirty = true;
      foreach (var l in new[] { gptUsage.five, gptUsage.week }) if (l != null && l.reset > 0) {
        var deadline = DateTimeOffset.FromUnixTimeSeconds(l.reset).UtcDateTime.AddSeconds(3);
        if (deadline > now && deadline < nextGpt) nextGpt = deadline;
      }
    }
    bool past = (gptUsage.five != null && !gptUsage.five.Valid) || (gptUsage.week != null && !gptUsage.week.Valid)
             || (gemUsage.five != null && !gemUsage.five.Valid) || (gemUsage.week != null && !gemUsage.week.Valid);
    if (expired != past) { expired = past; dirty = true; }
    if (pendingGpt == null && now >= nextGpt) {
      if (gptUsage.checkedAt != default(DateTime) && now.AddHours(8) - gptUsage.checkedAt > TimeSpan.FromMinutes(2))
        gptProblem = "正在刷新…";
      pendingGpt = Task.Run(new Func<Usage>(CodexQuota.Fetch)); dirty = true;
    }

    // 2. Gemini: tries once; if it fails, stops automatic polling until user triggers manually (silent!)
    if (pendingGem != null && pendingGem.IsCompleted) {
      Usage result = pendingGem.Result; pendingGem = null;
      if (result.error == null) {
        gemUsage = result; gemProblem = null; gemAutoPaused = false;
        nextGem = now.AddMinutes(3);
        foreach (var l in new[] { gemUsage.five, gemUsage.week }) if (l != null && l.reset > 0) {
          var deadline = DateTimeOffset.FromUnixTimeSeconds(l.reset).UtcDateTime.AddSeconds(3);
          if (deadline > now && deadline < nextGem) nextGem = deadline;
        }
      } else {
        gemProblem = result.error;
        gemAutoPaused = true;
        nextGem = DateTime.MaxValue; // Stop auto-querying after failure!
      }
      dirty = true;
    }
    if (!gemAutoPaused && pendingGem == null && now >= nextGem) {
      pendingGem = Task.Run(new Func<Usage>(GeminiQuota.Fetch));
    }
  }

  DateTime waitUntil = DateTime.UtcNow.AddSeconds(40);
  bool seen;
  bool wasInsideCard;

  public static bool Hold(DateTime now, bool trigger, double holdSeconds, bool opened, bool inside, ref bool prevInside, ref DateTime until) {
    if (trigger) until = now.AddSeconds(holdSeconds);
    if (prevInside && !inside && now >= until) until = now.AddMilliseconds(350);
    prevInside = inside;
    return trigger || (opened && (now < until || inside));
  }

  void UpdateTrayText() {
    string gStr = gptProblem != null ? "GPT 待刷新" : ("GPT " + Paint.Percent(gptUsage.five) + "/" + Paint.Percent(gptUsage.week));
    string mStr = (gemUsage.five != null || gemUsage.week != null)
      ? (" · Gem " + Paint.Percent(gemUsage.five) + "/" + Paint.Percent(gemUsage.week))
      : "";
    string full = "TipsyWisp · " + gStr + mStr;
    tray.Text = full.Length > 63 ? full.Substring(0, 63) : full;
  }

  void Tick() {
    var now = DateTime.UtcNow;
    double dt = Math.Max(0.004, Math.Min(0.08, (now - lastFrame).TotalSeconds));
    lastFrame = now;

    // Animate the 2/3-full bubbling shot glass icon in the system tray!
    if (trayFrames != null && (now - lastTrayAnim).TotalMilliseconds >= 260) {
      lastTrayAnim = now;
      trayFrameIdx = (trayFrameIdx + 1) % trayFrames.Length;
      tray.Icon = trayFrames[trayFrameIdx];
    }

    if (now >= search) {
      if (!Native.Pet(pet)) Watch(Native.Find());
      if (pet != IntPtr.Zero || Together.Active()) {
        seen = true; waitUntil = now.AddSeconds(3);
      } else if (now >= waitUntil) {
        if (!seen) MessageBox.Show("还没检测到桌宠窗口。请确认桌宠能正常启动，再重新打开 TipsyWisp。", "TipsyWisp");
        ExitThread(); return;
      }
      search = now.AddMilliseconds(pet == IntPtr.Zero ? 750 : 800);
    }

    bool blocked = guard.Check(now, pet);
    if (blocked) { requested = false; tip.Off(); hover = false; placed = false; }

    Native.R w;
    if (blocked || hidden || pet == IntPtr.Zero || !Native.IsWindowVisible(pet) || Native.IsIconic(pet) || !Native.GetWindowRect(pet, out w) || w.r - w.l < 12 || w.b - w.t < 12) {
      if (ring.displayed) {
        ring.Off(); tip.Off(); hover = false; dirty = true;
        tray.Text = blocked ? "TipsyWisp · 全屏暂停" : "TipsyWisp · 已隐藏";
      }
      if (loop.Interval != 350) loop.Interval = 350;
      return;
    }

    if (loop.Interval != 16) loop.Interval = 16;
    UpdateUsage(now);

    var r = Rectangle.FromLTRB(w.l, w.t, w.r, w.b);
    if (bounds.IsEmpty || !bounds.Contains(r.Left + r.Width / 2, r.Top + r.Height / 2)) {
      var b = Screen.FromRectangle(r).Bounds;
      if (b != bounds) { bounds = b; dirty = true; }
    }
    if (!bounds.IntersectsWith(r)) { ring.Off(); tip.Off(); hover = false; dirty = true; return; }
    lastRect = r;

    scale = Math.Max(1f, Native.GetDpiForWindow(pet) / 96f);
    int gw = (int)Math.Round((prefs.large ? 35 : 27) * scale);
    int gh = (int)Math.Round(gw * (66.0 / 56.0));
    if (glassW != gw || glassH != gh) { glassW = gw; glassH = gh; dirty = true; }

    Point mouse = Cursor.Position;
    int prevCx = pos.X + glassW / 2, prevCy = pos.Y + glassH / 2;
    int nearDx = mouse.X - prevCx, nearDy = mouse.Y - prevCy;
    int hitR = Math.Max(glassW, glassH) / 2 + (int)(6 * scale);
    bool over = ring.displayed && (nearDx * nearDx + nearDy * nearDy <= hitR * hitR);
    bool nearSlow = ring.displayed && (nearDx * nearDx + nearDy * nearDy <= (hitR + (int)(16 * scale)) * (hitR + (int)(16 * scale)));

    pos = orbit.Step(r, bounds, glassW, glassH, prefs.gap, prefs.circleMode, over || nearSlow || (hover && prefs.showPopup), dt, scale);

    bool needTop = !ring.displayed;
    if (!needTop && (now - lastZCheck).TotalMilliseconds >= 350) {
      lastZCheck = now;
      if (!Native.IsAbove(ring.Handle, pet)) needTop = true;
    }

    bool animRepaint = (now - lastGlassPaint).TotalMilliseconds >= 33;
    if (dirty || !ring.displayed || animRepaint) {
      using (var img = Paint.ShotGlass(gptUsage, gptProblem != null, glassW, glassH, (float)orbit.TiltDeg, orbit.SloshSlope, orbit.AnimPhase, true, true))
        ring.Put(pos, img, needTop);
      lastGlassPaint = now;
      if (dirty) UpdateTrayText();
    } else {
      ring.Put(pos, null, needTop);
    }

    int dx = mouse.X - (pos.X + glassW / 2), dy = mouse.Y - (pos.Y + glassH / 2);
    over = dx * dx + dy * dy <= hitR * hitR;

    bool wasOpen = hover;
    double holdSec = requested ? requestedSec : (prefs.showPopup ? 3.5 : 3.0);
    bool keepInside = prefs.showPopup && placed && shownCard.Contains(mouse);
    hover = Hold(now, over || requested, holdSec, hover, keepInside, ref wasInsideCard, ref grace);
    if (!wasOpen && hover) placed = false;
    requested = false;

    if (hover) {
      animClock += (float)dt;
      if (prefs.showPopup) {
        // Bottom-left 3-eyed goat-skull gothic scoreboard
        bool cardAnim = (now - lastCardPaint).TotalMilliseconds >= 65;
        if (!tip.displayed || dirty || lastTipW != glassW || !placed || cardAnim) {
          var area = Screen.PrimaryScreen.WorkingArea;
          float cardScale = Math.Min(scale, Math.Min((area.Width - 24) / 262f, (area.Height - 24) / 186f));
          using (var card = Paint.Card(gptUsage, gptProblem, gemUsage, gemProblem, Math.Max(0.55f, cardScale), animClock)) {
            int pad = Math.Max(10, (int)Math.Round(14 * scale));
            Point pt = new Point(area.Left + pad, area.Bottom - card.Height - pad);
            shownCard = new Rectangle(pt, card.Size); placed = true;
            tip.Put(shownCard.Location, card, !tip.displayed); lastTipW = glassW;
            lastCardPaint = now;
          }
        }
      } else {
        // Frameless serif text following right beside the shot glass for 3 seconds!
        bool needDraw = !tip.displayed || dirty || lastTipW != glassW || !placed;
        var area = Screen.FromRectangle(r).WorkingArea;
        if (needDraw) {
          using (var lbl = Paint.InlineLabel(gptUsage, gptProblem, gemUsage, gemProblem, scale)) {
            Point pt = InlinePos(pos, glassW, glassH, lbl.Size, area);
            shownCard = new Rectangle(pt, lbl.Size); placed = true;
            tip.Put(pt, lbl, !tip.displayed); lastTipW = glassW;
          }
        } else {
          Point pt = InlinePos(pos, glassW, glassH, shownCard.Size, area);
          if (pt != shownCard.Location) {
            shownCard = new Rectangle(pt, shownCard.Size);
            tip.Put(pt, null, false);
          }
        }
      }
    } else {
      tip.Off(); placed = false; wasInsideCard = false;
    }
    dirty = false;
  }

  static Point InlinePos(Point glassPos, int gw, int gh, Size lblSize, Rectangle area) {
    int gapX = 4;
    int x = glassPos.X + gw + gapX;
    if (x + lblSize.Width > area.Right - 4) x = glassPos.X - lblSize.Width - gapX;
    x = Clamp(x, area.Left + 4, area.Right - lblSize.Width - 4);
    int y = Clamp(glassPos.Y + (gh - lblSize.Height) / 2, area.Top + 4, area.Bottom - lblSize.Height - 4);
    return new Point(x, y);
  }

  protected override void ExitThreadCore() {
    loop.Stop(); guard.Dispose(); Watch(IntPtr.Zero); loop.Dispose();
    tray.Visible = false; tray.Dispose();
    if (trayFrames != null) foreach (var ic in trayFrames) if (ic != null) ic.Dispose();
    ring.Dispose(); tip.Dispose();
    base.ExitThreadCore();
  }
}

static class Together {
  public const string OriginalName = "pukeygoddess-pet-win-x64-standalone.exe";
  const string originalHash = "4BD39CE5E9FDFBEDC6D2C1AAA7B34B9EF6E08F956F16D368D2DA6B9C7DBD0931";
  static readonly string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  static readonly string home = Path.Combine(root, "TipsyWisp");
  static readonly string config = Path.Combine(root, "pukeygoddess-pet", "settings.json");
  static readonly string link = Path.Combine(home, "selected.txt");
  static readonly string marker = Path.Combine(home, "display-v6-mauve.txt");
  static readonly string brightPref = Path.Combine(home, "target-brightness.txt");
  public const int DefaultTarget = 100;

  public static int LoadTargetBrightness() {
    try {
      int v;
      if (File.Exists(brightPref) && Int32.TryParse(File.ReadAllText(brightPref).Trim(), out v) && v >= 80 && v <= 200)
        return v;
    } catch { }
    return DefaultTarget;
  }
  public static void SaveTargetBrightness(int pct) {
    try {
      Directory.CreateDirectory(home);
      File.WriteAllText(brightPref, pct.ToString(), new UTF8Encoding(false));
      if (File.Exists(marker)) File.Delete(marker);
    } catch { }
  }
  public static void ApplyBrightnessNow(int pct) { Prepare(config, marker, pct, true); }

  public static bool Active() {
    bool found = false;
    Native.EnumWindows(delegate(IntPtr h, IntPtr ignored) {
      var s = new StringBuilder(256);
      Native.GetClassName(h, s, 256);
      if (!s.ToString().StartsWith("HwndWrapper[pukeygoddess-pet;", StringComparison.OrdinalIgnoreCase)) return true;
      Native.GetWindowText(h, s, 256);
      found = s.ToString() == "pukeygoddess-pet" || s.ToString() == "FxePetTrayHost";
      return !found;
    }, IntPtr.Zero);
    return found;
  }
  public static string Digest(string path) {
    using (var f = File.OpenRead(path))
    using (var sha = System.Security.Cryptography.SHA256.Create())
      return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
  }
  public static string Downloads() {
    string folder = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders",
       "{374DE290-123F-4565-9164-39C4925E467B}", null) as string;
    if (String.IsNullOrEmpty(folder)) folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    return Path.Combine(Environment.ExpandEnvironmentVariables(folder), OriginalName);
  }
  public static string Locate() {
    string bundledColorPet = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PetColor", "pukeygoddess-pet.exe");
    if (File.Exists(bundledColorPet)) return bundledColorPet;

    string selected = null, approved = null;
    if (File.Exists(link)) {
      string[] a = File.ReadAllLines(link);
      if (a.Length == 2) { selected = a[0]; approved = a[1]; }
    }
    string changed = null;
    foreach (string path in new[] { selected, Downloads(), Path.Combine(AppDomain.CurrentDomain.BaseDirectory, OriginalName) }) {
      if (String.IsNullOrWhiteSpace(path) || !File.Exists(path) || !Path.GetFileName(path).StartsWith("pukeygoddess-pet", StringComparison.OrdinalIgnoreCase) || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
      string hash = Digest(path);
      if (hash == originalHash || (path == selected && hash == approved)) return path;
      changed = path;
    }
    using (var dialog = new OpenFileDialog()) {
      dialog.Title = "请选择桌宠程序";
      dialog.Filter = "桌宠程序|pukeygoddess-pet*.exe";
      dialog.CheckFileExists = true;
      if (changed != null) dialog.FileName = changed;
      if (dialog.ShowDialog() != DialogResult.OK) return null;
      var path = dialog.FileName;
      if (!Path.GetFileName(path).StartsWith("pukeygoddess-pet", StringComparison.OrdinalIgnoreCase) || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
      var hash = Digest(path);
      Directory.CreateDirectory(home); File.WriteAllLines(link, new[] { path, hash });
      return path;
    }
  }

  public static string Brighter(string json, int target, bool forceExact) {
    var js = new JavaScriptSerializer();
    var obj = js.DeserializeObject(json) as Obj;
    if (obj == null) throw new InvalidDataException("配置文件格式无法识别。");
    string key = "PetBrightnessPercent";
    foreach (string k in obj.Keys) if (String.Equals(k, key, StringComparison.OrdinalIgnoreCase)) { key = k; break; }
    string output = json;
    if (obj.ContainsKey(key)) {
      var rx = new Regex("(\"" + key + @"""\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)(?=\s*[,}])");
      var hits = rx.Matches(json);
      if (hits.Count != 1) throw new InvalidDataException("亮度字段不是单一数值。");
      double existing = Convert.ToDouble(obj[key]);
      if (!forceExact && existing >= target) return json;
      if (Math.Abs(existing - target) < 0.01) return json;
      var n = hits[0].Groups[2]; output = json.Remove(n.Index, n.Length).Insert(n.Index, target.ToString());
    } else {
      output = json.Insert(json.IndexOf('{') + 1, "\r\n  \"PetBrightnessPercent\": " + target + (obj.Count == 0 ? "" : ","));
    }
    return output;
  }
  public static string FullscreenPreference(string json) {
    var js = new JavaScriptSerializer();
    Obj obj = js.DeserializeObject(json) as Obj;
    if (obj == null) throw new InvalidDataException("无法读取桌宠配置。");
    string key = "HideOnFullscreen";
    foreach (string k in obj.Keys) if (String.Equals(k, key, StringComparison.OrdinalIgnoreCase)) { key = k; break; }
    if (obj.ContainsKey(key)) {
      var rx = new Regex("(\"" + key + @"""\s*:\s*)(true|false)(?=\s*[,}])");
      var hits = rx.Matches(json);
      if (hits.Count != 1) return json;
      var n = hits[0].Groups[2];
      return json.Remove(n.Index, n.Length).Insert(n.Index, "true");
    }
    return json.Insert(json.IndexOf('{') + 1, "\r\n  \"HideOnFullscreen\": true" + (obj.Count == 0 ? "" : ","));
  }
  public static void Prepare(string file, string once, int target, bool forceExact) {
    if (!forceExact && File.Exists(once) && File.Exists(file)) return;
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    Directory.CreateDirectory(Path.GetDirectoryName(once));
    bool existed = File.Exists(file);
    string old = existed ? File.ReadAllText(file, new UTF8Encoding(false, true)) : "{}";
    string next = FullscreenPreference(Brighter(old, target, forceExact));
    if (next != old) {
      string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
      try {
        File.WriteAllText(tmp, next, new UTF8Encoding(false));
        if (existed) {
          string bak = Path.Combine(Path.GetDirectoryName(once), "settings-before-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".json");
          File.Replace(tmp, file, bak);
        } else File.Move(tmp, file);
      } finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    File.WriteAllText(once, "Brightness preference (" + target + "%) applied.");
  }
  public static bool Start() {
    int target = LoadTargetBrightness();
    if (Active()) return true;
    string path = Locate(); if (path == null) return false;
    try { Prepare(config, marker, target, true); } catch { }
    if (Active()) return true;
    using (var launched = Process.Start(new ProcessStartInfo(path) { WorkingDirectory = Path.GetDirectoryName(path), UseShellExecute = true })) {
      return launched != null;
    }
  }
}

// Lightweight background binder: watches for ChatGPT / Codex desktop app launch and auto-starts TipsyWisp + pet!
static class GptBinder {
  const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
  const string RunValueName = "TipsyWispWatcher";
  const string WatcherMutex = @"Local\TipsyWisp_GptWatcher_92E1C4";
  const string AppMutex = @"Local\RoseTogether_A8A31DA9";
  static readonly string stopFlag = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TipsyWisp", "stop-watcher.flag");

  public static string ExePath() { return Process.GetCurrentProcess().MainModule.FileName; }

  public static bool IsEnabled() {
    try {
      using (var k = Registry.CurrentUser.OpenSubKey(RunKeyPath)) {
        string v = k == null ? null : k.GetValue(RunValueName) as string;
        return !String.IsNullOrWhiteSpace(v);
      }
    } catch { return false; }
  }

  public static void SetEnabled(bool enable) {
    Directory.CreateDirectory(Path.GetDirectoryName(stopFlag));
    using (var k = Registry.CurrentUser.OpenSubKey(RunKeyPath, true)) {
      if (enable) {
        if (File.Exists(stopFlag)) File.Delete(stopFlag);
        string exe = ExePath();
        k.SetValue(RunValueName, "\"" + exe + "\" --watch-gpt");
        EnsureWatcherRunning(exe);
      } else {
        k.DeleteValue(RunValueName, false);
        File.WriteAllText(stopFlag, "stop");
      }
    }
  }

  public static void EnsureWatcherRunning(string exe) {
    try {
      Mutex existing;
      if (Mutex.TryOpenExisting(WatcherMutex, out existing)) { existing.Dispose(); return; }
      Process.Start(new ProcessStartInfo(exe, "--watch-gpt") {
        WorkingDirectory = Path.GetDirectoryName(exe),
        UseShellExecute = true
      });
    } catch { }
  }

  static bool IsGptGuiRunning() {
    foreach (string name in new[] { "ChatGPT", "Codex" }) {
      try {
        foreach (var p in Process.GetProcessesByName(name)) {
          try {
            // Only match a visible desktop GUI window (handles tray-minimize AND ignores codex.exe app-server!)
            if (p.MainWindowHandle != IntPtr.Zero && Native.IsWindowVisible(p.MainWindowHandle)) return true;
          } catch { } finally { p.Dispose(); }
        }
      } catch { }
    }
    return false;
  }

  static bool IsTipsyRunning() {
    try {
      Mutex m;
      if (Mutex.TryOpenExisting(AppMutex, out m)) { m.Dispose(); return true; }
    } catch { }
    return false;
  }

  public static void RunWatchLoop() {
    bool sole;
    using (var m = new Mutex(true, WatcherMutex, out sole)) {
      if (!sole) return;
      string exe = ExePath();
      bool wasGptUp = IsGptGuiRunning();
      // If GPT is already running at login and TipsyWisp isn't up yet, launch once
      if (wasGptUp && !IsTipsyRunning()) {
        try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true }); } catch { }
      }
      while (!File.Exists(stopFlag)) {
        Thread.Sleep(2500);
        if (File.Exists(stopFlag)) break;
        bool nowUp = IsGptGuiRunning();
        if (nowUp && !wasGptUp) {
          if (!IsTipsyRunning()) {
            try { Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true }); } catch { }
          }
        }
        wasGptUp = nowUp;
      }
    }
  }
}

static class Program {
  static void RenderPreview(string outPath) {
    long t5 = DateTimeOffset.UtcNow.AddHours(3).AddMinutes(18).ToUnixTimeSeconds();
    long tw = DateTimeOffset.UtcNow.AddDays(5).AddHours(2).ToUnixTimeSeconds();
    var sampleGpt = new Usage {
      checkedAt = DateTime.UtcNow.AddHours(8),
      five = new WindowLimit { left = 67, reset = t5 },
      week = new WindowLimit { left = 84, reset = tw }
    };
    var sampleGem = new Usage {
      checkedAt = DateTime.UtcNow.AddHours(8),
      five = new WindowLimit { left = 98, reset = DateTimeOffset.UtcNow.AddHours(4).AddMinutes(40).ToUnixTimeSeconds() },
      week = new WindowLimit { left = 94, reset = DateTimeOffset.UtcNow.AddDays(6).ToUnixTimeSeconds() }
    };
    using (var canvas = new Bitmap(760, 420, PixelFormat.Format32bppArgb))
    using (var g = Graphics.FromImage(canvas)) {
      g.SmoothingMode = SmoothingMode.AntiAlias;
      g.Clear(Paint.C("#140B10"));
      using (var topBg = new LinearGradientBrush(new Point(0, 0), new Point(760, 315), Paint.C("#27131E"), Paint.C("#140B10")))
        g.FillRectangle(topBg, 0, 0, 760, 315);
      using (var botBg = new SolidBrush(Paint.C("#1C151B")))
        g.FillRectangle(botBg, 0, 315, 760, 105);

      // 2/3-full bubbling icon hero + inline label demo
      using (var hero = Paint.IconFrame(140, 1.15f))
        g.DrawImage(hero, 32, 62);
      using (var inlineDemo = Paint.InlineLabel(sampleGpt, null, null, null, 1.35f))
        g.DrawImage(inlineDemo, 38, 224);

      // Scoreboard preview
      using (var card = Paint.Card(sampleGpt, null, sampleGem, null, 1.50f, 1.2f))
        g.DrawImage(card, 275, 18);

      // Strip of animated icon frames (2/3 full bubbling)
      for (int i = 0; i < 6; i++) {
        using (var fr = Paint.IconFrame(62, i * 0.9f))
          g.DrawImage(fr, 62 + i * 114, 336);
      }
      canvas.Save(outPath, ImageFormat.Png);
    }
  }

  [STAThread] static void Main(string[] args) {
    if (args != null && args.Length >= 1 && args[0] == "--watch-gpt") {
      GptBinder.RunWatchLoop();
      return;
    }
    if (args != null && args.Length >= 1 && args[0] == "--bind-gpt") {
      GptBinder.SetEnabled(true);
      return;
    }
    if (args != null && args.Length >= 2 && args[0] == "--make-ico") {
      IcoWriter.Save(args[1], new[] { 16, 32, 48, 64, 128, 256 });
      return;
    }
    if (args != null && args.Length >= 2 && args[0] == "--preview") {
      RenderPreview(args[1]);
      return;
    }
    Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
    Application.EnableVisualStyles();
    bool sole;
    using (var single = new Mutex(true, @"Local\RoseTogether_A8A31DA9", out sole)) {
      if (!sole) { MessageBox.Show("TipsyWisp 已经在运行中。", "TipsyWisp"); return; }
      using (var shared = new Mutex(false, @"Local\PetQuota_3B670154")) {
        for (;;) {
          try { if (shared.WaitOne(350)) break; } catch (AbandonedMutexException) { break; }
          if (MessageBox.Show("旧版酒杯仍在运行，请先退出后再点「重试」。", "TipsyWisp", MessageBoxButtons.RetryCancel, MessageBoxIcon.Information) != DialogResult.Retry) return;
        }
        try {
          if (Together.Start()) Application.Run(new Companion());
        } catch (Exception ex) { MessageBox.Show("启动失败。\n" + ex.Message, "TipsyWisp", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { shared.ReleaseMutex(); }
      }
    }
  }
}

