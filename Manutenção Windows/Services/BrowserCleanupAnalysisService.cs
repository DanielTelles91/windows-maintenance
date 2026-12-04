
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

/**
 *
 * @author Daniel Arantes Telles
 */

namespace Manutenção_Windows.Services
{
    public class BrowserCleanupAnalysisService
    {
        public class BrowserCategoryResult
        {
            public string BrowserName { get; set; }
            public string CategoryName { get; set; }
            public long SizeBytes { get; set; }
        }

        public Task<List<BrowserCategoryResult>> AnalyzeAsync()
        {
            return Task.Run(() => Analyze());
        }

        private List<BrowserCategoryResult> Analyze()
        {
            List<BrowserCategoryResult> results =
                new List<BrowserCategoryResult>();

            string localAppData =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData);

            string roamingAppData =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData);

            AnalyzeChromium(
                results,
                "Microsoft Edge",
                Path.Combine(
                    localAppData,
                    "Microsoft",
                    "Edge",
                    "User Data"));

            AnalyzeChromium(
                results,
                "Google Chrome",
                Path.Combine(
                    localAppData,
                    "Google",
                    "Chrome",
                    "User Data"));

            AnalyzeFirefox(
                results,
                Path.Combine(
                    roamingAppData,
                    "Mozilla",
                    "Firefox",
                    "Profiles"),
                Path.Combine(
                    localAppData,
                    "Mozilla",
                    "Firefox",
                    "Profiles"));

            return results;
        }

        private void AnalyzeChromium(
            List<BrowserCategoryResult> results,
            string browserName,
            string userDataPath)
        {
            if (!Directory.Exists(userDataPath))
                return;

            List<string> profiles = GetChromiumProfiles(userDataPath);

            if (profiles.Count == 0)
                return;

            long cache = 0;
            long gpu = 0;
            long code = 0;
            long history = 0;
            long cookies = 0;
            long siteData = 0;
            long sessions = 0;

            foreach (string profile in profiles)
            {
                cache += SumDirectories(
                    profile,
                    "Cache",
                    Path.Combine("Network", "Cache"));

                gpu += SumDirectories(
                    profile,
                    "GPUCache",
                    "GrShaderCache",
                    "DawnCache");

                code += SumDirectories(
                    profile,
                    "Code Cache");

                history += SumFiles(
                    profile,
                    "History");

                cookies += SumFiles(
                    profile,
                    Path.Combine("Network", "Cookies"),
                    "Cookies");

                siteData += SumDirectories(
                    profile,
                    "Local Storage",
                    "IndexedDB",
                    Path.Combine("Service Worker", "CacheStorage"));

                sessions += SumDirectories(
                    profile,
                    "Sessions",
                    "Session Storage");
            }

            AddResult(results, browserName,
                "Cache de navegação", cache);

            AddResult(results, browserName,
                "Cache de GPU", gpu);

            AddResult(results, browserName,
                "Cache de código", code);

            AddResult(results, browserName,
                "Histórico de navegação e downloads", history);

            AddResult(results, browserName,
                "Cookies e dados de sites", cookies + siteData);

            AddResult(results, browserName,
                "Sessões", sessions);
        }

        private List<string> GetChromiumProfiles(string userDataPath)
        {
            List<string> profiles = new List<string>();

            try
            {
                foreach (string directory in
                    Directory.GetDirectories(userDataPath))
                {
                    string name = Path.GetFileName(directory);

                    bool isProfile =
                        name.Equals(
                            "Default",
                            StringComparison.OrdinalIgnoreCase) ||
                        name.Equals(
                            "Guest Profile",
                            StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith(
                            "Profile ",
                            StringComparison.OrdinalIgnoreCase);

                    if (!isProfile)
                        continue;

                    profiles.Add(directory);
                }
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }

            return profiles;
        }

        private void AnalyzeFirefox(
            List<BrowserCategoryResult> results,
            string roamingProfilesPath,
            string localProfilesPath)
        {
            if (!Directory.Exists(roamingProfilesPath))
                return;

            List<string> profiles = new List<string>();

            try
            {
                profiles.AddRange(
                    Directory.GetDirectories(roamingProfilesPath));
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }

            if (profiles.Count == 0)
                return;

            long cache = 0;
            long gpu = 0;
            long code = 0;
            long history = 0;
            long cookies = 0;
            long siteData = 0;
            long sessions = 0;

            foreach (string profile in profiles)
            {
                string profileName = Path.GetFileName(profile);

                string localProfile = Path.Combine(
                    localProfilesPath,
                    profileName);

                cache += GetDirectorySize(
                    Path.Combine(localProfile, "cache2"));

                gpu += GetDirectorySize(
    Path.Combine(localProfile, "shader-cache"));

                code += GetDirectorySize(
                    Path.Combine(profile, "startupCache"));

                history += GetFileSizeWithSidecars(
                    Path.Combine(profile, "places.sqlite"));

                cookies += GetFileSizeWithSidecars(
                    Path.Combine(profile, "cookies.sqlite"));

                siteData += SumDirectories(
                    profile,
                    Path.Combine("storage", "default"));

                siteData += GetFileSizeWithSidecars(
                    Path.Combine(profile, "webappsstore.sqlite"));

                sessions += SumDirectories(
                    profile,
                    "sessionstore-backups");

                sessions += GetFileSize(
                    Path.Combine(profile, "sessionstore.jsonlz4"));
            }

            AddResult(results, "Mozilla Firefox",
                "Cache de navegação", cache);

            AddResult(results, "Mozilla Firefox",
                "Cache de GPU", gpu);

            AddResult(results, "Mozilla Firefox",
                "Cache de código", code);

            AddResult(results, "Mozilla Firefox",
                "Histórico de navegação e downloads", history);

            AddResult(results, "Mozilla Firefox",
                "Cookies e dados de sites", cookies + siteData);

            AddResult(results, "Mozilla Firefox",
                "Sessões", sessions);
        }

        private void AddResult(
            List<BrowserCategoryResult> results,
            string browser,
            string category,
            long size)
        {
            results.Add(new BrowserCategoryResult
            {
                BrowserName = browser,
                CategoryName = category,
                SizeBytes = size
            });
        }

        private long SumDirectories(
            string basePath,
            params string[] relativePaths)
        {
            long total = 0;

            foreach (string relativePath in relativePaths)
            {
                string path = Path.Combine(basePath, relativePath);
                total += GetDirectorySize(path);
            }

            return total;
        }

        private long SumFiles(
            string basePath,
            params string[] relativePaths)
        {
            long total = 0;

            foreach (string relativePath in relativePaths)
            {
                string path = Path.Combine(basePath, relativePath);
                total += GetFileSizeWithSidecars(path);
            }

            return total;
        }

        private long GetDirectorySize(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
                return 0;

            long total = 0;
            Stack<string> pending = new Stack<string>();

            pending.Push(directoryPath);

            while (pending.Count > 0)
            {
                string current = pending.Pop();

                try
                {
                    foreach (string file in
                        Directory.GetFiles(current))
                    {
                        try
                        {
                            FileAttributes attributes =
                                File.GetAttributes(file);

                            if ((attributes & FileAttributes.ReparsePoint) != 0)
                                continue;

                            total += new FileInfo(file).Length;
                        }
                        catch (UnauthorizedAccessException)
                        {
                        }
                        catch (IOException)
                        {
                        }
                        catch (System.Security.SecurityException)
                        {
                        }
                    }

                    foreach (string directory in
                        Directory.GetDirectories(current))
                    {
                        try
                        {
                            FileAttributes attributes =
                                File.GetAttributes(directory);

                            if ((attributes & FileAttributes.ReparsePoint) != 0)
                                continue;

                            pending.Push(directory);
                        }
                        catch (UnauthorizedAccessException)
                        {
                        }
                        catch (IOException)
                        {
                        }
                        catch (System.Security.SecurityException)
                        {
                        }
                    }
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (IOException)
                {
                }
                catch (System.Security.SecurityException)
                {
                }
            }

            return total;
        }

        private long GetFileSizeWithSidecars(string filePath)
        {
            long total = GetFileSize(filePath);

            total += GetFileSize(filePath + "-wal");
            total += GetFileSize(filePath + "-shm");

            return total;
        }

        private long GetFileSize(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                    return 0;

                FileAttributes attributes =
                    File.GetAttributes(filePath);

                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    return 0;

                return new FileInfo(filePath).Length;
            }
            catch (UnauthorizedAccessException)
            {
                return 0;
            }
            catch (IOException)
            {
                return 0;
            }
            catch (System.Security.SecurityException)
            {
                return 0;
            }
        }
    }
}

