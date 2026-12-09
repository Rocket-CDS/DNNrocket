using DotNetNuke.Abstractions.Portals;
using DotNetNuke.Common;
using DotNetNuke.Common.Lists;
using DotNetNuke.Common.Utilities;
using DotNetNuke.Entities.Controllers;
using DotNetNuke.Entities.Modules;
using DotNetNuke.Entities.Portals;
using DotNetNuke.Entities.Tabs;
using DotNetNuke.Entities.Users;
using DotNetNuke.Entities.Users.Membership;
using DotNetNuke.Security;
using DotNetNuke.Security.Membership;
using DotNetNuke.Security.Roles;
using DotNetNuke.Services.FileSystem;
using DotNetNuke.Services.Localization;
using DotNetNuke.Services.Mail;
using DotNetNuke.UI.Skins;
using DotNetNuke.UI.Skins.Controls;
using DotNetNuke.UI.UserControls;
using DotNetNuke.Web.UI.WebControls;
using Newtonsoft.Json.Linq;
using RazorEngine;
using RazorEngine.Configuration;
using RazorEngine.Templating;
using Simplisity;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Remoting.Messaging;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Xml;
using static DotNetNuke.Common.Globals;

namespace DNNrocketAPI.Components
{
    public static class PortalUtils
    {
        public static int GetCurrentPortalId()
        {
            return PortalUtils.GetPortalId();
        }
        public static void DeletePortal(int portalId)
        {
            var portal = GetPortal(portalId);
            PortalController.DeletePortal(portal, "");
        }
        public static int CreatePortal(string portalName, string strPortalAlias, int userId = -1, string description = "NewPortal", string cultureCode = "en-US", bool useEmailAsUserName = true)
        {
            if (userId <= 0) userId = UserUtils.GetCurrentUserId();
            var serverPath = "";
            var childPath = "";
            var keyWords = "";
            var homeDirectory = "";
            //var template = new PortalController.PortalTemplateInfo(DNNrocketUtils.MapPath("/Portals/_default/Blank Website.template"), "en-US");
            var template = new DotNetNuke.Entities.Portals.Templates.PortalTemplateInfo(DNNrocketUtils.MapPath("/Portals/_default/Blank Website.template"), cultureCode);
            var isChild = false;

            //Create Portal
            var portalId = PortalController.Instance.CreatePortal(portalName,
                                                     userId,
                                                     description,
                                                     keyWords,
                                                     template,
                                                     homeDirectory,
                                                     strPortalAlias,
                                                     serverPath,
                                                     "",
                                                     isChild);



            // Set the Registration_UseEmailAsUserName setting correctly
            if (portalId > 0)
            {
                try
                {
                    // With this line:
                    PortalController.Instance.UpdatePortalSetting(portalId, "Registration_UseEmailAsUserName", useEmailAsUserName.ToString(), true, cultureCode, false);
                }
                catch (Exception ex)
                {
                    LogUtils.LogException(ex);
                }
            }


            return portalId;
        }

        public static void BuildPortal(int portalid, int portalAdminUserId, string buildconfigfile)
        {
            var xmlData = FileUtils.ReadFile(buildconfigfile);
            if (xmlData != "")
            {
                var sRec = new SimplisityRecord(xmlData);
                // create pages
                var nodList = sRec.XMLDoc.SelectNodes("genxml/pages/page");
                if (nodList == null || nodList.Count == 0)
                {
                    // Add HomePage Skin and Modules
                    var homeTabId = PagesUtils.GetHomePage(portalid, DNNrocketUtils.GetCurrentCulture());
                    if (homeTabId >= 0)
                    {
                        ModuleUtils.DeleteAllTabModules(homeTabId);
                    }
                }
                else
                {
                    foreach (XmlNode nod in nodList)
                    {
                        var tabid = -1;
                        var pagename = nod.SelectSingleNode("page/name").Value;
                        if (PagesUtils.PageExists(portalid, pagename))
                        {
                            tabid = PagesUtils.GetPageByTabPath(portalid, pagename);
                        }
                        else
                        {
                            tabid = PagesUtils.CreatePage(portalid, pagename);
                            var skin = nod.SelectSingleNode("page/skin").Value;
                            if (skin != "")
                            {
                                var skinlayout = nod.SelectSingleNode("page/skinlayout").Value;
                                var skincontainer = nod.SelectSingleNode("page/skincontainer").Value;
                                PagesUtils.AddPageSkin(portalid, tabid, skin, skinlayout);
                            }
                        }
                        var moduleList = nod.SelectNodes("page/modules/module");
                        foreach (XmlNode mNod in moduleList)
                        {
                            var modulename = nod.SelectSingleNode("module/name").Value;
                            var definitionname = nod.SelectSingleNode("module/definitionname").Value;
                            var modulecontainer = nod.SelectSingleNode("module/container").Value;
                            if (definitionname != "")
                            {
                                //[TODO: add required modules to containers.]
                                var dtid = ModuleUtils.GetDesktopModuleId(portalid, definitionname);
                                if (dtid > -1) ModuleUtils.AddNewModuleToTab(portalid, tabid, modulename, dtid, "", 0, 0, "");
                            }
                        }
                    }
                }
            }
            else
            {
                // Add HomePage Skin and Modules
                var homeTabId = PagesUtils.GetHomePage(portalid, DNNrocketUtils.GetCurrentCulture());
                if (homeTabId >= 0)
                {
                    ModuleUtils.DeleteAllTabModules(homeTabId);
                }
            }


            DNNrocketUtils.CreateDefaultRocketRoles(portalid);

            // Add current user as manager, if not superuser
            if (UserUtils.GetCurrentUserId() != portalAdminUserId)
            {
                UserUtils.CreateUser(portalid, UserUtils.GetCurrentUserName(), UserUtils.GetCurrentUserEmail(), DNNrocketRoles.Manager);
                var role = UserUtils.GetRoleByName(portalid, DNNrocketRoles.Premium);
                var roleid = role.GetXmlPropertyInt("genxml/roleid");
                if (roleid > 0) UserUtils.AddUserRole(portalid, UserUtils.GetCurrentUserId(), roleid);
            }

            PortalUtils.Registration(portalid, 0);
            PortalUtils.EnablePopups(portalid, false);

            BuildDefaultSystems(portalid);
        }
        public static void BuildDefaultSystems(int portalId)
        {
            var systems = new SystemLimpetList();
            foreach (var s in systems.GetSystemList())
            {
                ActivateSystem(portalId, s);
            }
        }
        public static void ActivateSystem(int portalId, SystemLimpet systemData, SimplisityInfo postInfo = null)
        {
            if (systemData != null && systemData.Exists)
            {
                var paramCmd = systemData.SystemKey + "_activate";
                var interfacekey = paramCmd.Split('_')[0];
                var rocketInterface = new RocketInterface(systemData.SystemInfo, interfacekey);
                if (rocketInterface.Exists)
                {
                    var paramInfo = new SimplisityInfo();
                    paramInfo.SetXmlProperty("genxml/hidden/portalid", portalId.ToString());
                    if (postInfo == null)
                    {
                        postInfo = new SimplisityInfo();
                        var configFileName = DNNrocketUtils.MapPath("/DesktopModules/DNNRocketModules/" + systemData.SystemKey + "/Installation/SystemInit.rules");
                        if (File.Exists(configFileName))
                        {
                            var xmlData = FileUtils.ReadFile(configFileName);
                            postInfo.XMLData = xmlData;

                            DNNrocketUtils.GetProviderReturn(paramCmd, systemData.SystemInfo, rocketInterface, postInfo, paramInfo, "/DesktopModules/DNNrocket/api", "");
                        }
                    }
                    else
                    {
                        DNNrocketUtils.GetProviderReturn(paramCmd, systemData.SystemInfo, rocketInterface, postInfo, paramInfo, "/DesktopModules/DNNrocket/api", "");
                    }
                }
            }
        }
        public static List<int> GetPortals()
        {
            var rtnList = new List<int>();
            foreach (DotNetNuke.Abstractions.Portals.IPortalInfo portal in PortalController.Instance.GetPortals())
            {
                rtnList.Add(portal.PortalId);
            }
            return rtnList;
        }

        public static int GetPortalId()
        {
            if (PortalSettings.Current == null)
            {
                // don't return a null or cause error by accident.  The calling method should test and deal with it.
                return -1;
            }
            else
            {
                return PortalSettings.Current.PortalId;
            }
        }
        public static int GetPortalIdBySiteKey(string siteKey)
        {
            try
            {
                var guid = new Guid(siteKey);
                var controller = new PortalController();
                var portal = controller.GetPortal(guid);
                if (portal == null) return -1;
                return ((DotNetNuke.Abstractions.Portals.IPortalInfo)portal).PortalId;
            }
            catch (Exception)
            {
                ///LogUtils.LogException(ex);
                return -1; // Invalid Guid.
            }
        }
        public static PortalInfo GetPortal(int portalId)
        {
            var controller = new PortalController();
            var portal = controller.GetPortal(portalId);
            return portal;
        }
        public static String GetPortalName(int portalId)
        {
            var portal = GetPortal(portalId);
            if (portal == null) return "";
            return portal.PortalName;
        }
        /// <summary>
        /// Set portal Registration type.
        /// </summary>
        /// <param name="regType"> NoRegistration = 0, PrivateRegistration = 1, PublicRegistration = 2, VerifiedRegistration = 3</param>
        public static void Registration(int portalId, int regType)
        {
            PortalInfo objPortal = PortalController.Instance.GetPortal(portalId);
            objPortal.UserRegistration = regType;
            PortalController.Instance.UpdatePortalInfo(objPortal);
        }
        public static void EnablePopups(int portalId, bool value)
        {
            PortalController.Instance.UpdatePortalSetting(portalId, "EnablePopUps", value.ToString(), true, DNNrocketUtils.GetCurrentCulture(), false);
        }
        public static void SSLSetup(int portalId, int value)
        {
            PortalController.Instance.UpdatePortalSetting(portalId, "SSLSetup", value.ToString(), true, DNNrocketUtils.GetCurrentCulture(), false);
        }
        public static void PageHeadTextUpdate(int portalId, string value)
        {
            PortalController.Instance.UpdatePortalSetting(portalId, "PageHeadText", value.ToString(), true, DNNrocketUtils.GetCurrentCulture(), false);
        }
        public static void PageHeadTextAppend(int portalId, string value)
        {
            var ps = GetPortalSettings(portalId);
            var pageHeadText = ps.PageHeadText;
            pageHeadText = pageHeadText.Replace(value, "");
            pageHeadText += value;
            PortalController.Instance.UpdatePortalSetting(portalId, "PageHeadText", pageHeadText, true, DNNrocketUtils.GetCurrentCulture(), false);
        }
        public static void UpdatePortalSetting(int portalId, string settingName, string settingValue)
        {
            try
            {
                PortalController.Instance.UpdatePortalSetting(portalId, settingName, settingValue, true, DNNrocketUtils.GetCurrentCulture(), false);
            }
            catch (Exception ex)
            {
                // Handle any exceptions
                DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
            }
        }
        public static void UseEmailAsUserName(int portalId, bool value)
        {
            UpdatePortalSetting(portalId, "Registration_UseEmailAsUserName", value.ToString());
        }
        public static PortalSettings GetPortalSettings()
        {
            return GetPortalSettings(PortalSettings.Current.PortalId);
        }
        public static PortalSettings GetPortalSettings(int portalId)
        {
            return new PortalSettings(portalId);
        }
        public static string EditorTemplate()
        {
            var portalId = PortalSettings.Current.PortalId;
            var cacheKey = "Portal" + portalId;
            var portalDataRec = (SimplisityRecord)CacheUtils.GetCache(cacheKey, portalId.ToString());
            if (portalDataRec == null)
            {
                var objCtrl = new DNNrocketController();
                var uInfo = objCtrl.GetByType(portalId, -1, "PORTAL");
                if (uInfo != null) portalDataRec = objCtrl.GetRecord(uInfo.ItemID);
                if (portalDataRec == null || portalDataRec.ItemID <= 0) return "";
            }
            return portalDataRec.GetXmlProperty("genxml/select/globaleditor");
        }

        public static int LoginTabId(int portalId)
        {
            return new PortalSettings(portalId).LoginTabId;
        }
        public static int LoginTabId()
        {
            return new PortalSettings(PortalSettings.Current.PortalId).LoginTabId;
        }
        public static int GetPortalByModuleID(int moduleId)
        {
            var objMCtrl = new DotNetNuke.Entities.Modules.ModuleController();
            var objMInfo = objMCtrl.GetModule(moduleId);
            if (objMInfo == null) return -1;
            return objMInfo.PortalID;
        }

        private static List<PortalInfo> GetAllPortals()
        {
            var pList = new List<PortalInfo>();
            var objPC = new DotNetNuke.Entities.Portals.PortalController();

            var list = objPC.GetPortals();

            if (list == null || list.Count == 0)
            {
                //Problem with DNN6 GetPortals when ran from scheduler.
                PortalInfo objPInfo;
                var flagdeleted = 0;

                for (var lp = 0; lp <= 500; lp++)
                {
                    objPInfo = objPC.GetPortal(lp);
                    if ((objPInfo != null))
                    {
                        pList.Add(objPInfo);
                    }
                    else
                    {
                        // some portals may be deleted, skip 3 to see if we've got to the end of the list.
                        // VERY weak!!! shame!! but issue with a DNN6 version only.
                        if (flagdeleted == 3) break;
                        flagdeleted += 1;
                    }
                }
            }
            else
            {
                foreach (PortalInfo p in list)
                {
                    pList.Add(p);
                }
            }


            return pList;
        }
        public static List<int> GetAllPortalIds()
        {
            var rtnList = new List<int>();
            var allportals = GetAllPortals();
            foreach (DotNetNuke.Abstractions.Portals.IPortalInfo p in allportals)
            {
                rtnList.Add(p.PortalId);
            }
            return rtnList;
        }

        public static List<SimplisityRecord> GetAllPortalRecords()
        {
            var rtnList = new List<SimplisityRecord>();
            var allportals = GetAllPortals();
            foreach (DotNetNuke.Abstractions.Portals.IPortalInfo p in allportals)
            {
                var r = new SimplisityRecord();
                r.PortalId = p.PortalId;
                r.XMLData = DNNrocketUtils.ConvertObjectToXMLString(p);
                rtnList.Add(r);
            }
            return rtnList;
        }
        public static void CreatePortalFolder(DotNetNuke.Entities.Portals.PortalSettings PortalSettings, string FolderName)
        {
            bool blnCreated = false;

            //try normal test (doesn;t work on medium trust, but avoids waiting for GetFolder.)
            try
            {
                blnCreated = System.IO.Directory.Exists(PortalSettings.HomeDirectoryMapPath + FolderName);
            }
            catch (Exception ex)
            {
                var errmsg = ex.ToString();
                blnCreated = false;
            }

            if (!blnCreated)
            {
                FolderManager.Instance.Synchronize(PortalSettings.PortalId, PortalSettings.HomeDirectory, true, true);
                var folderInfo = FolderManager.Instance.GetFolder(PortalSettings.PortalId, FolderName);
                if (folderInfo == null & !string.IsNullOrEmpty(FolderName))
                {
                    //add folder and permissions
                    try
                    {
                        FolderManager.Instance.AddFolder(PortalSettings.PortalId, FolderName);
                    }
                    catch (Exception ex)
                    {
                        var errmsg = ex.ToString();
                    }
                    folderInfo = FolderManager.Instance.GetFolder(PortalSettings.PortalId, FolderName);
                    if ((folderInfo != null))
                    {
                        int folderid = folderInfo.FolderID;
                        DotNetNuke.Security.Permissions.PermissionController objPermissionController = new DotNetNuke.Security.Permissions.PermissionController();
                        var arr = objPermissionController.GetPermissionByCodeAndKey("SYSTEM_FOLDER", "");
                        foreach (DotNetNuke.Security.Permissions.PermissionInfo objpermission in arr)
                        {
                            if (objpermission.PermissionKey == "WRITE")
                            {
                                // add READ permissions to the All Users Role
                                FolderManager.Instance.SetFolderPermission(folderInfo, objpermission.PermissionID, int.Parse(DotNetNuke.Common.Globals.glbRoleAllUsers));
                            }
                        }
                    }
                }
            }
        }

        public static void SetUserRegistration(int portalId, int value)
        {
            PortalInfo objPortal = PortalController.Instance.GetPortal(portalId);
            if (objPortal != null)
            {
                objPortal.UserRegistration = value;
                PortalController.Instance.UpdatePortalInfo(objPortal);
            }
        }
        public static int GetUserRegistration(int portalId)
        {
            PortalInfo objPortal = PortalController.Instance.GetPortal(portalId);
            if (objPortal == null)
            {
                return 0;
            }
            return objPortal.UserRegistration;
        }

        public static PortalSettings GetCurrentPortalSettings()
        {
            PortalSettings rtn = null;
            if (HttpContext.Current != null) rtn = (PortalSettings)HttpContext.Current.Items["PortalSettings"];
            if (rtn == null) rtn = PortalSettings.Current;
            if (rtn == null) rtn = GetPortalSettings(0);
            return rtn;
        }
        public static string GetDomainFromUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return string.Empty;

            // Remove protocol if present
            var cleanUrl = url.Replace("https://", "").Replace("http://", "");

            // Remove querystring if present
            var queryIndex = cleanUrl.IndexOf('?');
            if (queryIndex > -1)
                cleanUrl = cleanUrl.Substring(0, queryIndex);

            // Remove path and get just domain
            var pathIndex = cleanUrl.IndexOf('/');
            if (pathIndex > -1)
                cleanUrl = cleanUrl.Substring(0, pathIndex);

            return cleanUrl;
        }
        public static Dictionary<string, string> GetPortalAliasesWithCultureCode(int portalId)
        {
            var padic = CBO.FillDictionary<string, PortalAliasInfo>("HTTPAlias", DotNetNuke.Data.DataProvider.Instance().GetPortalAliases());
            var rtnList = new Dictionary<string, string>();
            foreach (var pa in padic)
            {
                if (((DotNetNuke.Abstractions.Portals.IPortalAliasInfo)pa.Value).PortalId == portalId)
                {
                    rtnList.Add(pa.Key, pa.Value.CultureCode);
                }
            }
            return rtnList;
        }
        public static List<string> GetPortalAliases(int portalId)
        {
            var padic = CBO.FillDictionary<string, PortalAliasInfo>("HTTPAlias", DotNetNuke.Data.DataProvider.Instance().GetPortalAliases());
            var rtnList = new List<string>();
            foreach (var pa in padic)
            {
                if (((DotNetNuke.Abstractions.Portals.IPortalAliasInfo)pa.Value).PortalId == portalId)
                {
                    rtnList.Add(pa.Key);
                }
            }
            return rtnList;
        }
        public static string DefaultPortalAlias(int portalId = -1)
        {
            return DefaultPortalAlias(portalId, "");
        }
        public static string DefaultPortalAlias(int portalId, string cultureCode)
        {
            if (portalId < 0) portalId = GetPortalId();
            var portalalias = "";
            var objCtrl = new DNNrocketController();
            var cmd = "SELECT HTTPAlias, isnull(CultureCode,'') as [CultureCode], IsPrimary FROM {databaseOwner}[{objectQualifier}PortalAlias]  WHERE portalid = " + portalId + "  for xml raw";
            var xmlList = objCtrl.ExecSqlXmlList(cmd);
            if (xmlList.Count > 0)
            {
                foreach (SimplisityRecord x in xmlList)
                {
                    var a = x.GetXmlProperty("row/@HTTPAlias");
                    var cc = x.GetXmlProperty("row/@CultureCode");
                    var isPrimary = x.GetXmlProperty("row/@IsPrimary");
                    if (cc == cultureCode && isPrimary == "1")
                    {
                        portalalias = a;
                    }
                }
            }
            if (String.IsNullOrEmpty(portalalias)) portalalias = PortalSettings.Current.DefaultPortalAlias;
            if (String.IsNullOrEmpty(portalalias))
            {
                var alias = GetPortalAliases(portalId);
                if (alias.Count > 0) portalalias = alias.First();
            }
            return portalalias;
        }

        public static void AddPortalAlias(int portalId, string portalAlias, string cultureCode = "")
        {
            try
            {
                portalAlias = portalAlias.ToLower().Replace("http://", "").Replace("https://", "");
                PortalController.Instance.AddPortalAlias(portalId, portalAlias);
                if (cultureCode != "")
                {
                    var pa = PortalAliasController.Instance.GetPortalAlias(portalAlias, portalId);
                    pa.CultureCode = cultureCode;
                    PortalAliasController.Instance.UpdatePortalAlias(pa);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        public static void DeletePortalAlias(int portalId, string portalAlias)
        {
            try
            {
                portalAlias = portalAlias.ToLower().Replace("http://", "").Replace("https://", "");
                var pa = PortalAliasController.Instance.GetPortalAlias(portalAlias, portalId);
                if (pa != null) PortalAliasController.Instance.DeletePortalAlias(pa);
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        public static void SetPrimaryPortalAlias(int portalId, string portalAlias, bool isPrimary = true)
        {
            portalAlias = portalAlias.ToLower().Replace("http://", "").Replace("https://", "");
            PortalAliasInfo newPrimaryPortalAlias = null;
            var paList = PortalAliasController.Instance.GetPortalAliasesByPortalId(portalId);
            foreach (var pa in paList)
            {
                if (pa.HTTPAlias == portalAlias)
                {
                    newPrimaryPortalAlias = pa;
                }
            }
            if (newPrimaryPortalAlias != null)
            {
                foreach (var pa in paList)
                {
                    if (pa.PortalAliasID == newPrimaryPortalAlias.PortalAliasID)
                    {
                        pa.IsPrimary = isPrimary;
                    }
                    PortalAliasController.Instance.UpdatePortalAlias(pa);
                }
            }
        }
        public static void SetSearchTabId(int portalId, int tabId)
        {
            try
            {
                PortalInfo objPortal = PortalController.Instance.GetPortal(portalId);
                objPortal.SearchTabId = tabId;
                PortalController.Instance.UpdatePortalInfo(objPortal);
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        public static void SetDefaultLanguage(int portalId, string cultureCode)
        {
            try
            {
                PortalInfo objPortal = PortalController.Instance.GetPortal(portalId);
                objPortal.DefaultLanguage = cultureCode;
                PortalController.Instance.UpdatePortalInfo(objPortal);
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        public static string GetDefaultLanguage(int portalId)
        {
            try
            {
                PortalInfo objPortal = PortalController.Instance.GetPortal(portalId);
                return objPortal.DefaultLanguage;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return "en-US";
        }
        public static string RootDomain(int portalId = -1)
        {
            var da = DefaultPortalAlias(portalId);
            var daarray = da.Split('.');
            if (daarray.Length <= 2) return da;
            var rtn1 = daarray[daarray.Length - 2] + "." + daarray[daarray.Length - 1];
            var rtnSplit = rtn1.Split('/');
            var rtn = rtnSplit[0];
            return rtn;
        }
        public static string DomainSubUrl(int portalId = -1)
        {
            var da = DefaultPortalAlias(portalId);
            var rtnSplit = da.Split('/');
            var rtn = rtnSplit[0];
            return rtn;
        }
        [Obsolete("This can cause a race condition in Razor. (avoid use) ")]
        public static string SiteGuid(int portalId)
        {
            /// I think this is slow and causes race condition.
            var ps = GetPortalSettings(portalId);
            return ps.GUID.ToString();
        }

        public static string GetPortalAlias(string lang, int portalid = -1)
        {
            if (portalid == -1) portalid = PortalSettings.Current.PortalId;
            var padic = CBO.FillDictionary<string, PortalAliasInfo>("HTTPAlias", DotNetNuke.Data.DataProvider.Instance().GetPortalAliases());

            var portalalias = DefaultPortalAlias(portalid);
            foreach (var pa in padic)
            {
                if (((DotNetNuke.Abstractions.Portals.IPortalAliasInfo)pa.Value).PortalId == portalid)
                {
                    if (lang == pa.Value.CultureCode)
                    {
                        portalalias = pa.Key;
                    }
                }
            }
            return portalalias;
        }
        public static int GetPortalIdByAlias(string portalAlias)
        {
            var padic = CBO.FillDictionary<string, PortalAliasInfo>("HTTPAlias", DotNetNuke.Data.DataProvider.Instance().GetPortalAliases());
            foreach (var pa in padic)
            {
                if (string.Equals(pa.Key, portalAlias, StringComparison.OrdinalIgnoreCase))
                {
                    return ((DotNetNuke.Abstractions.Portals.IPortalAliasInfo)pa.Value).PortalId;
                }
            }
            return -1;
        }
        public static string HomeDNNrocketDirectoryMapPath(int portalId = -1)
        {
            return HomeDirectoryMapPath(portalId).TrimEnd('\\') + "\\DNNrocket";
        }
        public static string HomeDNNrocketDirectoryRel(int portalId = -1)
        {
            return HomeDirectoryRel(portalId).TrimEnd('/') + "/DNNrocket";
        }
        public static string DNNrocketThemesDirectoryMapPath(int portalId = -1)
        {
            return HomeDirectoryMapPath(portalId).TrimEnd('\\') + "\\RocketThemes";
        }
        public static string DNNrocketThemesDirectoryRel(int portalId = -1)
        {
            return HomeDirectoryRel(portalId).TrimEnd('/') + "/RocketThemes/";
        }
        public static string TempDirectoryMapPath(int portalId = -1)
        {
            return HomeDirectoryMapPath(portalId).TrimEnd('\\') + "\\DNNrocketTemp";
        }
        public static string BackUpDirectoryMapPath(int portalId = -1)
        {
            return HomeDirectoryMapPath(portalId).TrimEnd('\\') + "\\DNNrocketBackUp";
        }
        public static string TempDirectoryRel(int portalId = -1)
        {
            return HomeDirectoryRel(portalId).TrimEnd('/') + "/DNNrocketTemp/";
        }
        public static string HomeDirectoryMapPath(int portalId)
        {
            try
            {
                if (portalId < 0)
                {
                    if (PortalSettings.Current == null)
                    {
                        LogUtils.LogError("ERROR: On HomeDirectoryMapPath(int portalId), portalId is invalid and PortalSettings.Current is null (likely called from the scheduler without a valid portalid).");
                        return string.Empty;
                    }
                    portalId = PortalSettings.Current.PortalId;
                }
                var portalInfo = PortalController.Instance.GetPortal(portalId);
                if (portalInfo == null)
                {
                    LogUtils.LogError("ERROR: On HomeDirectoryMapPath(int portalId), could not find a portal for portalId [" + portalId + "].");
                    return string.Empty;
                }
                return portalInfo.HomeDirectoryMapPath;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
                LogUtils.LogError("ERROR: On HomeDirectoryMapPath(int portalId), this often thrown from the scheudler when we do not have a valid portalid.");
                throw;
            }
        }
        public static string HomeDirectoryRel(int portalId)
        {
            try
            {
                if (portalId < 0) portalId = PortalSettings.Current.PortalId;
                var portalInfo = PortalController.Instance.GetPortal(portalId);
                return portalInfo.HomeDirectory;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
                LogUtils.LogError("ERROR: On HomeDirectoryRel(int portalId), this often thrown from the scheudler when we do not have a valid portalid.");
                throw;
            }
        }
        public static void CreateRocketDirectories(int portalId = -1)
        {
            if (PortalExists(portalId)) // check we have a portal, could be deleted
            {
                if (!Directory.Exists(TempDirectoryMapPath(portalId)))
                {
                    Directory.CreateDirectory(TempDirectoryMapPath(portalId));
                    Directory.CreateDirectory(TempDirectoryMapPath(portalId) + "\\debug");
                }
                if (!Directory.Exists(HomeDNNrocketDirectoryMapPath(portalId)))
                {
                    Directory.CreateDirectory(HomeDNNrocketDirectoryMapPath(portalId));
                }
                if (!Directory.Exists(DNNrocketThemesDirectoryMapPath(portalId)))
                {
                    Directory.CreateDirectory(DNNrocketThemesDirectoryMapPath(portalId));
                }
                if (!Directory.Exists(BackUpDirectoryMapPath(portalId)))
                {
                    Directory.CreateDirectory(BackUpDirectoryMapPath(portalId));
                }
            }
        }
        public static bool PortalExists(int portalId = -1)
        {
            var p = PortalUtils.GetPortal(portalId); // check we have a portal, could be deleted
            if (p == null) return false;
            return true;
        }
        public static void AddLanguage(int portalId, string cultureCode)
        {
            var local = new Locale { Code = cultureCode, Fallback = Localization.SystemLocale, Text = CultureInfo.GetCultureInfo(cultureCode).NativeName };

            var globalLocales = LocaleController.Instance.GetLocales(-1);
            var addLanguage = false;
            if (!globalLocales.ContainsKey(cultureCode)) addLanguage = true;
            if (addLanguage) Localization.SaveLanguage(local);

            var local2 = LocaleController.Instance.GetLocale(cultureCode);
            if (local2 != null) Localization.AddLanguageToPortal(portalId, local2.LanguageId, false);
        }
        public static void RemoveLanguage(int portalId, string cultureCode)
        {
            var portalLocales = LocaleController.Instance.GetLocales(portalId);
            var removeLanguage = false;
            if (portalLocales.ContainsKey(cultureCode) && portalLocales.Count > 1) removeLanguage = true;
            if (removeLanguage)
            {
                var local = LocaleController.Instance.GetLocale(cultureCode);
                if (local != null)
                {
                    try
                    {
                        Localization.RemoveLanguageFromPortal(portalId, local.LanguageId, false);
                    }
                    catch (Exception ex)
                    {
                        LogUtils.LogException(ex);
                    }
                }
            }
        }
        /// <summary>
        /// Updates the copyright message (footer text) for a specific portal
        /// </summary>
        /// <param name="portalId">The portal ID</param>
        /// <param name="copyrightMessage">The new copyright message</param>
        public static void UpdatePortalCopyright(int portalId, string copyrightMessage)
        {
            try
            {
                // Get the portal information
                var portalController = PortalController.Instance;
                var portal = portalController.GetPortal(portalId);

                if (portal != null)
                {
                    // Update the footer text (copyright message)
                    portal.FooterText = copyrightMessage;

                    // Save the changes
                    portalController.UpdatePortalInfo(portal);

                    // Clear cache to ensure changes take effect immediately
                    DataCache.ClearPortalCache(portalId, true);
                }
            }
            catch (Exception ex)
            {
                DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
                throw;
            }
        }

        public static string GetRootDomainUrl(int portalId = -1)
        {
            var portalAlias = DefaultPortalAlias(portalId);

            if (string.IsNullOrEmpty(portalAlias))
                return "";

            // Remove any path components (everything after the first /)
            var domainPart = portalAlias.Split('/')[0];

            // If it doesn't start with http/https, assume https
            if (!domainPart.StartsWith("http://") && !domainPart.StartsWith("https://"))
            {
                domainPart = "https://" + domainPart;
            }

            // Parse to get just the root domain
            try
            {
                var uri = new Uri(domainPart);
                var rootDomain = $"{uri.Scheme}://{uri.Host}";

                // Include port if it's not default
                if (!uri.IsDefaultPort)
                {
                    rootDomain += $":{uri.Port}";
                }

                return rootDomain;
            }
            catch (Exception)
            {
                // If URI parsing fails, return the domain part with https prefix
                return domainPart.StartsWith("http") ? domainPart : "https://" + domainPart;
            }
        }

        public static void ClearPortalContent(int portalId)
        {
            try
            {
                var portalSettings = GetPortalSettings(portalId);
                var tabController = TabController.Instance;
                var moduleController = ModuleController.Instance;
                var objCtrl = new DNNrocketController();

                // Get all tabs for the portal
                var allTabs = tabController.GetTabsByPortal(portalId).AsList();

                // Get special/system tabs that should not be deleted
                var portal = PortalController.Instance.GetPortal(portalId);
                var systemTabIds = new List<int>
        {
            portal.SplashTabId,
            portal.LoginTabId,
            portal.RegisterTabId,
            portal.UserTabId,
            portal.SearchTabId,
            portal.AdminTabId,
            portal.SuperTabId
        };

                // Remove -1 values from system tabs
                systemTabIds.RemoveAll(id => id <= 0);

                // Clear PortalLocalization HomeTabId references before deleting the home tab
                if (portal.HomeTabId > 0)
                {
                    try
                    {
                        var sql = $"UPDATE {{databaseOwner}}[{{objectQualifier}}PortalLocalization] SET HomeTabId = NULL WHERE PortalId = {portalId} AND HomeTabId = {portal.HomeTabId}";
                        objCtrl.ExecSql(sql);
                    }
                    catch (Exception ex)
                    {
                        DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
                    }
                }

                // Build a list of tabs to delete (excluding system tabs and admin children)
                var tabsToDelete = new List<TabInfo>();
                foreach (var tab in allTabs)
                {
                    // Skip system tabs
                    if (systemTabIds.Contains(tab.TabID) || tab.IsSystem)
                    {
                        continue;
                    }

                    // Skip admin child tabs
                    if (tab.ParentId == portal.AdminTabId && portal.AdminTabId > 0)
                    {
                        continue;
                    }

                    tabsToDelete.Add(tab);
                }

                // Delete modules from tabs that aren't URL-only tabs
                foreach (var tab in tabsToDelete.Where(t => string.IsNullOrEmpty(t.Url) || t.Url.StartsWith("/#")))
                {
                    try
                    {
                        var modules = moduleController.GetTabModules(tab.TabID);
                        foreach (var module in modules.Values)
                        {
                            try
                            {
                                moduleController.DeleteTabModule(tab.TabID, module.ModuleID, false);
                            }
                            catch (Exception ex)
                            {
                                DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
                    }
                }

                // Sort tabs from bottom of hierarchy to top to handle parent-child relationships
                var sortedTabs = tabsToDelete.OrderByDescending(t => t.Level).ThenByDescending(t => t.TabID).ToList();

                // First pass: Try to delete tabs using DNN API
                foreach (var tab in sortedTabs)
                {
                    try
                    {
                        // For tabs with URLs (including anchor links), clear them first
                        if (!string.IsNullOrEmpty(tab.Url))
                        {
                            tab.Url = string.Empty;
                            tabController.UpdateTab(tab);
                        }

                        // Try soft delete first (moves to recycle bin)
                        tabController.SoftDeleteTab(tab.TabID, portalSettings);
                    }
                    catch (Exception ex)
                    {
                        DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
                    }
                }

                // Second pass: Hard delete from recycle bin and force delete any remaining tabs
                foreach (var tab in sortedTabs)
                {
                    try
                    {
                        // Try hard delete
                        tabController.DeleteTab(tab.TabID, portalId, false);
                    }
                    catch (Exception ex)
                    {
                        // If DNN API fails, use direct SQL delete as last resort
                        try
                        {
                            // Delete child records first
                            objCtrl.ExecSql($"DELETE FROM {{databaseOwner}}[{{objectQualifier}}TabSettings] WHERE TabID = {tab.TabID}");
                            objCtrl.ExecSql($"DELETE FROM {{databaseOwner}}[{{objectQualifier}}TabPermission] WHERE TabID = {tab.TabID}");
                            objCtrl.ExecSql($"DELETE FROM {{databaseOwner}}[{{objectQualifier}}TabUrls] WHERE TabID = {tab.TabID}");
                            objCtrl.ExecSql($"DELETE FROM {{databaseOwner}}[{{objectQualifier}}TabModules] WHERE TabID = {tab.TabID}");
                            objCtrl.ExecSql($"DELETE FROM {{databaseOwner}}[{{objectQualifier}}TabAliasSkins] WHERE TabID = {tab.TabID}");
                            objCtrl.ExecSql($"DELETE FROM {{databaseOwner}}[{{objectQualifier}}ContentItems_Tags] WHERE ContentItemID IN (SELECT ContentItemID FROM {{databaseOwner}}[{{objectQualifier}}Tabs] WHERE TabID = {tab.TabID})");

                            // Finally delete the tab itself
                            objCtrl.ExecSql($"DELETE FROM {{databaseOwner}}[{{objectQualifier}}Tabs] WHERE TabID = {tab.TabID} AND PortalID = {portalId}");
                        }
                        catch (Exception ex2)
                        {
                            DotNetNuke.Services.Exceptions.Exceptions.LogException(ex2);
                        }
                    }
                }

                // Clear all caches
                DataCache.ClearPortalCache(portalId, true);
                DataCache.ClearTabsCache(portalId);
                DataCache.ClearModuleCache(Null.NullInteger);
            }
            catch (Exception ex)
            {
                DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
                throw;
            }
        }

        public static string GetCurrentPageSkinCssPath()
        {
            try
            {
                var ps = PortalUtils.GetPortalSettings();
                if (ps == null) return "";
                var portalId = ps.PortalId;
                var skinSrc = GetEffectiveSkinSrcForCurrentPage();
                return ConvertSkinSrcToSkinCssPath(portalId, skinSrc);
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
                return "";
            }
        }

        public static string GetCurrentPortalCssPath()
        {
            var ps = PortalUtils.GetPortalSettings();
            if (ps == null) return "";

            var homeDirectory = ps.HomeDirectory;
            if (string.IsNullOrWhiteSpace(homeDirectory))
            {
                homeDirectory = "/Portals/" + ps.PortalId + "/";
            }

            homeDirectory = homeDirectory.Replace("\\", "/");
            if (!homeDirectory.StartsWith("/"))
            {
                homeDirectory = "/" + homeDirectory;
            }

            var cssPath = homeDirectory.TrimEnd('/') + "/portal.css";
            var physicalPath = DNNrocketUtils.MapPath(cssPath);
            if (!File.Exists(physicalPath)) return "";
            return cssPath;
        }
        public static string GetEffectiveSkinSrcForCurrentPage()
        {
            var ps = PortalUtils.GetCurrentPortalSettings();
            if (ps == null)
            {
                return "";
            }

            var tabSkin = ps.ActiveTab != null ? ps.ActiveTab.SkinSrc : "";
            if (!string.IsNullOrWhiteSpace(tabSkin))
            {
                return tabSkin;
            }

            return GetPortalThemeSkinSrc(ps.PortalId);
        }
        public static string GetPortalThemeSkinSrc(int portalId)
        {
            var settings = PortalController.Instance.GetPortalSettings(portalId);
            if (settings == null)
            {
                return "";
            }

            var skinSrc = Convert.ToString(settings["DefaultPortalSkin"]);
            return skinSrc ?? "";
        }

        private static string ConvertSkinSrcToSkinCssPath(int portalId, string skinSrc)
        {
            if (string.IsNullOrWhiteSpace(skinSrc))
            {
                return "";
            }

            var normalized = skinSrc.Replace("\\", "/").TrimStart('/');

            // Convert DNN tokenized skin path to portal-relative URL
            if (normalized.StartsWith("[G]", StringComparison.OrdinalIgnoreCase))
            {
                normalized = "/Portals/_default/" + normalized.Substring(3).TrimStart('/');
            }
            else if (normalized.StartsWith("[L]", StringComparison.OrdinalIgnoreCase))
            {
                normalized = "/Portals/" + portalId + "/" + normalized.Substring(3).TrimStart('/');
            }
            else if (normalized.StartsWith("[S]", StringComparison.OrdinalIgnoreCase))
            {
                var skinRelativePath = normalized.Substring(3).TrimStart('/');
                if (skinRelativePath.StartsWith("skins/", StringComparison.OrdinalIgnoreCase))
                {
                    skinRelativePath = skinRelativePath.Substring("skins/".Length);
                }

                var portal = PortalController.Instance.GetPortal(portalId);
                var portalHomeDirectory = "/Portals/" + portalId + "/";

                if (portal != null && !string.IsNullOrWhiteSpace(portal.HomeDirectory))
                {
                    portalHomeDirectory = portal.HomeDirectory;
                }

                portalHomeDirectory = portalHomeDirectory.Replace("\\", "/").Trim();
                if (!portalHomeDirectory.StartsWith("/"))
                {
                    portalHomeDirectory = "/" + portalHomeDirectory;
                }

                portalHomeDirectory = portalHomeDirectory.TrimEnd('/');
                var portalSystemDirectory = portalHomeDirectory + "-System";

                normalized = portalSystemDirectory + "/Skins/" + skinRelativePath;
            }
            else if (!normalized.StartsWith("/"))
            {
                normalized = "/" + normalized.TrimStart('/');
            }

            // Remove skin file name (e.g. Home.ascx) and append skin.css
            var lastSlash = normalized.LastIndexOf('/');
            if (lastSlash < 0)
            {
                return "";
            }

            var skinFolder = normalized.Substring(0, lastSlash);
            return skinFolder + "/skin.css";
        }

        public static string GetCurrentScheme()
        {
            var request = System.Web.HttpContext.Current?.Request;
            if (request == null) return "https";
            return request.IsSecureConnection ? "https" : "http";
        }

        public static string GetCurrentBaseUrl()
        {
            var request = System.Web.HttpContext.Current?.Request;
            if (request == null) return "";
            var scheme = request.IsSecureConnection ? "https" : "http";
            return scheme + "://" + request.Url.Host;
        }
    }
}
