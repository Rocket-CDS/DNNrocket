using DNNrocketAPI;
using DNNrocketAPI.Components;
using Simplisity;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Rocket.AppThemes.Components
{

    public class AppThemeProjectLimpet
    {
        private const string _entityTypeCode = "APPTHEMEPROJECTS";
        private const string _listName = "appthemeprojects";
        private const string _tableName = "DNNrocket";
        private const string _rocketThemesPath = "\\DesktopModules\\RocketThemes";
        private DNNrocketController _objCtrl;

        public SimplisityRecord Record;

        public AppThemeProjectLimpet()
        {
            _objCtrl = new DNNrocketController();
            Record = _objCtrl.GetRecordByGuidKey(-1, -1, _entityTypeCode, _entityTypeCode, "", _tableName);
            if (Record == null)
            {
                Record = new SimplisityRecord();
                Record.GUIDKey = _entityTypeCode;
                Record.TypeCode = _entityTypeCode;
                Record.ModuleId = -1;
                Record.PortalId = -1;
            }
            if (List.Count == 0)
            {
                // setup defaults
                var defaultFileMapPath = "/DesktopModules/DNNrocket/RocketPortal/Installation/SystemDefaults.rules";
                var filenamepath = DNNrocketUtils.MapPath(defaultFileMapPath);
                var xmlString = FileUtils.ReadFile(filenamepath);
                var s = new SimplisityInfo();
                s.XMLData = xmlString;
                foreach (XmlNode orgNod in s.XMLDoc.SelectNodes("root/appthemeprojects/*"))
                {
                    Record.AddListItem(_listName, orgNod.OuterXml);
                }
                Update();
            }
            var themeRoot = DNNrocketUtils.MapPath(_rocketThemesPath);
            if (!Directory.Exists(themeRoot)) Directory.CreateDirectory(themeRoot);

        }
        public void Delete()
        {
            if (Record.ItemID > 0)
            {
                _objCtrl.Delete(Record.ItemID);
                Record = null;
            }
        }

        public void Save(SimplisityInfo postInfo)
        {
            Record.XMLData = postInfo.XMLData;
            Update();
        }

        public void Update()
        {
            Record.ItemID = _objCtrl.Update(Record, _tableName);
        }
        public void AddRow()
        {
            var s = new SimplisityRecord();
            s.SetXmlProperty("genxml/textbox/githubrepourl", "");
            s.SetXmlProperty("genxml/textbox/githubusername", "");
            s.SetXmlProperty("genxml/textbox/githubtoken", "");
            s.SetXmlProperty("genxml/textbox/name", "");
            s.SetXmlProperty("genxml/checkbox/active", "");
            s.SetXmlProperty("genxml/checkbox/default", "");
            Record.AddRecordListItem(_listName, s);
            Update();
        }
        public void DeleteRow(int idx)
        {
            Record.RemoveRecordListItem(_listName, idx);
            Update();
        }
        public bool Active(int idx)
        {
            return Record.GetXmlPropertyBool("genxml/" + _listName + "/genxml[" + idx + 1 + "]/checkbox/active");
        }
        public void Active(int idx, bool value)
        {
            Record.SetXmlProperty("genxml/" + _listName + "/genxml[" + idx + 1 + "]/checkbox/active", value.ToString());
            Update();
        }
        public string ExportData(bool withTextData = false)
        {
            var xmlOut = "<root>";
            xmlOut += Record.ToXmlItem(withTextData);
            xmlOut += "</root>";

            return xmlOut;
        }

        public void ImportData(string XmlIn)
        {
            var xmlDoc = new XmlDocument();
            xmlDoc.LoadXml(XmlIn);

            var nodList = xmlDoc.SelectNodes("root/item");
            foreach (XmlNode nod in nodList)
            {
                Record.FromXmlItem(nod.OuterXml);
            }
        }
        public string DefaultProjectUrl()
        {
            var dl = Record.GetRecordList(_listName);
            foreach (var d in dl)
            {
                if (d.GetXmlPropertyBool("genxml/checkbox/default")) return d.GetXmlProperty("genxml/textbox/githubrepourl");
            }
            if (dl.Count == 0) return "";
            return dl.First().GetXmlProperty("genxml/textbox/githubrepourl");
        }
        public string DefaultProjectName()
        {
            var dl = Record.GetRecordList(_listName);
            foreach (var d in dl)
            {
                if (d.GetXmlPropertyBool("genxml/checkbox/default")) return d.GetXmlProperty("genxml/textbox/name");
            }
            if (dl.Count == 0) return "";
            return dl.First().GetXmlProperty("genxml/textbox/name");
        }
        public string ProjectUrl(string projectName)
        {
            var dl = Record.GetRecordList(_listName);
            foreach (var d in dl)
            {
                if (d.GetXmlProperty("genxml/textbox/name") == projectName) return d.GetXmlProperty("genxml/textbox/githubrepourl");
            }
            return DefaultProjectUrl();
        }
        public string GitHubToken(string projectName)
        {
            var dl = Record.GetRecordList(_listName);
            foreach (var d in dl)
            {
                if (d.GetXmlProperty("genxml/textbox/name") == projectName) return d.GetXmlProperty("genxml/textbox/githubtoken");
            }
            return "";
        }

        public Dictionary<string, string> ActiveList()
        {
            var orgDict = new Dictionary<string, string>();
            foreach (SimplisityRecord o in List)
            {
                if (o.GetXmlPropertyBool("genxml/checkbox/active"))
                {
                    var org = o.GetXmlProperty("genxml/textbox/name");
                    if (!orgDict.ContainsKey(org)) orgDict.Add(org, o.GetXmlProperty("genxml/textbox/name"));
                }
            }
            return orgDict;
        }
        public List<AppThemeLimpet> GetAppThemeList(string projectName)
        {
            var rtn = new List<AppThemeLimpet>();
            foreach (var app in List)
            {
                var name = app.GetXmlProperty("genxml/textbox/name");
                if (name == projectName)
                {
                    var projectDir = DNNrocketUtils.MapPath(_rocketThemesPath + "\\" + projectName);
                    foreach (var d2 in Directory.GetDirectories(projectDir))
                    {
                        string dirName = new DirectoryInfo(d2).Name;
                        if (dirName != "")
                        {
                            var a = new AppThemeLimpet(PortalUtils.GetCurrentPortalId(), dirName, "", projectName);
                            if (a.Exists) rtn.Add(a);
                        }
                    }


                }
            }
            return rtn;
        }
        /// <summary>
        /// Returns a list of top-level folder names in the GitHub repo for the given project.
        /// Returns an empty list on failure.
        /// </summary>
        public List<string> GetGitHubRepoFolders(string projectName)
        {
            var result = new List<string>();
            var githubToken = GitHubToken(projectName);
            var projectThemeUrl = ProjectUrl(projectName);
            if (string.IsNullOrEmpty(projectThemeUrl) || !projectThemeUrl.Contains("github.com")) return result;

            var repoBase = projectThemeUrl.TrimEnd('/').Replace(".git", "").Replace(".GIT", "");
            var repoApiBase = repoBase.Replace("https://github.com/", "https://api.github.com/repos/");
            var contentsUrl = repoApiBase + "/contents/";

            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("AppThemeDownloader", "1.0"));
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
                    client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
                    if (!string.IsNullOrEmpty(githubToken))
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", githubToken);

                    var response = client.GetAsync(contentsUrl).Result;
                    if (!response.IsSuccessStatusCode)
                    {
                        LogUtils.LogSystem($"GetGitHubRepoFolders HTTP {response.StatusCode}: {contentsUrl}");
                        return result;
                    }

                    var json = response.Content.ReadAsStringAsync().Result;
                    // Parse folder names from JSON array: [{"name":"...","type":"dir",...},...]
                    // Simple parse without adding a JSON library dependency
                    var entries = json.Split(new[] { "},{" }, StringSplitOptions.None);
                    foreach (var entry in entries)
                    {
                        var isDir = entry.Contains("\"type\":\"dir\"") || entry.Contains("\"type\": \"dir\"");
                        if (!isDir) continue;
                        var nameIdx = entry.IndexOf("\"name\":");
                        if (nameIdx < 0) continue;
                        var nameStart = entry.IndexOf('"', nameIdx + 7) + 1;
                        var nameEnd = entry.IndexOf('"', nameStart);
                        if (nameStart > 0 && nameEnd > nameStart)
                            result.Add(entry.Substring(nameStart, nameEnd - nameStart));
                    }
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return result;
        }

        /// <summary>
        /// Download all AppThemes for the project. Pass a non-null selectedFolders list to filter which ones are installed.
        /// Passing null downloads everything (original behaviour).
        /// </summary>
        public void DownloadGitHubProject(string projectName, List<string> selectedFolders = null)
        {
            DownloadGitHubProject(projectName, selectedFolders, -1);
        }

        public void DownloadGitHubProject(string projectName, List<string> selectedFolders, int portalId)
        {
            LogUtils.LogSystem("DownloadGitHubProject: " + projectName + " - START");

            var githubToken = GitHubToken(projectName);
            var projectThemeUrl = ProjectUrl(projectName);

            // Validate URL format
            if (string.IsNullOrEmpty(projectThemeUrl) || !projectThemeUrl.Contains("github.com"))
            {
                LogUtils.LogSystem("ERROR: Invalid GitHub URL: " + projectThemeUrl);
                return;
            }

            var repoBase = projectThemeUrl.TrimEnd('/').Replace(".git", "").Replace(".GIT", "");
            var hasToken = !string.IsNullOrEmpty(githubToken);

            // Try multiple branch names
            var branchesToTry = new[] { "main", "master" };

            foreach (var branch in branchesToTry)
            {
                // Always try the plain public archive URL first - works for all public repos
                var publicUrl = repoBase + $"/archive/refs/heads/{branch}.zip";

                // If a token is present, try the authenticated API endpoint first (needed for private repos)
                if (hasToken)
                {
                    var repoApiBase = repoBase.Replace("https://github.com/", "https://api.github.com/repos/");
                    var apiUrl = repoApiBase + $"/zipball/{branch}";
                    try
                    {
                        if (TryDownloadFromUrl(apiUrl, projectName, githubToken, selectedFolders, portalId))
                        {
                            LogUtils.LogSystem($"Successfully downloaded from branch: {branch}");
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        LogUtils.LogSystem($"API download failed for branch {branch}, falling back to public URL: " + ex.Message);
                    }
                }

                // Fallback: plain public archive URL (no auth) - works for public repos even if token failed
                try
                {
                    if (TryDownloadFromUrl(publicUrl, projectName, null, selectedFolders, portalId))
                    {
                        LogUtils.LogSystem($"Successfully downloaded from public URL, branch: {branch}");
                        return;
                    }
                }
                catch (Exception ex)
                {
                    LogUtils.LogSystem($"Failed to download from branch {branch}: " + ex.Message);
                }
            }

            LogUtils.LogSystem("ERROR: Failed to download from any branch");
        }

        private bool TryDownloadFromUrl(string downloadUrl, string projectName, string githubToken, List<string> selectedFolders, int portalId)
        {
            var zFile = PortalUtils.TempDirectoryMapPath(portalId).TrimEnd('\\') + "\\" + projectName + "_download.zip";
            var hasToken = !string.IsNullOrEmpty(githubToken);

            try
            {
                byte[] contents;

                if (hasToken)
                {
                    // Private repo: disable auto-redirect so we can manually forward the Authorization header
                    // across cross-domain CDN redirects (default HttpClient strips it on redirect)
                    var handler = new HttpClientHandler { AllowAutoRedirect = false };
                    using (var client = new HttpClient(handler))
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", githubToken);
                        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("AppThemeDownloader", "1.0"));
                        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
                        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");

                        var currentUrl = downloadUrl;
                        contents = null;
                        for (int redirects = 0; redirects < 5; redirects++)
                        {
                            var response = client.GetAsync(currentUrl).Result;
                            if (response.StatusCode == HttpStatusCode.Found ||
                                response.StatusCode == HttpStatusCode.Moved ||
                                response.StatusCode == HttpStatusCode.TemporaryRedirect ||
                                (int)response.StatusCode == 308)
                            {
                                var location = response.Headers.Location;
                                if (location == null) break;
                                currentUrl = location.IsAbsoluteUri ? location.ToString() : new Uri(new Uri(currentUrl), location).ToString();
                                LogUtils.LogSystem($"Redirect -> {currentUrl}");
                                continue;
                            }
                            if (!response.IsSuccessStatusCode)
                            {
                                LogUtils.LogSystem($"HTTP {response.StatusCode}: {currentUrl}");
                                return false;
                            }
                            contents = response.Content.ReadAsByteArrayAsync().Result;
                            break;
                        }
                    }
                }
                else
                {
                    // Public repo: simple download with auto-redirect (same as original working behaviour)
                    using (var client = new HttpClient())
                    {
                        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("AppThemeDownloader", "1.0"));
                        var response = client.GetAsync(downloadUrl).Result;
                        if (!response.IsSuccessStatusCode)
                        {
                            LogUtils.LogSystem($"HTTP {response.StatusCode}: {downloadUrl}");
                            return false;
                        }
                        contents = response.Content.ReadAsByteArrayAsync().Result;
                    }
                }

                if (contents == null || contents.Length == 0)
                {
                    LogUtils.LogSystem("ERROR: Empty response for: " + downloadUrl);
                    return false;
                }

                File.WriteAllBytes(zFile, contents);
                LogUtils.LogSystem("Download successful: " + zFile);
                ProcessDownloadedFile(zFile, projectName, selectedFolders, portalId);
                return true;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
                return false;
            }
        }
        private void ProcessDownloadedFile(string zFile, string projectName, List<string> selectedFolders, int portalId)
        {
            // unzip
            var extractDir = PortalUtils.TempDirectoryMapPath(portalId).TrimEnd('\\') + "\\TempExtractDir";
            if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true);
            Directory.CreateDirectory(extractDir);
            DNNrocketUtils.ExtractZipFolder(zFile, extractDir, true);

            //check for project folder.
            var destRoot = DNNrocketUtils.MapPath(_rocketThemesPath + "\\" + projectName);
            if (!Directory.Exists(destRoot)) Directory.CreateDirectory(destRoot);

            // check for correct folder and move to AppTheme. (3rd level)
            foreach (var d in Directory.GetDirectories(extractDir))
            {
                foreach (var d2 in Directory.GetDirectories(d))
                {
                    string dirName = new DirectoryInfo(d2).Name;
                    if (dirName != "")
                    {
                        // If caller specified a selection, skip folders not in the list
                        if (selectedFolders != null && !selectedFolders.Contains(dirName)) continue;
                        try
                        {
                            var rDir = d + "\\" + dirName;
                            var dest = DNNrocketUtils.MapPath(_rocketThemesPath + "\\" + projectName + "\\" + dirName);
                            if (!Directory.Exists(dest)) Directory.CreateDirectory(dest);
                            var minVersion = VersionDependancyOK(rDir);
                            if (minVersion == "")
                            {
                                Directory.Delete(dest, true);
                                Directory.Move(rDir, dest);
                                LogUtils.LogSystem("MOVE: " + rDir + " --> " + dest);
                                var versioncontrol = Path.Combine(dest, "versioncontrol");
                                if (File.Exists(versioncontrol)) File.Delete(versioncontrol);
                            }
                            else
                            {
                                // write flag XML file, to display message.
                                var sRec = new SimplisityRecord();
                                sRec.SetXmlProperty("genxml/minversion", minVersion);
                                FileUtils.SaveFile(Path.Combine(dest, "versioncontrol"), sRec.XMLData);
                                LogUtils.LogSystem("Version NOT compatible, RocketCDS upgrade needed: " + rDir );
                            }
                        }
                        catch (Exception ex)
                        {
                            LogUtils.LogException(ex);
                            LogUtils.LogSystem("ERROR: " + ex.ToString());
                        }
                    }
                }
            }
            LogUtils.LogSystem("DownloadGitHubProject: " + projectName + " - END");

            //delete temp files.
            CacheUtils.ClearAllCache();
            if (Directory.Exists(extractDir)) Directory.Delete(extractDir, true);
            if (File.Exists(zFile))
            {
                LogUtils.LogSystem("RecycleApplicationPool");
                File.Delete(zFile);
                DNNrocketUtils.RecycleApplicationPool();// recycle so we pickup new AppTheme Folders.
            }

        }
        private string VersionDependancyOK(string appThemeFolder)
        {
            var depFileMapPath = Path.Combine(appThemeFolder, "versioncontrol.xml");
            var minVersion = "";
            var xmlData = FileUtils.ReadFile(depFileMapPath);
            if (!string.IsNullOrEmpty(xmlData))
            {
                var depRec = new SimplisityRecord();
                depRec.XMLData = xmlData;
                var minrocketversion = depRec.GetXmlProperty("genxml/rocketversion");
                if (!String.IsNullOrEmpty(minrocketversion)) minVersion = GetHighestVersion(minVersion, minrocketversion);
            }
            if (minVersion == "") return "";
            var currentRocketVersion = DNNrocketUtils.GetLibraryVersion("RocketSystem");
            if (currentRocketVersion == "") return "";
            if (GetHighestVersion(minVersion, currentRocketVersion) == currentRocketVersion) return "";

            return minVersion;
        }
        private string GetHighestVersion(string v1, string v2)
        {
            if (string.IsNullOrEmpty(v1)) return v2;
            if (string.IsNullOrEmpty(v2)) return v1;

            var parts1 = v1.Split('.');
            var parts2 = v2.Split('.');

            int maxLength = Math.Max(parts1.Length, parts2.Length);

            for (int i = 0; i < maxLength; i++)
            {
                int num1 = 0;
                int num2 = 0;

                if (i < parts1.Length)
                {
                    int.TryParse(parts1[i], out num1);
                }

                if (i < parts2.Length)
                {
                    int.TryParse(parts2[i], out num2);
                }

                if (num1 > num2)
                {
                    return v1;
                }
                if (num2 > num1)
                {
                    return v2;
                }
            }

            return v1; // versions are equal, return either one
        }

        public List<SimplisityRecord> List { get { return Record.GetRecordList(_listName); } }


    }

}