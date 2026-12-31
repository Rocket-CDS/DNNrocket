using DNNrocketAPI.Components;
using RocketPortal.Components;
using Simplisity;
using System;
using System.IO;
using System.Xml;

namespace RocketPortal.API
{
    public partial class StartConnect
    {
        private string GetSystemRules(string action = "")
        {
            var systemKey = _paramInfo.GetXmlProperty("genxml/hidden/rulessystemkey");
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
                var activeRulesPath = Path.Combine(system.SystemMapPath, "system-active.rules");
                if (!File.Exists(activeRulesPath))
                {
                    File.Copy(Path.Combine(system.SystemMapPath, "system.rules"), activeRulesPath);
                }
                if (action == "reset")
                {
                    SystemRulesEditor.ResetToInstalled(activeRulesPath);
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
                        if (_paramInfo.GetXmlProperty("genxml/hidden/rulesitemtype") == "provider") editor.AddProviderOnly();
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
    }
}
