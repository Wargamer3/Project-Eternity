using System.IO;

namespace ProjectEternity.Core
{
    public static class ContentPaths
    {
        public static string GetUserPath(string RelativePath)
        {
#if WINDOWS_UAP
            return Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path, RelativePath);
#else
            return RelativePath;
#endif
        }

        public static string GetReadPath(string RelativePath)
        {
#if WINDOWS_UAP
            return Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, RelativePath);
#else
            return RelativePath;
#endif
        }
    }
}
