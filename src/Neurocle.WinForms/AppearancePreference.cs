using System;
using System.IO;
using System.Linq;

namespace Neurocle.WinForms
{
    // 外觀偏好儲存在目前 Windows 使用者的本機設定目錄。
    internal sealed class AppearancePreference
    {
        private readonly string localApplicationData;

        internal AppearancePreference(string localApplicationData)
        {
            this.localApplicationData = localApplicationData;
        }

        internal UiTheme Load()
        {
            string key = ReadKey(GetPath());
            if (key == null) key = ReadKey(GetLegacyPath());
            if (key == null) return null;
            return UiTheme.Choices.SingleOrDefault(theme => theme.Key == key);
        }

        internal void Save(UiTheme theme)
        {
            string path = GetPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporaryPath, theme.Key);
                if (File.Exists(path)) File.Replace(temporaryPath, path, null);
                else File.Move(temporaryPath, path);
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }

        private string GetPath()
        {
            if (!Path.IsPathRooted(localApplicationData))
                throw new IOException("Windows 使用者設定目錄無法使用。");
            return Path.Combine(localApplicationData, "NeuroAnnotator", "appearance.txt");
        }

        private string GetLegacyPath()
        {
            return Path.Combine(localApplicationData, "Neurocle", "appearance.txt");
        }

        private static string ReadKey(string path)
        {
            try { return File.ReadAllText(path).Trim(); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
    }
}
