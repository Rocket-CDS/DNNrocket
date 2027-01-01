using Simplisity;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace RocketPortal.Components
{
    public class SystemRulesEditor
    {
        private static readonly object FileLock = new object();
        private readonly string _filePath;
        private readonly XmlDocument _document;
        private readonly Encoding _encoding;
        private string _revision;
        private readonly List<XmlNode> _otherSectionNodes = new List<XmlNode>();

        public SystemRulesEditor(string filePath)
        {
            _filePath = filePath;
            var bytes = File.ReadAllBytes(filePath);
            _revision = GetRevision(bytes);
            _document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            using (var stream = new MemoryStream(bytes))
            using (var textReader = new StreamReader(stream, new UTF8Encoding(false), true))
            using (var reader = XmlReader.Create(textReader, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
            {
                _document.Load(reader);
                _encoding = textReader.CurrentEncoding;
            }
            if (_document.DocumentElement == null || _document.DocumentElement.Name != "genxml")
            {
                throw new InvalidOperationException("The active rules file must have a genxml root element.");
            }

            TextFields = new Dictionary<string, string>
            {
                { "interfacekey", "Interface key" },
                { "interfacename", "Interface name" },
                { "namespaceclass", "Namespace / class" },
                { "assembly", "Assembly" },
                { "interfaceicon", "Material icon" },
                { "defaultcommand", "Default command" },
                { "relpath", "Relative path" },
                { "onsystemkey", "Only on system key" }
            };
            var standardRoles = new Dictionary<string, string>
            {
                { "securityrolesadministrators", "Administrators" },
                { "securityrolesmanager", "Manager" },
                { "securityroleseditor", "Editor" },
                { "securityrolescollaborator", "Collaborator" },
                { "securityrolesregisteredusers", "Registered users" },
                { "securityrolessubscribers", "Subscribers" },
                { "securityrolesall", "All users" }
            };
            var presentRoles = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode role in _document.SelectNodes("genxml/interfacedata/genxml/radio/* | genxml/providerdata/genxml/radio/*"))
            {
                if (role.Name.StartsWith("securityroles", StringComparison.Ordinal)) presentRoles.Add(role.Name);
            }
            RoleFields = new Dictionary<string, string>();
            var hasRecords = _document.SelectSingleNode("genxml/interfacedata/genxml | genxml/providerdata/genxml") != null;
            foreach (var role in standardRoles)
            {
                if (!hasRecords || presentRoles.Remove(role.Key)) RoleFields.Add(role.Key, role.Value);
            }
            foreach (var key in presentRoles) RoleFields.Add(key, key.Substring("securityroles".Length));
            LoadForm(_revision);
        }

        public SimplisityInfo FormInfo { get; private set; }
        public Dictionary<string, string> TextFields { get; private set; }
        public Dictionary<string, string> RoleFields { get; private set; }
        public List<string> OtherSectionNames { get; private set; }

        private void LoadForm(string revision)
        {
            FormInfo = new SimplisityInfo();
            FormInfo.SetXmlProperty("genxml/hidden/rulesrevision", revision);
            FormInfo.SetXmlProperty("genxml/hidden/ruleseditor", "true");
            FormInfo.SetXmlProperty("genxml/hidden/rulesnewroles", "");
            FormInfo.SetXmlProperty("genxml/hidden/rulesremovedroles", "");
            OtherSectionNames = new List<string>();
            _otherSectionNodes.Clear();
            foreach (XmlNode node in _document.DocumentElement.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element || node.Name == "interfacedata" || node.Name == "providerdata") continue;
                OtherSectionNames.Add(node.Name);
                _otherSectionNodes.Add(node);
                FormInfo.SetXmlProperty("genxml/rulessections/section" + (_otherSectionNodes.Count - 1), GeneralUtils.EnCode(node.OuterXml));
            }
            foreach (var name in new[] { "systemkey", "systemname", "basesystemkey", "plugin", "active", "icon", "databasetable", "logtracking", "releasenumber", "groupsdata", "provtypesdata", "sqlindex" })
            {
                if (!OtherSectionNames.Contains(name))
                {
                    OtherSectionNames.Add(name);
                    _otherSectionNodes.Add(null);
                    FormInfo.SetXmlProperty("genxml/rulessections/section" + (_otherSectionNodes.Count - 1), "");
                }
            }
            var providers = GetProviders();
            var paired = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in _document.SelectNodes("genxml/interfacedata/genxml"))
            {
                var item = new SimplisityInfo { XMLData = node.OuterXml };
                var key = item.GetXmlProperty("genxml/textbox/interfacekey");
                item.SetXmlProperty("genxml/hidden/rulesoriginalkey", key);
                if (providers.ContainsKey(key))
                {
                    paired.Add(key);
                    var provider = new SimplisityInfo { XMLData = providers[key].OuterXml };
                    item.SetXmlProperty("genxml/checkbox/rulesprovider", "true");
                    item.SetXmlProperty("genxml/hidden/rulesproviderinitialized", "true");
                    item.SetXmlProperty("genxml/provideredit/textbox/defaultcommand", provider.GetXmlProperty("genxml/textbox/defaultcommand"));
                    item.SetXmlProperty("genxml/provideredit/providertype", provider.GetXmlProperty("genxml/providertype"));
                    item.SetXmlProperty("genxml/hidden/ruleslegacyprovidertype", provider.GetXmlProperty("genxml/providertype"));
                }
                FormInfo.AddListItem("rulesinterfaces", item);
            }
            foreach (var provider in providers)
            {
                if (!paired.Contains(provider.Key))
                {
                    var item = new SimplisityInfo { XMLData = provider.Value.OuterXml };
                    item.SetXmlProperty("genxml/hidden/rulesoriginalkey", provider.Key);
                    FormInfo.AddListItem("rulesprovidersonly", item);
                }
            }
        }

        public void UsePostedForm(SimplisityInfo postInfo)
        {
            if (!postInfo.GetXmlPropertyBool("genxml/hidden/ruleseditor"))
            {
                throw new InvalidOperationException("The interface form was not submitted. Reopen the editor and try again.");
            }
            FormInfo = new SimplisityInfo(postInfo);
            var removedRoles = FormInfo.GetXmlProperty("genxml/hidden/rulesremovedroles");
            if (removedRoles != "")
            {
                foreach (var key in removedRoles.Split(','))
                {
                    if (!RoleFields.Remove(key))
                    {
                        throw new InvalidOperationException("A removed role reference is invalid. Reopen the editor and try again.");
                    }
                }
            }
            var pendingRoles = FormInfo.GetXmlProperty("genxml/hidden/rulesnewroles");
            if (pendingRoles != "")
            {
                foreach (var key in pendingRoles.Split(','))
                {
                    ValidateRoleKey(key);
                    if (RoleFields.ContainsKey(key))
                    {
                        throw new InvalidOperationException("A pending role reference already exists in this file. Reopen the editor and try again.");
                    }
                    RoleFields.Add(key, key.Substring("securityroles".Length));
                }
            }
        }

        public void AddRole(string roleName)
        {
            if (string.IsNullOrWhiteSpace(roleName))
            {
                throw new InvalidOperationException("Enter the DNN role name to add.");
            }
            var key = "securityroles" + roleName.Replace(" ", "").ToLowerInvariant();
            ValidateRoleKey(key);
            var removedRoles = FormInfo.GetXmlProperty("genxml/hidden/rulesremovedroles");
            if (Array.IndexOf(removedRoles.Split(','), key) >= 0)
            {
                throw new InvalidOperationException("This role is marked for removal. Refresh to discard the removal before adding it again.");
            }
            if (RoleFields.ContainsKey(key))
            {
                throw new InvalidOperationException("This role reference already exists: " + key + ".");
            }
            RoleFields.Add(key, roleName.Trim());
            var pendingRoles = FormInfo.GetXmlProperty("genxml/hidden/rulesnewroles");
            FormInfo.SetXmlProperty("genxml/hidden/rulesnewroles", pendingRoles == "" ? key : pendingRoles + "," + key);
            FormInfo.SetXmlProperty("genxml/textbox/rulesrolename", "");
        }

        public void RemoveRole(string key)
        {
            if (!RoleFields.ContainsKey(key))
            {
                throw new InvalidOperationException("Select an existing role reference to remove.");
            }
            RoleFields.Remove(key);
            FormInfo.SetXmlProperty("genxml/dropdownlist/rulesremoverole", "");
            var pending = new List<string>(FormInfo.GetXmlProperty("genxml/hidden/rulesnewroles").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            if (pending.Remove(key))
            {
                FormInfo.SetXmlProperty("genxml/hidden/rulesnewroles", string.Join(",", pending));
            }
            else
            {
                var removed = FormInfo.GetXmlProperty("genxml/hidden/rulesremovedroles");
                FormInfo.SetXmlProperty("genxml/hidden/rulesremovedroles", removed == "" ? key : removed + "," + key);
            }
        }

        private void RemoveRoleFields(SimplisityInfo item)
        {
            var removed = new HashSet<string>(FormInfo.GetXmlProperty("genxml/hidden/rulesremovedroles").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
            var radio = item.XMLDoc.SelectSingleNode("genxml/radio");
            if (radio == null) return;
            var node = radio.FirstChild;
            while (node != null)
            {
                var next = node.NextSibling;
                if (node.NodeType == XmlNodeType.Element && removed.Contains(node.Name)) radio.RemoveChild(node);
                node = next;
            }
        }

        private static void ValidateRoleKey(string key)
        {
            if (!key.StartsWith("securityroles", StringComparison.Ordinal) || key.Length == "securityroles".Length || key != key.ToLowerInvariant())
            {
                throw new InvalidOperationException("The role name must produce a valid XML field name.");
            }
            try
            {
                XmlConvert.VerifyNCName(key);
            }
            catch (XmlException ex)
            {
                throw new InvalidOperationException("The role name contains characters that cannot be used in a system rules XML field.", ex);
            }
        }

        public static void ResetToInstalled(string activeRulesPath)
        {
            ResetToInstalled(activeRulesPath, Path.Combine(Path.GetDirectoryName(activeRulesPath), "system.rules"));
        }

        public static void ResetToInstalled(string activeRulesPath, string installedRulesPath)
        {
            lock (FileLock)
            {
                var temporaryPath = activeRulesPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.Copy(installedRulesPath, temporaryPath);
                    // Validate the replacement before changing the active file.
                    new SystemRulesEditor(temporaryPath);
                    File.Replace(temporaryPath, activeRulesPath, activeRulesPath + ".bak");
                }
                finally
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
            }
        }

        public void AddInterface()
        {
            var item = new SimplisityInfo();
            item.SetXmlProperty("genxml/checkbox/active", "true");
            item.SetXmlProperty("genxml/radio/securityrolesadministrators", "1");
            FormInfo.AddListItem("rulesinterfaces", item);
        }

        public void CopyInterface(int row)
        {
            var items = FormInfo.GetList("rulesinterfaces");
            if (row < 1 || row > items.Count)
            {
                throw new InvalidOperationException("Select an interface to copy.");
            }
            var item = new SimplisityInfo(items[row - 1]);
            var originalKey = item.GetXmlProperty("genxml/hidden/rulesoriginalkey");
            if (originalKey != "")
            {
                item.SetXmlProperty("genxml/hidden/rulescopykey", originalKey);
            }
            item.SetXmlProperty("genxml/hidden/rulesoriginalkey", "");

            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var existing in items)
            {
                keys.Add(existing.GetXmlProperty("genxml/textbox/interfacekey").Trim());
            }
            foreach (var provider in FormInfo.GetList("rulesprovidersonly"))
            {
                if (!provider.GetXmlPropertyBool("genxml/hidden/rulesdeleted"))
                {
                    keys.Add(provider.GetXmlProperty("genxml/textbox/interfacekey").Trim());
                }
            }
            var sourceKey = item.GetXmlProperty("genxml/textbox/interfacekey").Trim();
            var copyKey = sourceKey + "_copy";
            var suffix = 2;
            while (keys.Contains(copyKey))
            {
                copyKey = sourceKey + "_copy" + suffix;
                suffix += 1;
            }
            item.SetXmlProperty("genxml/textbox/interfacekey", copyKey);
            FormInfo.AddListItem("rulesinterfaces", item);
        }

        public void AddProviderOnly()
        {
            var item = new SimplisityInfo();
            item.SetXmlProperty("genxml/checkbox/active", "true");
            item.SetXmlProperty("genxml/radio/securityrolesadministrators", "1");
            FormInfo.AddListItem("rulesprovidersonly", item);
        }

        public void CopyProviderOnly(int row)
        {
            var items = FormInfo.GetList("rulesprovidersonly");
            if (row < 1 || row > items.Count || items[row - 1].GetXmlPropertyBool("genxml/hidden/rulesdeleted"))
            {
                throw new InvalidOperationException("Select a provider to copy.");
            }
            var item = new SimplisityInfo(items[row - 1]);
            var originalKey = item.GetXmlProperty("genxml/hidden/rulesoriginalkey");
            if (originalKey != "")
            {
                item.SetXmlProperty("genxml/hidden/rulescopykey", originalKey);
            }
            item.SetXmlProperty("genxml/hidden/rulesoriginalkey", "");
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var list in new[] { "rulesinterfaces", "rulesprovidersonly" })
            {
                foreach (var existing in FormInfo.GetList(list))
                {
                    if (!existing.GetXmlPropertyBool("genxml/hidden/rulesdeleted"))
                    {
                        keys.Add(existing.GetXmlProperty("genxml/textbox/interfacekey").Trim());
                    }
                }
            }
            var sourceKey = item.GetXmlProperty("genxml/textbox/interfacekey").Trim();
            var copyKey = sourceKey + "_copy";
            var suffix = 2;
            while (keys.Contains(copyKey))
            {
                copyKey = sourceKey + "_copy" + suffix;
                suffix += 1;
            }
            item.SetXmlProperty("genxml/textbox/interfacekey", copyKey);
            FormInfo.AddListItem("rulesprovidersonly", item);
        }

        private Dictionary<string, XmlNode> GetProviders()
        {
            var providers = new Dictionary<string, XmlNode>(StringComparer.Ordinal);
            foreach (XmlNode node in _document.SelectNodes("genxml/providerdata/genxml"))
            {
                var key = node.SelectSingleNode("textbox/interfacekey");
                if (key == null || string.IsNullOrWhiteSpace(key.InnerText) || providers.ContainsKey(key.InnerText))
                {
                    throw new InvalidOperationException("The file contains missing or duplicate provider keys. Correct these in the file before editing.");
                }
                providers.Add(key.InnerText, node);
            }
            return providers;
        }

        public void Save()
        {
            lock (FileLock)
            {
                if (FormInfo.GetXmlProperty("genxml/hidden/rulesrevision") != _revision || GetRevision(File.ReadAllBytes(_filePath)) != _revision)
                {
                    throw new InvalidOperationException("The active rules file has changed since this editor was opened. Reopen the editor before saving.");
                }
                if (FormInfo.GetXmlProperty("genxml/hidden/rulesnewroles") != "")
                {
                    var hasRows = FormInfo.GetList("rulesinterfaces").Count > 0;
                    foreach (var provider in FormInfo.GetList("rulesprovidersonly"))
                    {
                        if (!provider.GetXmlPropertyBool("genxml/hidden/rulesdeleted")) hasRows = true;
                    }
                    if (!hasRows)
                    {
                        throw new InvalidOperationException("Add an interface or provider before saving a new role reference.");
                    }
                }

                var otherUpdates = new List<XmlNode>();
                for (var index = 0; index < _otherSectionNodes.Count; index++)
                {
                    var path = "genxml/rulessections/section" + index;
                    if (FormInfo.XMLDoc.SelectSingleNode(path) == null)
                    {
                        throw new InvalidOperationException("The rules sections were not fully submitted. Reopen the editor and try again.");
                    }
                    var xml = GeneralUtils.DeCode(FormInfo.GetXmlProperty(path));
                    var original = _otherSectionNodes[index];
                    if ((original == null && string.IsNullOrWhiteSpace(xml)) || (original != null && xml == original.OuterXml))
                    {
                        otherUpdates.Add(null);
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(xml))
                    {
                        throw new InvalidOperationException("Section '" + OtherSectionNames[index] + "' cannot be blank. Provide a complete XML element.");
                    }
                    var section = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
                    try
                    {
                        using (var text = new StringReader(xml))
                        using (var reader = XmlReader.Create(text, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                        {
                            section.Load(reader);
                        }
                    }
                    catch (XmlException ex)
                    {
                        throw new InvalidOperationException("Invalid XML in section '" + OtherSectionNames[index] + "': " + ex.Message, ex);
                    }
                    if (section.DocumentElement == null || section.DocumentElement.Name != OtherSectionNames[index])
                    {
                        throw new InvalidOperationException("Section '" + OtherSectionNames[index] + "' must contain one element with the same name.");
                    }
                    if (OtherSectionNames[index] == "systemkey" && string.IsNullOrWhiteSpace(section.DocumentElement.InnerText))
                    {
                        throw new InvalidOperationException("The system key cannot be empty.");
                    }
                    var sectionName = OtherSectionNames[index];
                    if (sectionName == "groupsdata" || sectionName == "provtypesdata" || sectionName == "sqlindex")
                    {
                        if (section.DocumentElement.GetAttribute("list") != "true")
                        {
                            throw new InvalidOperationException("Section '" + sectionName + "' must have list=\"true\".");
                        }
                        var required = sectionName == "groupsdata" ? new[] { "textbox/groupref" }
                            : sectionName == "provtypesdata" ? new[] { "textbox/provtypes" }
                            : new[] { "systemkey", "ref", "xpath", "typecode" };
                        foreach (XmlNode row in section.DocumentElement.SelectNodes("genxml"))
                        {
                            foreach (var field in required)
                            {
                                var value = row.SelectSingleNode(field);
                                if (value == null || string.IsNullOrWhiteSpace(value.InnerText))
                                {
                                    throw new InvalidOperationException("Section '" + sectionName + "' has an entry missing '" + field + "'.");
                                }
                            }
                        }
                    }
                    otherUpdates.Add(_document.ImportNode(section.DocumentElement, true));
                }

                var originals = new Dictionary<string, XmlNode>(StringComparer.Ordinal);
                foreach (XmlNode node in _document.SelectNodes("genxml/interfacedata/genxml"))
                {
                    var key = node.SelectSingleNode("textbox/interfacekey");
                    if (key == null || string.IsNullOrWhiteSpace(key.InnerText) || originals.ContainsKey(key.InnerText))
                    {
                        throw new InvalidOperationException("The file contains missing or duplicate interface keys. Correct these in the file before saving.");
                    }
                    originals.Add(key.InnerText, node);
                }

                var providers = GetProviders();
                var providerUpdates = new Dictionary<string, XmlNode>(StringComparer.Ordinal);
                var providerAdds = new List<XmlNode>();
                var pairedOriginals = new HashSet<string>(StringComparer.Ordinal);
                foreach (var key in originals.Keys)
                {
                    if (providers.ContainsKey(key)) pairedOriginals.Add(key);
                }
                var providerKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var standaloneKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var standaloneOriginals = new HashSet<string>(StringComparer.Ordinal);
                foreach (var post in FormInfo.GetList("rulesprovidersonly"))
                {
                    var originalKey = post.GetXmlProperty("genxml/hidden/rulesoriginalkey");
                    if (originalKey != "" && (!providers.ContainsKey(originalKey) || pairedOriginals.Contains(originalKey) || !standaloneOriginals.Add(originalKey)))
                    {
                        throw new InvalidOperationException("An original provider reference is invalid. Reopen the editor and try again.");
                    }
                    if (post.GetXmlPropertyBool("genxml/hidden/rulesdeleted")) continue;
                    var sourceKey = originalKey == "" ? post.GetXmlProperty("genxml/hidden/rulescopykey") : originalKey;
                    var provider = new SimplisityInfo();
                    if (sourceKey != "")
                    {
                        if (!providers.ContainsKey(sourceKey) || pairedOriginals.Contains(sourceKey))
                        {
                            throw new InvalidOperationException("The copied provider reference is invalid. Reopen the editor and try again.");
                        }
                        provider.XMLDoc = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
                        provider.XMLDoc.AppendChild(provider.XMLDoc.ImportNode(providers[sourceKey], true));
                    }
                    foreach (var field in TextFields.Keys)
                    {
                        SetField(provider, "genxml/textbox/" + field, post.GetXmlProperty("genxml/textbox/" + field).Trim());
                    }
                    var key = provider.GetXmlProperty("genxml/textbox/interfacekey");
                    if (string.IsNullOrWhiteSpace(key) || !providerKeys.Add(key))
                    {
                        throw new InvalidOperationException("Every provider must have a non-empty, unique key.");
                    }
                    standaloneKeys.Add(key);
                    var type = post.GetXmlProperty("genxml/providertype").Trim();
                    if (type == "" || string.IsNullOrWhiteSpace(provider.GetXmlProperty("genxml/textbox/namespaceclass")) || string.IsNullOrWhiteSpace(provider.GetXmlProperty("genxml/textbox/assembly")))
                    {
                        throw new InvalidOperationException("Provider type, namespace / class and assembly are required for '" + key + "'.");
                    }
                    SetField(provider, "genxml/providertype", type);
                    SetField(provider, "genxml/dropdownlist/group", post.GetXmlProperty("genxml/dropdownlist/group").Trim());
                    foreach (var flag in new[] { "active", "onmenu" })
                    {
                        SetField(provider, "genxml/checkbox/" + flag, post.GetXmlPropertyBool("genxml/checkbox/" + flag).ToString().ToLowerInvariant());
                    }
                    var sortOrder = post.GetXmlProperty("genxml/config/sortorder").Trim();
                    int sortValue;
                    if (sortOrder != "" && !int.TryParse(sortOrder, out sortValue))
                    {
                        throw new InvalidOperationException("Provider sort order must be a whole number for '" + key + "'.");
                    }
                    SetField(provider, "genxml/config/sortorder", sortOrder);
                    foreach (var role in RoleFields.Keys)
                    {
                        var value = post.GetXmlProperty("genxml/radio/" + role);
                        if (value != "0" && value != "1" && value != "2" && (role == "securityrolesall" || value != "3"))
                        {
                            throw new InvalidOperationException("Invalid access setting for '" + role + "' on provider '" + key + "'.");
                        }
                        SetField(provider, "genxml/radio/" + role, value);
                    }
                    RemoveRoleFields(provider);
                    var providerNode = _document.ImportNode(provider.XMLDoc.DocumentElement, true);
                    if (originalKey != "") providerUpdates.Add(originalKey, providerNode);
                    else providerAdds.Add(providerNode);
                }
                foreach (var provider in providers)
                {
                    if (!pairedOriginals.Contains(provider.Key) && !standaloneOriginals.Contains(provider.Key))
                    {
                        throw new InvalidOperationException("The provider list was not fully submitted. Reopen the editor and try again.");
                    }
                }
                var entries = new List<XmlNode>();
                var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var originalKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var post in FormInfo.GetList("rulesinterfaces"))
                {
                    var originalKey = post.GetXmlProperty("genxml/hidden/rulesoriginalkey");
                    var item = new SimplisityInfo();
                    if (originalKey != "")
                    {
                        if (!originals.ContainsKey(originalKey) || !originalKeys.Add(originalKey))
                        {
                            throw new InvalidOperationException("An original interface reference is invalid. Reopen the editor and try again.");
                        }
                    }
                    var sourceKey = originalKey;
                    if (sourceKey == "")
                    {
                        sourceKey = post.GetXmlProperty("genxml/hidden/rulescopykey");
                        if (sourceKey != "" && !originals.ContainsKey(sourceKey))
                        {
                            throw new InvalidOperationException("The copied interface reference is invalid. Reopen the editor and try again.");
                        }
                    }
                    if (sourceKey != "")
                    {
                        item.XMLDoc = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
                        item.XMLDoc.AppendChild(item.XMLDoc.ImportNode(originals[sourceKey], true));
                    }
                    foreach (var field in TextFields.Keys)
                    {
                        SetField(item, "genxml/textbox/" + field, post.GetXmlProperty("genxml/textbox/" + field).Trim());
                    }
                    var key = item.GetXmlProperty("genxml/textbox/interfacekey");
                    if (string.IsNullOrWhiteSpace(key) || !keys.Add(key))
                    {
                        throw new InvalidOperationException("Every interface must have a non-empty, unique interface key.");
                    }
                    if (standaloneKeys.Contains(key))
                    {
                        throw new InvalidOperationException("Provider-only key '" + key + "' conflicts with an interface key.");
                    }
                    if (string.IsNullOrWhiteSpace(item.GetXmlProperty("genxml/textbox/namespaceclass")) || string.IsNullOrWhiteSpace(item.GetXmlProperty("genxml/textbox/assembly")))
                    {
                        throw new InvalidOperationException("Namespace / class and assembly are required for interface '" + key + "'.");
                    }
                    SetField(item, "genxml/dropdownlist/group", post.GetXmlProperty("genxml/dropdownlist/group").Trim());
                    SetField(item, "genxml/checkbox/onmenu", post.GetXmlPropertyBool("genxml/checkbox/onmenu").ToString().ToLowerInvariant());
                    SetField(item, "genxml/checkbox/active", post.GetXmlPropertyBool("genxml/checkbox/active").ToString().ToLowerInvariant());
                    foreach (var role in RoleFields.Keys)
                    {
                        var value = post.GetXmlProperty("genxml/radio/" + role);
                        if (value != "0" && value != "1" && value != "2" && (role == "securityrolesall" || value != "3"))
                        {
                            throw new InvalidOperationException("Invalid access setting for '" + role + "' on interface '" + key + "'.");
                        }
                        SetField(item, "genxml/radio/" + role, value);
                    }
                    RemoveRoleFields(item);
                    entries.Add(_document.ImportNode(item.XMLDoc.DocumentElement, true));
                    if (post.GetXmlPropertyBool("genxml/checkbox/rulesprovider"))
                    {
                        if (!providerKeys.Add(key))
                        {
                            throw new InvalidOperationException("A provider already uses the key '" + key + "'.");
                        }
                        var provider = new SimplisityInfo();
                        if (sourceKey != "" && providers.ContainsKey(sourceKey))
                        {
                            provider.XMLDoc = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
                            provider.XMLDoc.AppendChild(provider.XMLDoc.ImportNode(providers[sourceKey], true));
                        }
                        var providerType = post.GetXmlProperty("genxml/provideredit/providertype").Trim();
                        var legacyType = provider.GetXmlProperty("genxml/providertype");
                        if (providerType != "plugin" && (legacyType == "" || providerType != legacyType))
                        {
                            throw new InvalidOperationException("Select plugin or the existing provider type for '" + key + "'.");
                        }
                        foreach (var field in TextFields.Keys)
                        {
                            if (field != "defaultcommand" && (providerType == "plugin" || (field != "namespaceclass" && field != "assembly")))
                            {
                                SetField(provider, "genxml/textbox/" + field, item.GetXmlProperty("genxml/textbox/" + field));
                            }
                        }
                        SetField(provider, "genxml/textbox/defaultcommand", post.GetXmlProperty("genxml/provideredit/textbox/defaultcommand").Trim());
                        SetField(provider, "genxml/providertype", providerType);
                        SetField(provider, "genxml/dropdownlist/group", item.GetXmlProperty("genxml/dropdownlist/group"));
                        SetField(provider, "genxml/checkbox/active", item.GetXmlProperty("genxml/checkbox/active"));
                        SetField(provider, "genxml/checkbox/onmenu", "false");
                        foreach (var role in RoleFields.Keys)
                        {
                            SetField(provider, "genxml/radio/" + role, item.GetXmlProperty("genxml/radio/" + role));
                        }
                        RemoveRoleFields(provider);
                        var providerNode = _document.ImportNode(provider.XMLDoc.DocumentElement, true);
                        if (originalKey != "" && providers.ContainsKey(originalKey))
                        {
                            providerUpdates.Add(originalKey, providerNode);
                        }
                        else
                        {
                            providerAdds.Add(providerNode);
                        }
                    }
                }

                for (var index = 0; index < otherUpdates.Count; index++)
                {
                    if (otherUpdates[index] == null) continue;
                    if (_otherSectionNodes[index] == null) _document.DocumentElement.AppendChild(otherUpdates[index]);
                    else _document.DocumentElement.ReplaceChild(otherUpdates[index], _otherSectionNodes[index]);
                }
                var interfaces = _document.SelectSingleNode("genxml/interfacedata");
                if (interfaces == null)
                {
                    var element = _document.CreateElement("interfacedata");
                    element.SetAttribute("list", "true");
                    interfaces = _document.DocumentElement.AppendChild(element);
                }
                var entryIndex = 0;
                foreach (XmlNode node in interfaces.SelectNodes("genxml"))
                {
                    if (entryIndex < entries.Count)
                    {
                        interfaces.ReplaceChild(entries[entryIndex], node);
                        entryIndex += 1;
                    }
                    else
                    {
                        interfaces.RemoveChild(node);
                    }
                }
                while (entryIndex < entries.Count)
                {
                    interfaces.AppendChild(entries[entryIndex]);
                    entryIndex += 1;
                }
                var providerList = _document.SelectSingleNode("genxml/providerdata");
                if (providerList == null && providerAdds.Count > 0)
                {
                    var element = _document.CreateElement("providerdata");
                    element.SetAttribute("list", "true");
                    providerList = _document.DocumentElement.AppendChild(element);
                }
                if (providerList != null)
                {
                    foreach (XmlNode node in providerList.SelectNodes("genxml"))
                    {
                        var key = node.SelectSingleNode("textbox/interfacekey").InnerText;
                        if (providerUpdates.ContainsKey(key))
                        {
                            providerList.ReplaceChild(providerUpdates[key], node);
                        }
                        else if (pairedOriginals.Contains(key) || standaloneOriginals.Contains(key))
                        {
                            providerList.RemoveChild(node);
                        }
                    }
                    foreach (var provider in providerAdds) providerList.AppendChild(provider);
                }

                var temporaryPath = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    var settings = new XmlWriterSettings
                    {
                        Encoding = _encoding,
                        Indent = false,
                        NewLineHandling = NewLineHandling.None,
                        OmitXmlDeclaration = !(_document.FirstChild is XmlDeclaration)
                    };
                    using (var writer = XmlWriter.Create(temporaryPath, settings))
                    {
                        _document.Save(writer);
                    }
                    var savedRevision = GetRevision(File.ReadAllBytes(temporaryPath));
                    if (GetRevision(File.ReadAllBytes(_filePath)) != _revision)
                    {
                        throw new InvalidOperationException("The active rules file changed while saving. Reopen the editor before saving again.");
                    }
                    File.Replace(temporaryPath, _filePath, _filePath + ".bak");
                    _revision = savedRevision;
                }
                finally
                {
                    if (File.Exists(temporaryPath))
                    {
                        File.Delete(temporaryPath);
                    }
                }
                LoadForm(_revision);
            }
        }

        private static void SetField(SimplisityInfo item, string xpath, string value)
        {
            if (item.GetXmlProperty(xpath) != value)
            {
                item.SetXmlProperty(xpath, value);
            }
        }

        private static string GetRevision(byte[] bytes)
        {
            using (var hash = SHA256.Create())
            {
                return Convert.ToBase64String(hash.ComputeHash(bytes));
            }
        }
    }
}
