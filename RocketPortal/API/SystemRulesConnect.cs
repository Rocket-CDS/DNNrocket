using DNNrocketAPI.Components;
using RocketPortal.Components;
using Simplisity;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;

namespace RocketPortal.API
{
    public partial class StartConnect
    {
        private string GetSystemRules(string action = "")
        {
            var systemKey = _paramInfo.GetXmlProperty("genxml/hidden/rulessystemkey");
            var pluginKey = _paramInfo.GetXmlProperty("genxml/hidden/rulesplugin");
            _dataObjects["rulesplugin"] = pluginKey;
            SystemRulesEditor editor = null;
            try
            {
                if (!UserUtils.IsSuperUser())
                {
                    throw new UnauthorizedAccessException("Only host users can edit system-active.rules files.");
                }
                var system = new SystemLimpetList().GetSystemByKey(systemKey);
                if (system == null)
                {
                    throw new InvalidOperationException("Select an installed system before opening the interface editor.");
                }
                _dataObjects["rulessystem"] = system;
                var omittedPlugins = new List<string>();
                var plugins = GetPluginRules(system.SystemMapPath, omittedPlugins);
                _dataObjects["rulespluginsomitted"] = omittedPlugins;
                var pluginLabels = new Dictionary<string, string>();
                foreach (var plugin in plugins)
                {
                    pluginLabels.Add(plugin.Key, Path.GetFileName(Path.GetDirectoryName(plugin.Value)) + "\\" + Path.GetFileName(plugin.Value));
                }
                _dataObjects["rulesplugins"] = pluginLabels;
                var installedRulesPath = Path.Combine(system.SystemMapPath, "system.rules");
                var activeRulesPath = Path.Combine(system.SystemMapPath, "system-active.rules");
                if (!string.IsNullOrEmpty(pluginKey))
                {
                    if (!plugins.ContainsKey(pluginKey)) throw new InvalidOperationException("The selected plugin rules file is no longer available. Reopen the editor.");
                    installedRulesPath = plugins[pluginKey];
                    activeRulesPath = installedRulesPath + ".active";
                    if (File.Exists(activeRulesPath) && (File.GetAttributes(activeRulesPath) & FileAttributes.ReparsePoint) != 0)
                        throw new InvalidOperationException("The selected plugin active file is a link and cannot be edited.");
                }
                _dataObjects["rulesfilepath"] = pluginKey == "" ? "system-active.rules" : pluginLabels[pluginKey] + ".active";
                EnsureActiveRules(installedRulesPath, activeRulesPath);
                if (action == "reset")
                {
                    SystemRulesEditor.ResetToInstalled(activeRulesPath, installedRulesPath);
                    SystemSingleton.ClearCache();
                    CacheUtils.ClearAllCache();
                    _dataObjects["systemrulesreset"] = true;
                }
                editor = new SystemRulesEditor(activeRulesPath);
                if (action != "" && action != "reset")
                {
                    editor.UsePostedForm(_postInfo);
                    if (action == "add")
                    {
                        var itemType = _paramInfo.GetXmlProperty("genxml/hidden/rulesitemtype");
                        if (itemType == "role") editor.AddRole(_postInfo.GetXmlProperty("genxml/textbox/rulesrolename"));
                        else if (itemType == "removerole") editor.RemoveRole(_postInfo.GetXmlProperty("genxml/dropdownlist/rulesremoverole"));
                        else if (itemType == "provider") editor.AddProviderOnly();
                        else editor.AddInterface();
                    }
                    else if (action == "copy")
                    {
                        var row = _postInfo.GetXmlPropertyInt("genxml/hidden/rulescopyrow");
                        if (_paramInfo.GetXmlProperty("genxml/hidden/rulesitemtype") == "provider") editor.CopyProviderOnly(row);
                        else editor.CopyInterface(row);
                    }
                    else if (action == "save")
                    {
                        editor.Save();
                        SystemSingleton.ClearCache();
                        CacheUtils.ClearAllCache();
                        _dataObjects["systemrulessaved"] = true;
                    }
                }
                var hostPath = Path.Combine(system.SystemMapPath, "system-active.rules");
                if (!File.Exists(hostPath)) hostPath = Path.Combine(system.SystemMapPath, "system.rules");
                _dataObjects["rulesconflicts"] = GetRulesConflicts(activeRulesPath, hostPath, plugins);
                _dataObjects["rulesexternalgroups"] = GetOtherRulesGroups(activeRulesPath, hostPath, plugins);
                _dataObjects["rulesprovidertypes"] = GetRulesProviderTypes(activeRulesPath, hostPath, plugins);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is XmlException || ex is InvalidOperationException || ex is ArgumentException)
            {
                LogUtils.LogSystem("System rules editor (" + systemKey + "): " + ex);
                _dataObjects["systemruleserror"] = ex.Message;
            }
            _dataObjects["systemruleseditor"] = editor;
            var razorTempl = _appThemeSystem.GetTemplate("SystemRules.cshtml");
            var pr = RenderRazorUtils.RazorProcessData(razorTempl, _portalData, _dataObjects, _passSettings, _sessionParams, true);
            if (pr.StatusCode != "00")
            {
                return pr.ErrorMsg;
            }
            return pr.RenderedText;
        }

        private static void EnsureActiveRules(string installedRulesPath, string activeRulesPath)
        {
            if (File.Exists(activeRulesPath)) return;
            var temporaryPath = activeRulesPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(installedRulesPath, temporaryPath);
                try { File.Move(temporaryPath, activeRulesPath); }
                catch (IOException) when (File.Exists(activeRulesPath)) { }
            }
            finally
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
        }

        private static Dictionary<string, string> GetPluginRules(string systemPath, List<string> omitted)
        {
            var plugins = new Dictionary<string, string>(StringComparer.Ordinal);
            var root = Path.Combine(systemPath, "Plugins");
            if (!Directory.Exists(root)) return plugins;
            if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidOperationException("The Plugins folder is a link and cannot be edited.");
            foreach (var directory in Directory.GetDirectories(root))
            {
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                {
                    omitted.Add(Path.GetFileName(directory));
                    continue;
                }
                foreach (var file in Directory.GetFiles(directory, "*.rules"))
                {
                    var relative = Path.GetFileName(directory) + "\\" + Path.GetFileName(file);
                    if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                    {
                        omitted.Add(relative);
                        continue;
                    }
                    var key = Convert.ToBase64String(Encoding.UTF8.GetBytes(relative));
                    plugins.Add(key, file);
                }
            }
            return plugins;
        }

        private static List<string> GetRulesConflicts(string selectedPath, string hostPath, Dictionary<string, string> plugins)
        {
            var conflicts = new List<string>();
            var selected = ReadRulesKeys(selectedPath);
            var paths = new List<string> { hostPath };
            foreach (var plugin in plugins.Values) paths.Add(SystemLimpet.GetActivePluginRulesPath(plugin));
            foreach (var path in paths)
            {
                if (string.Equals(path, selectedPath, StringComparison.OrdinalIgnoreCase)) continue;
                var other = ReadRulesKeys(path);
                foreach (var key in selected)
                {
                    if (other.Contains(key)) conflicts.Add(key + " - " + path);
                }
            }
            return conflicts;
        }

        private static List<string> GetOtherRulesGroups(string selectedPath, string hostPath, Dictionary<string, string> plugins)
        {
            var groups = new HashSet<string>(StringComparer.Ordinal);
            var paths = new List<string> { hostPath };
            foreach (var plugin in plugins.Values) paths.Add(SystemLimpet.GetActivePluginRulesPath(plugin));
            foreach (var path in paths)
            {
                if (string.Equals(path, selectedPath, StringComparison.OrdinalIgnoreCase)) continue;
                var document = new XmlDocument { XmlResolver = null };
                using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                {
                    document.Load(reader);
                }
                foreach (XmlNode node in document.SelectNodes("genxml/groupsdata/genxml/textbox/groupref"))
                {
                    if (!string.IsNullOrWhiteSpace(node.InnerText)) groups.Add(node.InnerText);
                }
            }
            return new List<string>(groups);
        }

        private static List<string> GetRulesProviderTypes(string selectedPath, string hostPath, Dictionary<string, string> plugins)
        {
            var types = new HashSet<string>(StringComparer.Ordinal);
            var paths = new List<string> { hostPath };
            foreach (var plugin in plugins.Values) paths.Add(SystemLimpet.GetActivePluginRulesPath(plugin));
            foreach (var path in paths)
            {
                var document = new XmlDocument { XmlResolver = null };
                using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                {
                    document.Load(reader);
                }
                var xpath = "genxml/providerdata/genxml/providertype";
                if (!string.Equals(path, selectedPath, StringComparison.OrdinalIgnoreCase))
                    xpath += " | genxml/provtypesdata/genxml/textbox/provtypes";
                foreach (XmlNode node in document.SelectNodes(xpath))
                {
                    if (!string.IsNullOrWhiteSpace(node.InnerText)) types.Add(node.InnerText.Trim());
                }
            }
            return new List<string>(types);
        }

        private static HashSet<string> ReadRulesKeys(string path)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var document = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            {
                document.Load(reader);
            }
            foreach (var section in new[] { "interfacedata", "providerdata", "groupsdata" })
            {
                var field = section == "groupsdata" ? "textbox/groupref" : "textbox/interfacekey";
                foreach (XmlNode node in document.SelectNodes("genxml/" + section + "/genxml"))
                {
                    var key = node.SelectSingleNode(field);
                    if (key != null && !string.IsNullOrWhiteSpace(key.InnerText)) keys.Add(section + ": " + key.InnerText.Trim());
                }
            }
            return keys;
        }
    }
}
