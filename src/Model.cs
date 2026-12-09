using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DeskNote
{
    internal static class AppInfo
    {
        public const string Title = "桌面备忘录";
        public const string AppId = "DeskNote";
    }

    [DataContract]
    public class Memo
    {
        [DataMember(Order = 1)] public string Id = "";
        [DataMember(Order = 2)] public string Content = "";
        [DataMember(Order = 3)] public string Kind = "工作";
        [DataMember(Order = 4)] public int Importance = 1;
        [DataMember(Order = 5)] public DateTime? Due = null;
        [DataMember(Order = 6)] public bool Done = false;
        [DataMember(Order = 7)] public DateTime Created = DateTime.Now;
        [DataMember(Order = 8)] public DateTime Updated = DateTime.Now;
        [DataMember(Order = 9)] public bool Notified = false;

        public bool IsOverdue
        {
            get { return !Done && Due.HasValue && Due.Value < DateTime.Now; }
        }
    }

    [DataContract]
    public class AppSettings
    {
        [DataMember(Order = 1)] public int X = int.MinValue;
        [DataMember(Order = 2)] public int Y = int.MinValue;
        [DataMember(Order = 3)] public int W = 0;
        [DataMember(Order = 4)] public int H = 0;
        [DataMember(Order = 5)] public bool TopMost = false;
        [DataMember(Order = 6)] public string LastKind = "工作";
        [DataMember(Order = 7)] public bool TrayTipShown = false;
        [DataMember(Order = 8)] public float Opacity = 0.78f;
        [DataMember(Order = 9)] public float FontPt = 10f;
        [DataMember(Order = 10)] public bool ShowDone = false;
        [DataMember(Order = 11)] public bool Visible = true;
        [DataMember(Order = 12)] public int Version = 2;

        /// <summary>
        /// DataContract 反序列化不会执行字段初始化器，老版本 settings.json 缺字段时会得到 0，
        /// 这里统一做一次迁移与合法性兜底。
        /// </summary>
        public void Sanitize()
        {
            if (Version < 2)
            {
                Visible = true;
                ShowDone = false;
                Version = 2;
            }
            if (Opacity < 0.3f || Opacity > 1f) Opacity = 0.78f;
            if (FontPt < 8f || FontPt > 18f) FontPt = 10f;
            if (W < 0) W = 0;
            if (H < 0) H = 0;
        }
    }

    internal class Store
    {
        public List<Memo> Memos = new List<Memo>();
        public AppSettings Settings = new AppSettings();
        public bool IsNew = false;
        public string DataDir = "";

        public string MemosFile { get { return Path.Combine(DataDir, "memos.json"); } }
        public string SettingsFile { get { return Path.Combine(DataDir, "settings.json"); } }

        public static Store Load()
        {
            Store st = new Store();
            string exeDir = "";
            try { exeDir = Path.GetDirectoryName(Application.ExecutablePath); } catch { }
            string dir = Path.Combine(exeDir, "data");
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".probe");
                File.WriteAllText(probe, "1");
                File.Delete(probe);
            }
            catch
            {
                dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DeskNote");
                try { Directory.CreateDirectory(dir); } catch { }
            }

            st.DataDir = dir;
            st.IsNew = !File.Exists(Path.Combine(dir, "memos.json"));
            List<Memo> memos = ReadJson<List<Memo>>(Path.Combine(dir, "memos.json"));
            if (memos != null) st.Memos = memos;
            AppSettings settings = ReadJson<AppSettings>(Path.Combine(dir, "settings.json"));
            if (settings != null) st.Settings = settings;
            st.Settings.Sanitize();
            return st;
        }

        public void Save()
        {
            try
            {
                WriteJson(MemosFile, Memos);
                WriteJson(SettingsFile, Settings);
            }
            catch { }
        }

        private static T ReadJson<T>(string path) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                string text = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(text)) return null;
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(text)))
                {
                    var ser = new DataContractJsonSerializer(typeof(T));
                    return ser.ReadObject(ms) as T;
                }
            }
            catch
            {
                try
                {
                    string bak = path + ".broken";
                    if (File.Exists(path)) File.Copy(path, bak, true);
                }
                catch { }
                return null;
            }
        }

        private static void WriteJson<T>(string path, T value)
        {
            string tmp = path + ".tmp";
            using (var ms = new MemoryStream())
            {
                var ser = new DataContractJsonSerializer(typeof(T));
                ser.WriteObject(ms, value);
                string text = Encoding.UTF8.GetString(ms.ToArray());
                var sb = new StringBuilder(text.Length + 8);
                sb.Append(text);
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            }
            if (File.Exists(path)) File.Copy(path, path + ".bak", true);
            File.Copy(tmp, path, true);
            File.Delete(tmp);
        }
    }

    internal static class Autostart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "DeskNote";

        /// <summary>最近一次设置失败的原因（给用户看的诊断信息）。</summary>
        public static string LastError = "";

        public static string StartupShortcutPath
        {
            get
            {
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                return Path.Combine(dir, "桌面备忘录.lnk");
            }
        }

        public static string RunValue()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return "";
                    return (k.GetValue(ValueName) as string) ?? "";
                }
            }
            catch { return ""; }
        }

        public static bool IsEnabled()
        {
            return !string.IsNullOrEmpty(RunValue()) || File.Exists(StartupShortcutPath);
        }

        public static bool Set(bool on)
        {
            return Set(on, null);
        }

        public static bool Set(bool on, string exePath)
        {
            LastError = "";
            string exe = string.IsNullOrEmpty(exePath) ? Application.ExecutablePath : exePath;

            if (!on)
            {
                bool ok = true;
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                    {
                        if (k != null) k.DeleteValue(ValueName, false);
                    }
                }
                catch (Exception ex)
                {
                    ok = false;
                    LastError = ex.GetType().Name + ": " + ex.Message;
                }
                TryDeleteShortcut();
                return ok;
            }

            // 方案一：注册表启动项
            bool viaRegistry = false;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k != null) k.SetValue(ValueName, "\"" + exe + "\"");
                }
                viaRegistry = !string.IsNullOrEmpty(RunValue());
                if (!viaRegistry) LastError = "注册表写入后读回为空";
            }
            catch (Exception ex)
            {
                LastError = ex.GetType().Name + ": " + ex.Message;
            }

            if (viaRegistry)
            {
                TryDeleteShortcut();
                Log("registry ok -> " + exe);
                return true;
            }

            // 方案二：启动文件夹快捷方式（部分安全软件只锁 Run 键）
            try
            {
                if (CreateShortcut(StartupShortcutPath, exe))
                {
                    Log("startup-folder ok -> " + exe);
                    return true;
                }
                LastError += " | 启动文件夹快捷方式创建失败";
            }
            catch (Exception ex)
            {
                LastError += " | " + ex.GetType().Name + ": " + ex.Message;
            }

            Log("failed: " + LastError);
            return false;
        }

        public static bool CreateShortcut(string lnkPath, string target)
        {
            if (string.IsNullOrEmpty(lnkPath) || string.IsNullOrEmpty(target)) return false;
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return false;

            object shell = Activator.CreateInstance(shellType);
            object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type sct = sc.GetType();
            sct.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            sct.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
            sct.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            sct.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { AppInfo.Title });
            sct.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, new object[] { });
            return File.Exists(lnkPath);
        }

        private static void TryDeleteShortcut()
        {
            try
            {
                if (File.Exists(StartupShortcutPath)) File.Delete(StartupShortcutPath);
            }
            catch { }
        }

        private static void Log(string message)
        {
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                File.AppendAllText(Path.Combine(dir, "autostart.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + "\r\n");
            }
            catch { }
        }
    }
}
