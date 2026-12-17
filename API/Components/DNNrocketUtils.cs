using Dnn.ExportImport.Components.Common;
using Dnn.ExportImport.Components.Entities;
using DNNrocketAPI.Components;
using DNNrocketAPI.Interfaces;
using DotNetNuke.Common;
using DotNetNuke.Common.Lists;
using DotNetNuke.Common.Utilities;
using DotNetNuke.Entities.Content;
using DotNetNuke.Entities.Content.Taxonomy;
using DotNetNuke.Entities.Content.Workflow;
using DotNetNuke.Entities.Modules;
using DotNetNuke.Entities.Modules.Definitions;
using DotNetNuke.Entities.Portals;
using DotNetNuke.Entities.Tabs;
using DotNetNuke.Entities.Users;
using DotNetNuke.Framework.JavaScriptLibraries;
using DotNetNuke.Security;
using DotNetNuke.Security.Permissions;
using DotNetNuke.Security.Roles;
using DotNetNuke.Services.ClientCapability;
using DotNetNuke.Services.Exceptions;
using DotNetNuke.Services.FileSystem;
using DotNetNuke.Services.Installer.Log;
using DotNetNuke.Services.Installer.Packages;
using DotNetNuke.Services.Localization;
using DotNetNuke.Services.Scheduling;
using DotNetNuke.Services.Search.Entities;
using DotNetNuke.Services.Search.Internals;
using DotNetNuke.UI.Skins;
using DotNetNuke.Web.DDRMenu;
using Newtonsoft.Json;
using RazorEngine;
using RazorEngine.Configuration;
using RazorEngine.Templating;
using Simplisity;
using Simplisity.TemplateEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Hosting;
using System.Web.Http;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Windows.Input;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using static DotNetNuke.Security.PortalSecurity;
using Encoding = System.Text.Encoding;

namespace DNNrocketAPI.Components
{
    public static class DNNrocketUtils
    {
        /// <summary>
        /// Handles a 404 Not Found error by redirecting to the portal's defined 404 page or by returning a standard 404 response.
        /// </summary>
        public static void Handle404Exception(HttpResponse response, PortalSettings portalSetting)
        {
            if (portalSetting?.ErrorPage404 > Null.NullInteger)
            {
                string[] urlparams = { "status", "404" };
                response.Redirect(DNNrocketUtils.NavigateURL(portalSetting.ErrorPage404, "", "", urlparams));
            }
            else
            {
                response.ClearContent();
                response.TrySkipIisCustomErrors = true;
                response.StatusCode = 404;
                response.Status = "404 Not Found";
                response.Write("404 Not Found");
                response.End();
            }
        }

        /// <summary>
        /// Appends a version number based on the file's last modified date to a relative path. Useful for cache-busting CSS and JS files.
        /// </summary>
        public static string AppendFileModifiedDate(string relPath, string paramname = "v", bool useCache = true)
        {
            var c = (string)CacheUtils.GetCache(relPath);
            if (c == null || !useCache)
            {
                var fMapPath = MapPath(relPath);
                if (File.Exists(fMapPath))
                {
                    DateTime modification = File.GetLastWriteTime(fMapPath);
                    var appendchar = "?";
                    if (relPath.Contains("?")) appendchar = "&";
                    c = relPath + appendchar + paramname + "=" + modification.Ticks.ToString();
                    CacheUtils.SetCache(relPath, c);
                }
                else
                {
                    return relPath;
                }
            }
            return c;
        }
        /// <summary>
        /// Creates a dictionary for a standard API response, containing an HTML output string and an optional JSON object.
        /// </summary>
        public static Dictionary<string, object> ReturnString(string strOut, object jsonOut = null)
        {
            var rtnDic = new Dictionary<string, object>();
            rtnDic.Add("outputhtml", strOut);
            rtnDic.Add("outputjson", jsonOut);
            return rtnDic;
        }
        /// <summary>
        /// Decodes an HTML-encoded string.
        /// </summary>
        public static string HtmlOf(String htmlString)
        {
            return System.Web.HttpUtility.HtmlDecode(htmlString);
        }
        /// <summary>
        /// Decodes an HTML-encoded string.
        /// </summary>
        public static string HtmlDecode(String htmlString)
        {
            return System.Web.HttpUtility.HtmlDecode(htmlString);
        }
        /// <summary>
        /// Encodes a plain text string into an HTML-safe string.
        /// </summary>
        public static string HtmlEncode(String planStr)
        {
            return System.Web.HttpUtility.HtmlEncode(planStr);
        }
        /// <summary>
        /// Gets a request parameter from the form or query string.
        /// </summary>
        public static string RequestParam(HttpContextBase context, string paramName)
        {
            string result = null;

            if (context.Request.Form.Count != 0)
            {
                result = Convert.ToString(context.Request.Form[paramName]);
            }

            if (result == null)
            {
                return RequestQueryStringParam(context.Request, paramName);
            }

            return (result == null) ? String.Empty : result.Trim();
        }
        public static string RequestParam(HttpContextWrapper context, string paramName)
        {
            string result = null;

            if (context.Request.Form.Count != 0)
            {
                result = Convert.ToString(context.Request.Form[paramName]);
            }

            if (result == null)
            {
                return RequestQueryStringParam(context.Request, paramName);
            }

            return (result == null) ? String.Empty : result.Trim();
        }

        /// <summary>
        /// Gets a request parameter from the query string.
        /// </summary>
        public static string RequestQueryStringParam(HttpRequestBase Request, string paramName)
        {
            var result = String.Empty;

            if (Request.QueryString.Count != 0)
            {
                result = Convert.ToString(Request.QueryString[paramName]);
            }

            return (result == null) ? String.Empty : result.Trim();
        }

        public static string RequestQueryStringParam(HttpContextWrapper context, string paramName)
        {
            return RequestQueryStringParam(context.Request, paramName);
        }
        public static string RequestParam(HttpContext context, string paramName)
        {
            string result = null;

            if (context.Request.Form.Count != 0)
            {
                result = Convert.ToString(context.Request.Form[paramName]);
            }

            if (result == null)
            {
                return RequestQueryStringParam(context.Request, paramName);
            }

            return (result == null) ? String.Empty : result.Trim();
        }

        public static string RequestQueryStringParam(HttpRequest Request, string paramName)
        {
            var result = String.Empty;

            if (Request.QueryString.Count != 0)
            {
                result = Convert.ToString(Request.QueryString[paramName]);
            }

            return (result == null) ? String.Empty : result.Trim();
        }

        public static string RequestQueryStringParam(HttpContext context, string paramName)
        {
            return RequestQueryStringParam(context.Request, paramName);
        }


        /// <summary>
        /// Creates a zip archive from a folder.
        /// </summary>
        public static void ZipFolder(string folderMapPath, string zipFileMapPath)
        {
            ZipFile.CreateFromDirectory(folderMapPath, zipFileMapPath);
        }
        /// <summary>
        /// Extracts a zip archive to a specified folder.
        /// </summary>
        public static void ExtractZipFolder(string zipFileMapPath, string outFolderMapPath, bool overwrite)
        {
            if (!Directory.Exists(outFolderMapPath)) Directory.CreateDirectory(outFolderMapPath);
            if (!overwrite)
            {
                ZipFile.ExtractToDirectory(zipFileMapPath, outFolderMapPath);
            }
            else
            {
                using (var archive = ZipFile.OpenRead(zipFileMapPath))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string fullPath = Path.Combine(outFolderMapPath, entry.FullName);
                        // If it's a directory, it doesn't have a "Name".
                        if (string.IsNullOrEmpty(entry.Name))
                            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                        else
                            entry.ExtractToFile(fullPath, true);
                    }
                }
            }
        }

        /// <summary>
        /// Copy the contents of one <see cref="Stream"/> to another.  Taken from StreamUtils on SharpZipLib as stripped
        /// </summary>
        /// <param name="source">The stream to source data from.</param>
        /// <param name="destination">The stream to write data to.</param>
        /// <param name="buffer">The buffer to use during copying.</param>
        private static void ZipUtilCopy(Stream source, Stream destination, byte[] buffer)
        {

            // Ensure a reasonable size of buffer is used without being prohibitive.
            if (buffer.Length < 128)
            {
                throw new ArgumentException("Buffer is too small", "buffer");
            }

            bool copying = true;

            while (copying)
            {
                int bytesRead = source.Read(buffer, 0, buffer.Length);
                if (bytesRead > 0)
                {
                    destination.Write(buffer, 0, bytesRead);
                }
                else
                {
                    destination.Flush();
                    copying = false;
                }
            }
        }


        /// <summary>
        /// Gets a list of FileInfo objects for all files in a specified folder.
        /// </summary>
        public static List<System.IO.FileInfo> GetFiles(string FolderMapPath)
        {
            DirectoryInfo di = new DirectoryInfo(FolderMapPath);
            List<System.IO.FileInfo> files = new List<System.IO.FileInfo>();
            if (di.Exists)
            {
                foreach (System.IO.FileInfo file in di.GetFiles())
                {
                    files.Add(file);
                }
            }
            return files;
        }

        /// <summary>
        /// Gets a dictionary of regions for a given country code from a DNN list.
        /// </summary>
        public static Dictionary<string, string> GetRegionList(string countrycode, string dnnlistname = "Region")
        {
            var parentkey = "Country." + countrycode;
            var objCtrl = new DotNetNuke.Common.Lists.ListController();
            var tList = objCtrl.GetListEntryInfoDictionary(dnnlistname, parentkey);
            var rtnDic = new Dictionary<string, string>();

            foreach (var r in tList)
            {
                var datavalue = r.Value;
                var regionname = datavalue.Text;
                rtnDic.Add(datavalue.Key, regionname);
            }

            return rtnDic;
        }


        /// <summary>
        /// Gets a dictionary of all country codes and their names for a given portal.
        /// </summary>
        public static Dictionary<String, String> GetCountryCodeList(int portalId = -1)
        {
            var rtnDic = new Dictionary<String, String>();
            if (portalId == -1 && PortalSettings.Current != null) portalId = PortalSettings.Current.PortalId;
            if (portalId != -1)
            {
                var objLCtrl = new ListController();
                var l = objLCtrl.GetListEntryInfoItems("Country").ToList();
                foreach (var i in l)
                {
                    rtnDic.Add(i.Value, i.Text);
                }
            }
            return rtnDic;
        }
        /// <summary>
        /// Gets the name of a country from its country code.
        /// </summary>
        public static string GetCountryName(string countryCode, int portalId = -1)
        {
            var l = GetCountryCodeList(portalId);
            if (l.ContainsKey(countryCode)) return l[countryCode];
            return "";
        }


        /// <summary>
        /// Gets the name of a region from a combined country and region code key.
        /// </summary>
        public static string GetRegionName(string countryRegionCodeKey, string dnnlistname = "Region")
        {
            var codes = countryRegionCodeKey.Split(':');
            if (codes.Length == 2)
            {
                var countrycodesplit = codes[0].Split('.');
                if (countrycodesplit.Length == 3)
                {
                    var l = GetRegionList(countrycodesplit[1], dnnlistname);
                    if (l.ContainsKey(countryRegionCodeKey))
                    {
                        return l[countryRegionCodeKey];
                    }
                    return "";
                }
            }
            return "";
        }


        /// <summary>
        /// Gets a dictionary of enabled culture codes and their native names for a portal.
        /// </summary>
        public static Dictionary<string, string> GetCultureCodeNameList(int portalId = -1)
        {
            var rtnList = new Dictionary<string, string>();
            if (portalId == -1 && PortalSettings.Current != null) portalId = PortalSettings.Current.PortalId;
            if (portalId != -1)
            {
                var enabledLanguages = LocaleController.Instance.GetLocales(portalId);
                foreach (KeyValuePair<string, Locale> kvp in enabledLanguages)
                {
                    rtnList.Add(kvp.Value.Code, kvp.Value.NativeName);
                }
            }
            return rtnList;
        }

        /// <summary>
        /// Gets a dictionary of all culture codes and their display names available in the .NET framework.
        /// </summary>
        public static Dictionary<string, string> GetAllCultureCodeNameList()
        {
            var rtnList = new Dictionary<string, string>();

            CultureInfo[] cinfo = CultureInfo.GetCultures(CultureTypes.AllCultures & ~CultureTypes.SpecificCultures);
            foreach (CultureInfo cul in cinfo)
            {
                rtnList.Add(cul.Name, cul.DisplayName);
            }
            return rtnList;
        }

        /// <summary>
        /// Gets the display name for a given culture code.
        /// </summary>
        public static string GetCultureCodeName(string cultureCode)
        {
            var d = GetAllCultureCodeNameList();
            if (!d.ContainsKey(cultureCode)) return "";
            return d[cultureCode];
        }

        /// <summary>
        /// Gets a list of enabled culture codes for a portal.
        /// </summary>
        public static List<string> GetCultureCodeList(int portalId = -1)
        {
            var rtnList = new List<string>();
            if (portalId == -1 && PortalSettings.Current != null) portalId = PortalSettings.Current.PortalId;
            if (portalId != -1)
            {
                var enabledLanguages = LocaleController.Instance.GetLocales(portalId);
                foreach (KeyValuePair<string, Locale> kvp in enabledLanguages)
                {
                    rtnList.Add(kvp.Value.Code);
                }
            }
            return rtnList;
        }
        /// <summary>
        /// Gets a list of unique two-letter language codes (e.g., 'en', 'fr') enabled for a portal.
        /// </summary>
        public static List<string> GetPortalLanguageList(int portalId = -1)
        {
            var rtnList = new List<string>();
            foreach (var l in GetCultureCodeList(portalId))
            {
                var lc = GetLanguageCode(l);
                if (!rtnList.Contains(lc))  rtnList.Add(lc);
            }
            return rtnList;
        }        
        /// <summary>
        /// Gets a dictionary of available currencies for a portal from the 'Currency' DNN list.
        /// </summary>
        public static Dictionary<string, string> GetCurrencyList(int portalId = -1)
        {
            var rtnList = new Dictionary<string, string>();
            if (portalId == -1 && PortalSettings.Current != null) portalId = PortalSettings.Current.PortalId;
            if (portalId != -1)
            {
                var lc = new ListController();
                var lCurrency = lc.GetListEntryInfoItems("Currency");
                foreach (ListEntryInfo lei in lCurrency)
                {
                    if (!rtnList.ContainsKey(lei.Value)) rtnList.Add(lei.Value, lei.Text);
                }
            }
            return rtnList;
        }

        /// <summary>
        /// Gets a list of SimplisityInfo objects representing all available .NET cultures, including display name, code, and a flag image URL.
        /// </summary>
        public static List<SimplisityInfo> GetAllCultureCodeList()
        {
            var rtnList = new List<SimplisityInfo>();

            CultureInfo[] cinfo = CultureInfo.GetCultures(CultureTypes.AllCultures & ~CultureTypes.SpecificCultures);
            foreach (CultureInfo cul in cinfo)
            {
                var flagurl = "/DesktopModules/DNNrocket/API/images/flags/16/" + cul.Name + ".png";
                if (!File.Exists(MapPath(flagurl)))
                {
                    flagurl = "/DesktopModules/DNNrocket/API/images/flags/16/none.png";
                }
                var sni = new SimplisityInfo();
                sni.SetXmlProperty("genxml/displayname", cul.DisplayName);
                sni.SetXmlProperty("genxml/code", cul.Name);
                sni.SetXmlProperty("genxml/flagurl", flagurl);
                rtnList.Add(sni);
            }
            return rtnList;
        }


        /// <summary>
        /// Fetches the content of a URL as a string. Can optionally pass data in the request header.
        /// </summary>
        public static string GetDataResponseAsString(string dataurl, string headerFieldId = "", string headerFieldData = "")
        {
            string strOut = "";
            if (!string.IsNullOrEmpty(dataurl))
            {
                try
                {

                    // solution for exception
                    // The underlying connection was closed: Could not establish trust relationship for the SSL/TLS secure channel.
                    ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

                    System.Net.HttpWebRequest req = DotNetNuke.Common.Globals.GetExternalRequest(dataurl);
                    if (headerFieldId != "")
                    {
                        //allow a get request to pass data via the header.
                        //  This is limited to 32K by default in IIS, but can be limited to less. (So use with care!)
                        req.Headers.Add(headerFieldId, headerFieldData);
                    }
                    System.Net.WebResponse resp = req.GetResponse();
                    var s = resp.GetResponseStream();
                    if (s != null)
                    {
                        var reader = new StreamReader(s);
                        strOut = reader.ReadToEnd();
                    }
                }
                catch (Exception ex)
                {
                    strOut = "ERROR - dataurl=" + dataurl + "  ex=" + ex.ToString();
                }
            }
            else
            {
                strOut = "ERROR - No Data Url given";
            }
            return strOut;
        }


        /// <summary>
        /// Gets a localized string from a resource file.
        /// </summary>
        public static string GetLocalizedString(string Key, string resourceFileRoot, string lang)
        {
            return Localization.GetString(Key, resourceFileRoot, lang);
        }

        /// <summary>
        /// Convert Object to XML.
        /// Exmaple:
        ///     var xmlString = ConvertObjectToXMLString(p);
        ///     XElement xElement = XElement.Parse(xmlString);
        /// </summary>
        /// <param name="classObject"></param>
        /// <returns></returns>
        /// <summary>
        /// Serializes an object into an XML string.
        /// </summary>
        public static string ConvertObjectToXMLString(object classObject)
        {
            string xmlString = null;
            XmlSerializer xmlSerializer = new XmlSerializer(classObject.GetType());
            using (MemoryStream memoryStream = new MemoryStream())
            {
                xmlSerializer.Serialize(memoryStream, classObject);
                memoryStream.Position = 0;
                xmlString = new StreamReader(memoryStream).ReadToEnd();
            }
            return xmlString;
        }
        /// <summary>
        /// Convert XML to Object.
        /// Exmaple:
        ///     UserDetail userDetail = (UserDetail)ConvertXmlStringtoObject<UserDetail>(xmlString);
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="xmlString"></param>
        /// <returns></returns>
        /// <summary>
        /// Deserializes an XML string into an object of a specified type.
        /// </summary>
        public static T ConvertXmlStringtoObject<T>(string xmlString)
        {
            T classObject;

            XmlSerializer xmlSerializer = new XmlSerializer(typeof(T));
            using (StringReader stringReader = new StringReader(xmlString))
            {
                classObject = (T)xmlSerializer.Deserialize(stringReader);
            }
            return classObject;
        }
        /// <summary>
        /// Gets the version string of a DNN module.
        /// </summary>
        public static string GetModuleVersion(int moduleId)
        {
            var strVersion = "";
            var objMCtrl = new DotNetNuke.Entities.Modules.ModuleController();
            var objMInfo = objMCtrl.GetModule(moduleId);
            if (objMInfo != null)
            {
                strVersion = objMInfo.DesktopModule.Version;
            }
            return strVersion;
        }
        /// <summary>
        /// Gets the version string of an installed DNN library package.
        /// </summary>
        public static string GetLibraryVersion(string packageName)
        {
            var strVersion = "";
            var packageController = new PackageController();
            var package = packageController.GetExtensionPackage(Null.NullInteger, p => p.Name.Equals(packageName, StringComparison.OrdinalIgnoreCase));
            if (package != null)
            {
                strVersion = package.Version.ToString();
            }
            return strVersion;
        }

        /// <summary>
        /// Creates a folder using the DNN FolderManager to work around potential medium trust issues.
        /// </summary>
        public static void CreateFolder(string fullfolderPath)
        {
            // This function is to get around medium trust not allowing createfolder in .Net 2.0. 
            // DNN seems to have some work around (Not followed up on what exactly, probably security allowed in shared hosting environments for DNN except???).
            // But this leads me to have this rather nasty call to DNN FolderManager.
            // Prefered method is to us the Utils.CreateFolder function in NBrightCore.

            var blnCreated = false;
            //try normal test (doesn;t work on medium trust, but stops us forcing a "AddFolder" and suppressing the error.)
            try
            {
                blnCreated = System.IO.Directory.Exists(fullfolderPath);
            }
            catch (Exception ex)
            {
                var errmsg = ex.ToString();
                blnCreated = false;
            }

            if (!blnCreated)
            {
                try
                {
                    var f = FolderManager.Instance.AddFolder(FolderMappingController.Instance.GetFolderMapping(8), fullfolderPath);
                }
                catch (Exception ex)
                {
                    var errmsg = ex.ToString();
                    // Suppress error, becuase the folder may already exist!..NASTY!!..try and find a better way to deal with folders out of portal range!!
                }
            }
        }
        /// <summary>
        /// Creates the default set of DNNrocket roles (Collaborator, Editor, Manager, etc.) for a given portal.
        /// </summary>
        public static void CreateDefaultRocketRoles(int portalId)
        {
            CreateRole(portalId, DNNrocketRoles.Collaborator);
            CreateRole(portalId, DNNrocketRoles.Editor);
            CreateRole(portalId, DNNrocketRoles.Manager);
            CreateRole(portalId, DNNrocketRoles.Premium);
            CreateRole(portalId, DNNrocketRoles.Administrators);
        }
        /// <summary>
        /// Checks if the default 'Collaborator' role exists for a given portal.
        /// </summary>
        public static bool DefaultRoleExist(int portalId)
        {
            var role = RoleController.Instance.GetRoleByName(portalId, DNNrocketRoles.Collaborator); // use Collaborator, less likely to be created by another module.
            if (role == null) return false;
            return true;
        }
        /// <summary>
        /// Creates a new security role in a portal if it does not already exist.
        /// </summary>
        public static void CreateRole(int portalId, string roleName, string description = "", float serviceFee = 0, int billingPeriod = 0, string billingFrequency = "M", float trialFee = 0, int trialPeriod = 0, string trialFrequency = "N", bool isPublic = false, bool isAuto = false)
        {
            try
            {
                var role = RoleController.Instance.GetRoleByName(portalId, roleName);
                if (role == null)
                {
                    RoleInfo objRoleInfo = new RoleInfo();
                    objRoleInfo.PortalID = portalId;
                    objRoleInfo.RoleName = roleName;
                    objRoleInfo.RoleGroupID = Null.NullInteger;
                    objRoleInfo.Description = description;
                    objRoleInfo.ServiceFee = Convert.ToSingle(serviceFee < 0 ? 0 : serviceFee);
                    objRoleInfo.BillingPeriod = billingPeriod;
                    objRoleInfo.BillingFrequency = billingFrequency;
                    objRoleInfo.TrialFee = Convert.ToSingle(trialFee < 0 ? 0 : trialFee);
                    objRoleInfo.TrialPeriod = trialPeriod;
                    objRoleInfo.TrialFrequency = trialFrequency;
                    objRoleInfo.IsPublic = isPublic;
                    objRoleInfo.AutoAssignment = isAuto;
                    objRoleInfo.Status = RoleStatus.Approved;
                    RoleController.Instance.AddRole(objRoleInfo);                    
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        /// <summary>
        /// Gets a RoleInfo object for a role by its name.
        /// </summary>
        public static RoleInfo GetRoleByName(int portalId, string roleName)
        {
            return RoleController.Instance.GetRoleByName(portalId, roleName);
        }
        /// <summary>
        /// Grants 'EDIT' and 'DEPLOY' permissions for a specific role to a module.
        /// </summary>
        public static void AddRoleToModule(int portalId, int moduleid, int roleid)
        {
            var moduleInfo = GetModuleInfo(moduleid);
            var roleexist = false;
            var permissionID = -1;
            var PermissionsList2 = moduleInfo.ModulePermissions.ToList();
            var role = RoleController.Instance.GetRoleById(portalId, roleid);
            if (role != null)
            {
                var permissionController = new PermissionController();

                var editPermissionsList = permissionController.GetPermissionByCodeAndKey("SYSTEM_MODULE_DEFINITION", "EDIT");
                PermissionInfo editPermisison = null;
                //Edit
                if (editPermissionsList != null && editPermissionsList.Count > 0)
                {
                    editPermisison = (PermissionInfo)editPermissionsList[0];
                }


                foreach (var p in PermissionsList2)
                {
                    if (p.RoleName == role.RoleName)
                    {
                        permissionID = p.PermissionID;
                        p.AllowAccess = true;
                        roleexist = true;

                        var modulePermission = new ModulePermissionInfo(editPermisison);
                        modulePermission.RoleID = role.RoleID;
                        modulePermission.AllowAccess = true;
                        moduleInfo.ModulePermissions.Add(modulePermission);
                    }
                }

                // ADD Role
                if (!roleexist)
                {
                    ArrayList systemModuleEditPermissions = permissionController.GetPermissionByCodeAndKey("SYSTEM_MODULE_DEFINITION", "EDIT");
                    foreach (PermissionInfo permission in systemModuleEditPermissions)
                    {
                        if (permission.PermissionKey == "EDIT")
                        {
                            var objPermission = new ModulePermissionInfo(permission)
                            {
                                ModuleID = moduleInfo.DesktopModuleID,
                                RoleID = role.RoleID,
                                RoleName = role.RoleName,
                                AllowAccess = true,
                                UserID = Null.NullInteger,
                                DisplayName = Null.NullString
                            };
                            var permId = moduleInfo.ModulePermissions.Add(objPermission, true);
                            ModuleController.Instance.UpdateModule(moduleInfo);
                        }
                    }
                }


                // Check for DEPLOY 
                // This was added for upgrade on module.  I'm unsure if it's still required.
                if (!roleexist)
                {
                    ArrayList permissions = PermissionController.GetPermissionsByPortalDesktopModule();
                    foreach (PermissionInfo permission in permissions)
                    {
                        if (permission.PermissionKey == "DEPLOY")
                        {
                            var objPermission = new ModulePermissionInfo(permission)
                            {

                                ModuleID = moduleInfo.DesktopModuleID,
                                RoleID = role.RoleID,
                                RoleName = role.RoleName,
                                AllowAccess = true,
                                UserID = Null.NullInteger,
                                DisplayName = Null.NullString
                            };
                            var permId = moduleInfo.ModulePermissions.Add(objPermission, true);
                            ModuleController.Instance.UpdateModule(moduleInfo);
                        }
                    }
                }


            }
        }
        /// <summary>
        /// Removes permissions for a specific role from a module.
        /// </summary>
        public static void RemoveRoleToModule(int portalId, int moduleid, int roleid)
        {
            var moduleInfo = GetModuleInfo(moduleid);
            var roleexist = false;
            var permissionID = -1;
            var PermissionsList2 = moduleInfo.ModulePermissions.ToList();
            var role = RoleController.Instance.GetRoleById(portalId, roleid);
            if (role != null)
            {
                foreach (var p in PermissionsList2)
                {
                    if (p.RoleName == role.RoleName)
                    {
                        permissionID = p.PermissionID;
                        roleexist = true;
                    }
                }

                if (roleexist && permissionID > -1)
                {
                    moduleInfo.ModulePermissions.Remove(permissionID, role.RoleID, Null.NullInteger);
                    ModuleController.Instance.UpdateModule(moduleInfo);
                }
            }


        }

        public static Dictionary<int,string> GetTabModuleTitles(int tabid, bool getDeleted = false)
        {
            var rtnDic = new Dictionary<int, string>();
            var l = ModuleController.Instance.GetTabModules(tabid);
            foreach (var m in l)
            {
                if (getDeleted)
                {
                    rtnDic.Add(m.Value.ModuleID, m.Value.ModuleTitle);
                }
                else
                {
                    if (!m.Value.IsDeleted) rtnDic.Add(m.Value.ModuleID, m.Value.ModuleTitle);
                }
            }
            return rtnDic;
        }
        private static Dictionary<int, ModuleInfo> GetTabModules(int tabid)
        {
            return ModuleController.Instance.GetTabModules(tabid);
        }
        private static ModuleInfo GetModuleInfo(int tabid, int moduleid)
        {
            return ModuleController.Instance.GetModule(moduleid, tabid, false);
        }
        /// <summary>
        /// Updates the title of a module.
        /// </summary>
        public static void UpdateModuleTitle(int tabid, int moduleid, string title)
        {
            var modInfo = GetModuleInfo(tabid, moduleid);
            if (modInfo != null)
            {
                modInfo.ModuleTitle = title;
                ModuleController.Instance.UpdateModule(modInfo);
            }
        }
        private static ModuleInfo GetModuleInfo(int moduleId)
        {
            var objMCtrl = new DotNetNuke.Entities.Modules.ModuleController();
            var objMInfo = objMCtrl.GetModule(moduleId);
            return objMInfo;
        }
        /// <summary>
        /// Checks if a module is marked as deleted.
        /// </summary>
        public static bool ModuleIsDeleted(int tabid, int moduleid)
        {
            var modInfo = GetModuleInfo(tabid, moduleid);
            if (modInfo  != null)
            {
                return modInfo.IsDeleted;
            }
            return true;
        }
        /// <summary>
        /// Checks if a module exists on a specific tab.
        /// </summary>
        public static bool ModuleExists(int tabid, int moduleid)
        {
            var modInfo = GetModuleInfo(tabid, moduleid);
            if (modInfo == null) return false;
            return true;
        }


        /// <summary>
        /// Gets the Tab ID for a module by its unique GUID.
        /// </summary>
        public static int GetModuleTabId(Guid uniqueId)
        {
            var mod = ModuleController.Instance.GetModuleByUniqueID(uniqueId);
            if (mod != null) return mod.TabID;
            return -1;
        }
        /// <summary>
        /// Gets a TabInfo object for a given tab ID and portal ID.
        /// </summary>
        public static TabInfo GetTabInfo(int portalid, int tabid, bool ignoreCache = false)
        {
            if (tabid <= 0) return null;
            return TabController.Instance.GetTab(tabid, portalid, ignoreCache);
        }
        [Obsolete("Use GetTabInfo(int portalid, int tabid, bool ignoreCache = false) instead")]
        public static TabInfo GetTabInfo(int tabid, bool ignoreCache = false)
        {
            if (tabid <= 0) return null;
            return TabController.Instance.GetTab(tabid, PortalSettings.Current.PortalId, ignoreCache);
        }
        [Obsolete("Use GetTabInfoRecord(int portalId,int tabid, bool ignoreCache = false) instead")]
        public static SimplisityRecord GetTabInfoRecord(int tabid, bool ignoreCache = false)
        {
            var tI = GetTabInfo(tabid, ignoreCache);
            if (tI == null) return new SimplisityRecord();
            return ConvertTabInfoToRecord(tI);
        }
        public static SimplisityRecord GetTabInfoRecord(int portalId,int tabid, bool ignoreCache = false)
        {
            var tI = GetTabInfo(portalId, tabid, ignoreCache);
            if (tI == null) return new SimplisityRecord();
            return ConvertTabInfoToRecord(tI);
        }
        /// <summary>
        /// Gets a dictionary of tabs in a hierarchical (tree) structure, suitable for a dropdown list.
        /// </summary>
        public static Dictionary<int, string> GetTreeTabList(bool showAllTabs = false)
        {
            var tabList = DotNetNuke.Entities.Tabs.TabController.GetTabsBySortOrder(DotNetNuke.Entities.Portals.PortalSettings.Current.PortalId, GetCurrentCulture(), true);
            var rtnList = new Dictionary<int, string>();
            return GetTreeTabList(rtnList, tabList, 0, 0,"", showAllTabs);
        }
        /// <summary>
        /// Gets a list of all tabs in a portal as SimplisityRecord objects.
        /// </summary>
        public static List<SimplisityRecord> GetTabList(int portalId)
        {
            var rtnList = new List<SimplisityRecord>();
            var l = TabController.Instance.GetTabsByPortal(portalId);
            foreach (var t in l)
            {
                rtnList.Add(ConvertTabInfoToRecord(t.Value));
            }
            return rtnList;
        }
        private static SimplisityRecord ConvertTabInfoToRecord(TabInfo tabInfo)
        {
            var record = new SimplisityRecord();
            record.ItemID = tabInfo.TabID;
            record.SetXmlProperty("genxml/tabid", tabInfo.TabID.ToString());
            record.SetXmlProperty("genxml/tabname", tabInfo.TabName);
            record.SetXmlProperty("genxml/title", tabInfo.Title);
            record.SetXmlProperty("genxml/description", tabInfo.Description);
            record.SetXmlProperty("genxml/parentid", tabInfo.ParentId.ToString());
            record.SetXmlProperty("genxml/portalid", tabInfo.PortalID.ToString());
            record.SetXmlProperty("genxml/url", tabInfo.Url);
            record.SetXmlProperty("genxml/tabpath", tabInfo.TabPath);
            record.SetXmlProperty("genxml/isdeleted", tabInfo.IsDeleted.ToString());
            record.SetXmlProperty("genxml/issecure", tabInfo.IsSecure.ToString());
            record.SetXmlProperty("genxml/isvisible", tabInfo.IsVisible.ToString());
            record.SetXmlProperty("genxml/cultureCode", tabInfo.CultureCode);
            record.SetXmlProperty("genxml/skinsrc", tabInfo.SkinSrc);
            record.SetXmlProperty("genxml/containersrc", tabInfo.ContainerSrc);
            record.SetXmlProperty("genxml/level", tabInfo.Level.ToString());
            
            return record;
        }

        private static Dictionary<int, string> GetTreeTabList(Dictionary<int, string> rtnList, List<TabInfo> tabList, int level, int parentid, string prefix = "", bool showAllTabs = false)
        {

            if (level > 20) // stop infinate loop
            {
                return rtnList;
            }
            if (parentid > 0) prefix += "..";
            foreach (TabInfo tInfo in tabList)
            {
                var parenttestid = tInfo.ParentId;
                if (parenttestid < 0) parenttestid = 0;
                if (parentid == parenttestid)
                {
                    if (!tInfo.IsDeleted && (tInfo.TabPermissions.Count > 2 || showAllTabs))
                    {
                        rtnList.Add(tInfo.TabID, prefix + "" + tInfo.TabName);
                        GetTreeTabList(rtnList, tabList, level + 1, tInfo.TabID, prefix);
                    }
                }
            }

            return rtnList;
        }

        /// <summary>
        /// Gets a dictionary of tabs in a hierarchical structure, where the key is the TabId.
        /// </summary>
        public static Dictionary<int, string> GetTreeTabListOnTabId(bool showAllTabs = false)
        {
            var tabList = DotNetNuke.Entities.Tabs.TabController.GetTabsBySortOrder(DotNetNuke.Entities.Portals.PortalSettings.Current.PortalId, GetCurrentCulture(), true);
            var rtnList = new Dictionary<int, string>();
            return GetTreeTabListOnTabId(rtnList, tabList, 0, 0, "", showAllTabs);
        }

        private static Dictionary<int, string> GetTreeTabListOnTabId(Dictionary<int, string> rtnList, List<TabInfo> tabList, int level, int parentid, string prefix = "", bool showAllTabs = false)
        {

            if (level > 20) // stop infinate loop
            {
                return rtnList;
            }
            if (parentid > 0) prefix += "..";
            foreach (TabInfo tInfo in tabList)
            {
                var parenttestid = tInfo.ParentId;
                if (parenttestid < 0) parenttestid = 0;
                if (parentid == parenttestid)
                {
                    if (!tInfo.IsDeleted && (tInfo.TabPermissions.Count > 2 || showAllTabs))
                    {
                        rtnList.Add(tInfo.TabID, prefix + "" + tInfo.TabName);
                        GetTreeTabListOnTabId(rtnList, tabList, level + 1, tInfo.TabID, prefix);
                    }
                }
            }

            return rtnList;
        }



        /// <summary>
        /// Gets a specific value from a resource file based on the key and extension.
        /// </summary>
        public static String GetResourceString(String resourcePath, String resourceKey, String resourceExt = "Text", String lang = "")
        {
            var resDic = GetResourceData(resourcePath, resourceKey, lang);
            if (resDic != null && resDic.ContainsKey(resourceExt))
            {
                try
                {
                    return resDic[resourceExt].TrimEnd(' ');
                }
                catch (Exception)
                {
                    // This action throws an error when added to the resx while it's cached by DNN.
                }
            }
            return "";
        }

        /// <summary>
        /// Gets a dictionary of all resource values (Text, Help, etc.) for a given resource key.
        /// </summary>
        public static Dictionary<String, String> GetResourceData(String resourcePath, String resourceKey, String lang = "")
        {
            if (lang == "") lang = GetCurrentCulture();
            var ckey = resourcePath + resourceKey + lang;
            var obj = CacheUtils.GetCache(ckey);
            if (obj != null) return (Dictionary<String, String>)obj;

            var rtnList = new Dictionary<String, String>();
            var s = resourceKey.Split('.');
            if (s.Length == 2 && resourcePath != "")
            {
                var fName = s[0];
                var rKey = s[1];

                var relativefilename = GetResourceFileRelPath(resourcePath, fName, lang);
                var fullFileName = HostingEnvironment.MapPath(relativefilename);

                if (!String.IsNullOrEmpty(fullFileName) && System.IO.File.Exists(fullFileName))
                {
                    var xmlDoc = new XmlDocument();
                    xmlDoc.Load(fullFileName);
                    var xmlNodList = xmlDoc.SelectNodes("root/data[starts-with(./@name,'" + rKey + ".')]");
                    if (xmlNodList != null)
                    {
                        foreach (XmlNode nod in xmlNodList)
                        {
                            if (nod.Attributes != null)
                            {
                                var n = nod.Attributes["name"].Value;
                                if (lang == "") lang = GetCurrentCulture();
                                var rtnValue = Localization.GetString(n, relativefilename, PortalSettings.Current, lang, true);
                                if (!rtnList.ContainsKey(n.Replace(rKey + ".", "")))
                                {
                                    rtnList.Add(n.Replace(rKey + ".", ""), rtnValue);
                                }
                            }
                        }
                    }
                }

                CacheUtils.SetCache(ckey, rtnList);
            }
            return rtnList;
        }
        /// <summary>
        /// Constructs the relative path to a resource file based on path, filename, and culture code.
        /// </summary>
        public static string GetResourceFileRelPath(String resourcePath, String resourceFileName, String cultureCode = "")
        {
            if (cultureCode == "") cultureCode = GetCurrentCulture();
            var rtnList = new Dictionary<String, String>();
            var fName = Path.GetFileNameWithoutExtension(resourceFileName);
            var relativefilename = resourcePath.TrimEnd('/') + "/" + fName + ".ascx.resx";
            var fullFileName = System.Web.Hosting.HostingEnvironment.MapPath(relativefilename);
            if (String.IsNullOrEmpty(fullFileName) || !System.IO.File.Exists(fullFileName))
            {
                relativefilename = resourcePath.TrimEnd('/') + "/" + fName + ".resx";
                fullFileName = System.Web.Hosting.HostingEnvironment.MapPath(relativefilename);
            }
            if (String.IsNullOrEmpty(fullFileName) || !System.IO.File.Exists(fullFileName))
            {
                relativefilename = resourcePath.TrimEnd('/') + "/" + fName + "." + cultureCode + ".resx";
            }
            return relativefilename;
        }
        /// <summary>
        /// Gets the full physical map path for a resource file.
        /// </summary>
        public static string GetResourceFileMapPath(String resourcePath, String resourceFileName, String cultureCode = "")
        {
            var relPath = GetResourceFileRelPath(resourcePath, resourceFileName, cultureCode);
            var fullFileName = System.Web.Hosting.HostingEnvironment.MapPath(relPath);
            if (String.IsNullOrEmpty(fullFileName) || !System.IO.File.Exists(fullFileName)) return "";
            return fullFileName;
        }
        /// <summary>
        /// Extracts all key-value pairs from a .resx file that end with a specific key extension.
        /// </summary>
        public static Dictionary<string, string> ResxValues(string resourceFileName, string cultureCode, string keyExtension)
        {
            var rtnList = new Dictionary<string, string>();
            var fullFileName = MapPath(resourceFileName);
            if (!String.IsNullOrEmpty(fullFileName) && System.IO.File.Exists(fullFileName))
            {
                var xmlDoc = new XmlDocument();
                xmlDoc.Load(fullFileName);
                var xmlNodList = xmlDoc.SelectNodes("root/data");
                if (xmlNodList != null)
                {
                    foreach (XmlNode nod in xmlNodList)
                    {
                        if (nod.Attributes != null)
                        {
                            var n = nod.Attributes["name"].Value;
                            if (n.EndsWith("." + keyExtension.TrimStart('.')))
                            {
                                var s = n.Split('.');
                                if (s.Length == 2)
                                {
                                    var rKey = s[0];
                                    var rtnValue = Localization.GetString(n, resourceFileName, PortalSettings.Current, cultureCode, true);
                                    if (!rtnList.ContainsKey(rKey)) rtnList.Add(rKey, rtnValue);
                                }
                            }
                        }
                    }
                }

            }
            return rtnList;
        }


        #region "encryption"

        /// <summary>
        /// Encrypts a string using the portal's GUID as the default passkey.
        /// </summary>
        public static String Encrypt(String value, String passkey = "")
        {
            var objSec = new PortalSecurity();
            if (value == null) return "";
            if (passkey == "")
            {
                var ps = PortalUtils.GetCurrentPortalSettings();
                passkey = ps.GUID.ToString();
            }
            return objSec.Encrypt(passkey, value);
        }

        /// <summary>
        /// Decrypts a string using the portal's GUID as the default passkey.
        /// </summary>
        public static String Decrypt(String value, String passkey = "")
        {
            var objSec = new PortalSecurity();
            if (value == null) return "";
            if (passkey == "")
            {
                var ps = PortalUtils.GetCurrentPortalSettings();
                passkey = ps.GUID.ToString();
            }
            return objSec.Decrypt(passkey, value);
        }

        #endregion


        /// <summary>
        /// Deletes a cookie by setting its expiration date to the past.
        /// </summary>
        public static void DeleteCookieValue(string name)
        {
            if (HttpContext.Current != null)
            {
                HttpCookie MyCookie = new HttpCookie(name);
                MyCookie.Expires = DateTime.Now.AddDays(-10);
                MyCookie.Value = null;
                MyCookie.Path = "/";
                HttpContext.Current.Response.Cookies.Set(MyCookie);
            }
        }

        /// <summary>
        /// Sets a cookie with a specified name and value.
        /// </summary>
        public static void SetCookieValue(string name, string value)
        {
            if (value != null && HttpContext.Current != null)
            {
                HttpCookie MyCookie = new HttpCookie(name);
                MyCookie.Value = value;
                MyCookie.Path = "/";
                MyCookie.HttpOnly = false;
                HttpContext.Current.Response.Cookies.Add(MyCookie);
            }
        }

        /// <summary>
        /// Gets the value of a cookie by its name.
        /// </summary>
        public static string GetCookieValue(string name)
        {
            if (HttpContext.Current != null && HttpContext.Current.Request.Cookies[name] != null)
            {
                return HttpContext.Current.Request.Cookies[name].Value;
            }
            return "";
        }

        /// <summary>
        /// Checks if a given culture code is enabled for the current portal.
        /// </summary>
        public static bool ValidCulture(string cultureCode)
        {
            var l = GetCultureCodeList();
            return l.Contains(cultureCode);
        }

        /// <summary>
        /// Sets the editing culture by storing it in a cookie.
        /// </summary>
        public static string SetEditCulture(string editlang)
        {
            if (!ValidCulture(editlang)) editlang = GetCurrentCulture();
            SetCookieValue("simplisity_editlanguage", editlang);
            return editlang;
        }

        /// <summary>
        /// Gets the current editing culture from the URL parameter 'editlang' or the 'simplisity_editlanguage' cookie.
        /// </summary>
        public static string GetEditCulture()
        {
            if (HttpContext.Current != null && HttpContext.Current.Request != null)
            {
                // use url param first.  This is important on changing languages through DNN.
                if (HttpContext.Current.Request.QueryString["editlang"] != null)
                {
                    return HttpContext.Current.Request.QueryString["editlang"];
                }
                // no url language, look in the cookies.
                if (HttpContext.Current.Request.Cookies["simplisity_editlanguage"] != null)
                {
                    var l = GetCultureCodeList();
                    var rtnlang = HttpContext.Current.Request.Cookies["simplisity_editlanguage"].Value;
                    if (rtnlang == null || rtnlang == "" || !l.Contains(rtnlang))
                    {
                        if (l.Count >= 1)
                        {
                            rtnlang = l.First();
                        }
                    }
                    return rtnlang;
                }
            }
            // default to system thread, but in API this may be wrong.
            CultureInfo currentCulture = Thread.CurrentThread.CurrentCulture;
            return currentCulture.Name;
        }
        /// <summary>
        /// Sets the current thread's culture and updates the 'language' and 'simplisity_language' cookies.
        /// </summary>
        public static void SetCurrentCulture(string cultureCode)
        {
            SetCookieValue("language", cultureCode);
            SetCookieValue("simplisity_language", cultureCode);
            Thread.CurrentThread.CurrentCulture = new CultureInfo(cultureCode);
        }
        public static void SetCurrentCulture()
        {
            if (HttpContext.Current != null && HttpContext.Current.Request != null)
            {
                // use url param first.  This is important on changing languages through DNN.
                if (HttpContext.Current.Request.QueryString["language"] != null)
                {
                    SetCurrentCulture(HttpContext.Current.Request.QueryString["language"]);
                }
                else
                {
                    // no url language, look in the cookies.
                    var l = GetCultureCodeList();
                    var rtnlang = HttpContext.Current.Request.Cookies["language"].Value;
                    if (rtnlang == null || rtnlang == "" || !l.Contains(rtnlang))
                    {
                        if (l.Count >= 1)
                        {
                            rtnlang = l.First();
                        }
                    }
                    SetCurrentCulture(rtnlang);
                }
            }
            // default to system thread, but in API this may be wrong.
            CultureInfo currentCulture = Thread.CurrentThread.CurrentCulture;
            SetCurrentCulture(currentCulture.Name);
        }


        /// <summary>
        /// Gets the name of the current thread's culture.
        /// </summary>
        public static string GetCurrentCulture()
        {
            // The API maybe wrong, so this should be set by code.
            CultureInfo currentCulture = Thread.CurrentThread.CurrentCulture;
            return currentCulture.Name;
        }

        /// <summary>
        /// Gets the country code part (e.g., 'US') from the current culture.
        /// </summary>
        public static string GetCurrentCountryCode()
        {
            var cc = GetCurrentCulture();
            return GetCountryCode(cc);
        }
        /// <summary>
        /// Extracts the country code part from a full culture code.
        /// </summary>
        public static string GetCountryCode(string cultureCode)
        {
            var cc = cultureCode;
            var c = cc.Split('-');
            var rtn = "";
            if (c.Length > 0) rtn = c[c.Length - 1];
            return rtn;
        }

        /// <summary>
        /// Gets the language code part (e.g., 'en') from the current culture.
        /// </summary>
        public static string GetCurrentLanguageCode()
        {
            var cc = GetCurrentCulture();
            var c = cc.Split('-');
            var rtn = "";
            if (c.Length > 0) rtn = c[0];
            return rtn;
        }
        /// <summary>
        /// Extracts the language code part from a full culture code.
        /// </summary>
        public static string GetLanguageCode(string cultureCode)
        {
            var cc = cultureCode;
            var c = cc.Split('-');
            var rtn = "";
            if (c.Length > 0) rtn = c[0];
            return rtn;
        }
        /// <summary>
        /// Returns the relative path to the system theme image directory.
        /// </summary>
        public static string SystemThemeImgDirectoryRel()
        {
            return "/DesktopModules/RocketThemes/idximg";
        }
        /// <summary>
        /// Returns the physical map path to the system theme image directory.
        /// </summary>
        public static string SystemThemeImgDirectoryMapPath()
        {
            return DNNrocketUtils.MapPath(SystemThemeImgDirectoryRel());
        }
        /// <summary>
        /// Converts a relative web path to a physical file system path.
        /// </summary>
        public static string MapPath(string relpath)
        {
            if (String.IsNullOrWhiteSpace(relpath)) return "";
            relpath = "/" + relpath.TrimStart('/');
            return System.Web.Hosting.HostingEnvironment.MapPath(relpath);
        }
        /// <summary>
        /// Converts a physical file system path back to a relative web path.
        /// </summary>
        public static string MapPathReverse(string fullMapPath)
        {
            if (String.IsNullOrWhiteSpace(fullMapPath)) return "";

            // Get the physical application path once and cache it
            var physicalAppPath = HttpContext.Current?.Request?.PhysicalApplicationPath;
            if (String.IsNullOrEmpty(physicalAppPath)) return "";

            // Ensure consistent path separators and normalize paths
            var normalizedFullPath = Path.GetFullPath(fullMapPath).Replace('\\', '/');
            var normalizedAppPath = Path.GetFullPath(physicalAppPath).Replace('\\', '/').TrimEnd('/');

            // Check if the full path starts with the application path
            if (!normalizedFullPath.StartsWith(normalizedAppPath, StringComparison.OrdinalIgnoreCase))
            {
                // Path is not within the application - return as-is or handle as needed
                return fullMapPath;
            }

            // Remove the application path and ensure it starts with "/"
            var relativePath = normalizedFullPath.Substring(normalizedAppPath.Length);
            return relativePath.StartsWith("/") ? relativePath : "/" + relativePath;
        }

        /// <summary>
        /// Gets the email address of the specified portal or the current portal.
        /// </summary>
        public static string Email(int portalId = -1)
        {
            if (portalId >= 0)
                return PortalUtils.GetPortalSettings(portalId).Email;
            else
                return PortalSettings.Current.Email;
        }

        /// <summary>
        /// Gets the entity type code from an interface's info, defaulting to the uppercase interface key if not specified.
        /// </summary>
        public static string GetEntityTypeCode(SimplisityInfo interfaceInfo)
        {
            var rtn = "";
            if (interfaceInfo != null)
            {
                rtn = interfaceInfo.GetXmlProperty("genxml/textbox/entitytypecode");
                if (rtn == "")
                {
                    rtn = interfaceInfo.GetXmlProperty("genxml/textbox/interfacekey").ToUpper();
                }
            }
            return rtn;
        }

        /// <summary>
        /// Generates a unique file name for a given folder by appending an index if the file already exists.
        /// </summary>
        public static string GetUniqueFileName(string fileName, string folderMapPath, int idx = 1, string originalFileName = "")
        {
            if (originalFileName == "") originalFileName = fileName;

            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
            {
                fileName = fileName.Replace(c, '_');
            }
            if (File.Exists(folderMapPath + "\\" + fileName))
            {
                fileName = GetUniqueFileName(Path.GetFileNameWithoutExtension(originalFileName) + idx + Path.GetExtension(originalFileName), folderMapPath, idx + 1, originalFileName);
            }
            return fileName;
        }


        /// <summary>
        /// Encrypts a file name and replaces any invalid file name characters.
        /// </summary>
        public static string EncryptFileName(string encryptkey, string fileName)
        {
            var fn = GeneralUtils.Encrypt(encryptkey, fileName);
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
            {
                fn = fn.Replace(c, '_');
            }
            return fn;
        }

        /// <summary>
        /// Gets a system's SimplisityInfo data by its system key.
        /// </summary>
        public static SimplisityInfo GetSystemByName(string systemkey)
        {
            var objCtrl = new DNNrocketController();
            return objCtrl.GetByGuidKey(-1, -1, "SYSTEM", systemkey);
        }
        /// <summary>
        /// Use the First DNN Module definition as the DNNrocket systemkey
        /// </summary>
        /// <param name="moduleId"></param>
        /// <param name="tabId"></param>
        /// <returns></returns>
        /// <summary>
        /// Gets the DNNrocket system key associated with a module, derived from its module name (e.g., 'systemkey_interfacekey').
        /// </summary>
        public static string GetModuleSystemKey(int moduleId, int tabId)
        {
            var cacheKey = "systemkey.moduleid" + moduleId + ".tabid" + tabId;
            var systemKey = (string)CacheUtils.GetCache(cacheKey);
            if (systemKey == null)
            {
                systemKey = "";
                var moduleInfo = ModuleController.Instance.GetModule(moduleId, tabId, false);
                var desktopModule = moduleInfo.DesktopModule;
                var moduleName = desktopModule.ModuleName.ToLower();  // Use the module name as DNNrocket interface key.
                var mlist = moduleName.Split('_');
                if (mlist.Length == 2)
                {
                    systemKey = mlist[0];
                    CacheUtils.SetCache(cacheKey, systemKey);
                }
            }
            return  systemKey;
        }
        /// <summary>
        /// Use the module name as DNNrocket interface key.
        /// </summary>
        /// <param name="moduleId"></param>
        /// <param name="tabId"></param>
        /// <returns></returns>
        /// <summary>
        /// Gets the DNNrocket interface key associated with a module, derived from its module name (e.g., 'systemkey_interfacekey').
        /// </summary>
        public static string GetModuleInterfaceKey(int moduleId, int tabId)
        {
            var cacheKey = "interfacekey.moduleid" + moduleId + ".tabid" + tabId;
            var interfacekey = (string)CacheUtils.GetCache(cacheKey);
            if (interfacekey == null)
            {
                var moduleInfo = ModuleController.Instance.GetModule(moduleId, tabId, false);
                var desktopModule = moduleInfo.DesktopModule;
                var moduleName = desktopModule.ModuleName.ToLower();  // Use the module name as DNNrocket interface key.
                var mlist = moduleName.Split('_');
                interfacekey = moduleName;
                if (mlist.Length == 2)
                {
                    interfacekey = mlist[1];
                    CacheUtils.SetCache(cacheKey, interfacekey);
                }
            }
            return interfacekey;
        }
        /// <summary>
        /// Gets a list of all non-deleted module IDs in a portal.
        /// </summary>
        public static List<int> GetAllModulesInPortal(int portalId)
        {
            var rtn = new List<int>();
            var modules = ModuleController.Instance.GetModules(portalId);

            if (modules != null)
            {
                foreach (object obj in modules)
                {
                    var module = obj as ModuleInfo;
                    if (module != null && !module.IsDeleted)
                    {
                        rtn.Add(module.ModuleID);
                    }
                }
            }

            return rtn;
        }
        /// <summary>
        /// Gets a list of all non-deleted module IDs on a specific page (tab).
        /// </summary>
        public static List<int> GetAllModulesOnPage(int tabId)
        {
            var rtn = new List<int>();
            var l = ModuleController.Instance.GetTabModules(tabId);
            foreach (var m in l)
            {
                if (!m.Value.IsDeleted) rtn.Add(m.Value.ModuleID);
            }
            return rtn;
        }

        /// <summary>
        /// Gets the system information for a module, caching the result.
        /// </summary>
        public static SimplisityInfo GetModuleSystemInfo(string systemkey, int moduleId, bool loadSystemXml = true)
        {
            var objCtrl = new DNNrocketController();

            var systemInfo = (SimplisityInfo)CacheUtils.GetCache(systemkey + "modid" + moduleId);
            if (systemInfo == null)
            {
                systemInfo = objCtrl.GetByGuidKey(-1, -1, "SYSTEM", systemkey);
                if (systemInfo != null) CacheUtils.SetCache(systemkey + "modid" + moduleId, systemInfo);
            }
            if (systemInfo == null && loadSystemXml)
            {
                // no system data, so must be new install.
                var sData = new SystemLimpetList(); // load XML files.
                systemInfo = objCtrl.GetByGuidKey(-1, -1, "SYSTEM", systemkey);
                if (systemInfo != null) CacheUtils.SetCache(systemkey + "modid" + moduleId, systemInfo);
            }
            return systemInfo;
        }
        /// <summary>
        /// Executes a command on an API provider (APInterface) and returns the result.
        /// </summary>
        public static Dictionary<string, object> GetProviderReturn(string paramCmd, SimplisityInfo systemInfo, RocketInterface rocketInterface, SimplisityInfo postInfo, SimplisityInfo paramInfo, string templateRelPath, string editlang)
        {
            var rtnDic = new Dictionary<string, object>();
            var systemkey = "";
            if (systemInfo != null)
            {
                systemkey = systemInfo.GetXmlProperty("genxml/systemkey");
                if (systemkey == "") systemkey = systemInfo.GUIDKey; // legancy (may not be needed)
            }
            if (systemkey == "" || systemkey == "systemapi" || systemkey == "login")
            {
                if (rocketInterface.Exists && (rocketInterface.Assembly == "" || rocketInterface.NameSpaceClass == ""))
                {
                    var ajaxprov = APInterface.GetInstance("DNNrocketSystemData", "DNNrocket.System.StartConnect");
                    rtnDic = ajaxprov.ProcessCommand(paramCmd, systemInfo, null, postInfo, paramInfo, editlang);
                }
                else
                {
                    var ajaxprov = APInterface.GetInstance(rocketInterface.Assembly, rocketInterface.NameSpaceClass);
                    rtnDic = ajaxprov.ProcessCommand(paramCmd, systemInfo, rocketInterface.Info, postInfo, paramInfo, editlang);
                }

            }
            else
            {
                if (systemkey != "")
                {
                    // Run API Provider.
                    rtnDic.Add("outputhtml", "API not found: " + systemkey);
                    if (systemInfo != null)
                    {
                        if (rocketInterface.Exists)
                        {
                            var controlRelPath = rocketInterface.TemplateRelPath;
                            if (controlRelPath == "") controlRelPath = templateRelPath;
                            if (rocketInterface.Assembly == "" || rocketInterface.NameSpaceClass == "")
                            {
                                rtnDic.Remove("outputhtml");
                                rtnDic.Add("outputhtml", "No assembly or namespaceclass defined: " + systemkey + " : " + rocketInterface.Assembly + "," + rocketInterface.NameSpaceClass);
                            }
                            else
                            {
                                var ajaxprov = APInterface.GetInstance(rocketInterface.Assembly, rocketInterface.NameSpaceClass);
                                if (ajaxprov != null) 
                                    rtnDic = ajaxprov.ProcessCommand(paramCmd, systemInfo, rocketInterface.Info, postInfo, paramInfo, editlang);
                                else
                                {
                                    rtnDic.Remove("outputhtml");
                                    rtnDic.Add("outputhtml", "Provider Does Not Exists: " + rocketInterface.Assembly + ", " + rocketInterface.NameSpaceClass);
                                }
                            }
                        }
                        else
                        {
                            rtnDic.Remove("outputhtml");
                            rtnDic.Add("outputhtml", "interfacekey not found: ");
                        }
                    }
                    else
                    {
                        rtnDic.Remove("outputhtml");
                        rtnDic.Add("outputhtml", "No valid system found: " + systemkey);
                    }
                }
            }
            return rtnDic;
        }

        /// <summary>
        /// Executes the 'BeforeEvent' method on all active event providers for a system.
        /// </summary>
        public static Dictionary<string, object> EventProviderBefore(string paramCmd, SystemLimpet systemData, SimplisityInfo postInfo, SimplisityInfo paramInfo, string editlang)
        {
            var rtnDic = new Dictionary<string, object>();
            if (!systemData.Exists) return rtnDic;  // for systemadmin this may be null
            foreach (var rocketInterface in systemData.EventList)
            {
                if (rocketInterface.IsActive && rocketInterface.IsProvider("eventprovider") && rocketInterface.Assembly != "" && rocketInterface.NameSpaceClass != "")
                {
                    try
                    {
                        var ajaxprov = EventInterface.GetInstance(rocketInterface.Assembly, rocketInterface.NameSpaceClass);
                        if (ajaxprov != null) rtnDic = ajaxprov.BeforeEvent(paramCmd, systemData, rocketInterface.Info, postInfo, paramInfo, editlang);
                    }
                    catch (Exception ex)
                    {
                        var err = ex.ToString();  // ignore event provider errors.  The error trap should be in the provider.
                    }
                }
            }
            return rtnDic;
        }

        /// <summary>
        /// Executes the 'AfterEvent' method on all active event providers for a system.
        /// </summary>
        public static Dictionary<string, object> EventProviderAfter(string paramCmd, SystemLimpet systemData, SimplisityInfo postInfo, SimplisityInfo paramInfo, string editlang)
        {
            var rtnDic = new Dictionary<string, object>();
            if (!systemData.Exists) return rtnDic;  // for systemadmin this may be null
            foreach (var rocketInterface in systemData.EventList)
            {
                if (rocketInterface.IsActive && rocketInterface.IsProvider("eventprovider") && rocketInterface.Assembly != "" && rocketInterface.NameSpaceClass != "")
                {
                    try
                    {
                        var ajaxprov = EventInterface.GetInstance(rocketInterface.Assembly, rocketInterface.NameSpaceClass);
                        if (ajaxprov != null) rtnDic = ajaxprov.AfterEvent(paramCmd, systemData, rocketInterface.Info, postInfo, paramInfo, editlang);
                    }
                    catch (Exception ex)
                    {
                        var err = ex.ToString();  // ignore event provider errors.  The error trap should be in the provider.
                    }
                }
            }
            return rtnDic;
        }

        /// <summary>
        /// Render the image select template
        /// </summary>
        /// <param name="imagesize"></param>
        /// <param name="selectsingle"></param>
        /// <param name="autoreturn"></param>
        /// <param name="uploadFolder">this can be a full relative path or a single folder name at portal level in DNNrocket folder "/Portals/<portal>/DNNrocket/<uploadFolder>"</param>
        /// <param name="razorTemplateName"></param>
        /// <param name="templateControlRelPath"></param>
        /// <param name="themeFolder"></param>
        /// <returns></returns>
        /// <summary>
        /// Renders an image selection interface using a specified Razor template.
        /// </summary>
        public static string RenderImageSelect(string systemkey, string imageFolderRel, bool selectsingle = true, bool autoreturn = false)
        {

            string razorTemplateName = "ImageSelect.cshtml";
            string templateControlRelPath = "/DesktopModules/DNNrocket/images/";
            string themeFolder = "config-w3";
            var imageFolderMapPath = DNNrocketUtils.MapPath(imageFolderRel);

            var imageModel = new SimplisityRazor();

            imageModel.SetSetting("selectsingle", selectsingle.ToString());
            imageModel.SetSetting("autoreturn", autoreturn.ToString());
            imageModel.SetSetting("imagesize", "120");
            imageModel.SetSetting("imagefolderrel", imageFolderRel);
            imageModel.SetSetting("systemkey", systemkey);            

            var imgList = new List<object>();
            foreach (var i in DNNrocketUtils.GetFiles(imageFolderMapPath))
            {
                imgList.Add(i.Name);
            }
            imageModel.List = imgList;

            var strOut = "<div id='dnnrocket_imageselectwrapper'>";
            var razorTempl = RenderRazorUtils.GetSystemRazorTemplate(systemkey, razorTemplateName, templateControlRelPath, themeFolder, DNNrocketUtils.GetCurrentCulture(), "1.0", true);
            var pr = RenderRazorUtils.RazorProcess(imageModel, razorTempl, false);
            if (pr.IsValid) strOut = pr.RenderedText;

            strOut += "</div>";
            return strOut;
        }


        public static string RenderDocumentSelect(ModuleParams moduleParams, bool selectsingle = true, bool autoreturn = false)
        {
            return RenderDocumentSelect(moduleParams.SystemKey, moduleParams.DocumentFolderRel, selectsingle, autoreturn);
        }
        /// <summary>
        /// Renders a document selection interface using a specified Razor template.
        /// </summary>
        public static string RenderDocumentSelect(string systemkey, string documentFolderRel, bool selectsingle = true, bool autoreturn = false)
        {
            string razorTemplateName = "DocSelect.cshtml";
            string templateControlRelPath = "/DesktopModules/DNNrocket/documents/";
            string themeFolder = "config-w3";

            var docModel = new SimplisityRazor();

            docModel.GetSettingBool("selectsingle", selectsingle);
            docModel.GetSettingBool("autoreturn", autoreturn);
            docModel.SetSetting("documentfolderrel", documentFolderRel);
            docModel.SetSetting("systemkey", systemkey);

            var docList = new List<object>();
            foreach (var i in DNNrocketUtils.GetFiles(DNNrocketUtils.MapPath(documentFolderRel)))
            {
                var sInfo = new SimplisityInfo();
                sInfo.SetXmlProperty("genxml/name", i.Name);
                sInfo.SetXmlProperty("genxml/relname", documentFolderRel + "/" + i.Name);
                sInfo.SetXmlProperty("genxml/fullname", i.FullName);
                sInfo.SetXmlProperty("genxml/extension", i.Extension);
                sInfo.SetXmlProperty("genxml/directoryname", i.DirectoryName);
                sInfo.SetXmlProperty("genxml/lastwritetime", i.LastWriteTime.ToShortDateString());
                docList.Add(sInfo);
            }
            docModel.List = docList;

            var strOut = "<div id='dnnrocket_documentselectwrapper'>";
            var razorTempl = RenderRazorUtils.GetSystemRazorTemplate(systemkey, razorTemplateName, templateControlRelPath, themeFolder, DNNrocketUtils.GetCurrentCulture());
            var pr = RenderRazorUtils.RazorProcess(docModel, razorTempl, false);
            if (pr.IsValid) strOut += pr.RenderedText;
            strOut += "</div>";
            return strOut;
        }

        /// <summary>
        /// Forces a file to be downloaded by the browser.
        /// </summary>
        public static void ForceDocDownload(string docFilePath, string fileName, HttpResponse response)
        {
            if (File.Exists(docFilePath) & !String.IsNullOrEmpty(fileName))
            {
                try
                {

                    response.AppendHeader("content-disposition", "attachment; filename=" + fileName);
                    response.ContentType = "application/octet-stream";
                    response.WriteFile(docFilePath);
                    response.End();
                }
                catch (Exception ex)
                {
                    // will cause a exception on the respone.End.  Just ignore.
                    var msg = ex.ToString();
                }
            }


        }

        /// <summary>
        /// Forces a string of data to be downloaded by the browser as a file.
        /// </summary>
        public static void ForceStringDownload(HttpResponse response, string fileName, string fileData)
        {
            response.AppendHeader("content-disposition", "attachment; filename=" + fileName);
            response.ContentType = "application/octet-stream";
            response.Write(fileData);
            response.End();
        }

        /// <summary>
        /// Updates the XPath for a list of fields in a SimplisityRecord based on their type and name.
        /// </summary>
        public static SimplisityRecord UpdateFieldXpath(SimplisityInfo postInfo, SimplisityRecord record, string listname)
        {
            record.RemoveRecordList(listname);
            List<SimplisityRecord> fieldList = postInfo.GetRecordList(listname);
            var lp = 1;
            foreach (var f in fieldList)
            {
                var localized = f.GetXmlPropertyBool("genxml/checkbox/localized");
                var xpath = f.GetXmlProperty("genxml/hidden/xpath");
                var size = f.GetXmlProperty("genxml/select/size");
                var label = f.GetXmlProperty("genxml/lang/genxml/textbox/label");
                var defaultValue = f.GetXmlProperty("genxml/textbox/defaultvalue");
                var defaultBool = f.GetXmlPropertyBool("genxml/textbox/defaultvalue");
                var attributes = f.GetXmlProperty("genxml/textbox/attributes");
                var isonlist = f.GetXmlPropertyBool("genxml/checkbox/isonlist");
                var fieldname = f.GetXmlProperty("genxml/textbox/name");

                if (f.GetXmlProperty("genxml/select/type").ToLower() == "textbox")
                {
                    xpath = "genxml/textbox/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }
                if (f.GetXmlProperty("genxml/select/type").ToLower() == "textboxdate")
                {
                    xpath = "genxml/textbox/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }
                if (f.GetXmlProperty("genxml/select/type").ToLower() == "textarea")
                {
                    xpath = "genxml/textbox/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }
                if (f.GetXmlProperty("genxml/select/type").ToLower() == "checkbox")
                {
                    xpath = "genxml/checkbox/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }
                if (f.GetXmlProperty("genxml/select/type").ToLower() == "dropdown")
                {
                    xpath = "genxml/select/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }
                if (f.GetXmlProperty("genxml/select/type").ToLower() == "radiolist")
                {
                    xpath = "genxml/select/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }
                if (f.GetXmlProperty("genxml/select/type").ToLower() == "checkboxlist")
                {
                    xpath = "genxml/select/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }
                if (f.GetXmlProperty("genxml/select/type").ToLower() == "richtext" || f.GetXmlProperty("genxml/select/type") == "")
                {
                    xpath = "genxml/textbox/" + f.GetXmlProperty("genxml/textbox/name").Trim(' ').ToLower();
                }

                if (localized) xpath = "genxml/lang/" + xpath;

                if (xpath != "")
                {
                    f.SetXmlProperty("genxml/hidden/xpath", xpath);
                    record.AddRecordListItem(listname, f);
                }
                lp += 1;
            }
            return record;
        }


        /// <summary>
        /// Generates a new backup file name, based on the date and time.  (May not be unique)
        /// </summary>
        /// <returns></returns>
        /// <summary>
        /// Generates a new backup file name in a structured backup directory, based on the current date and time.
        /// </summary>
        public static string BackUpNewFileName(string backupRootFolder, string moduleName, string fileAppendix = "BackUp.xml")
        {
            if (!Directory.Exists(PortalUtils.BackUpDirectoryMapPath() + "\\" +  backupRootFolder))
            {
                Directory.CreateDirectory(PortalUtils.BackUpDirectoryMapPath() + "\\" + backupRootFolder);
            }            
            if (!Directory.Exists(PortalUtils.BackUpDirectoryMapPath() + "\\" + backupRootFolder + "\\" + moduleName))
            {
                Directory.CreateDirectory(PortalUtils.BackUpDirectoryMapPath() + "\\" + backupRootFolder + "\\" + moduleName);
            }
            return PortalUtils.BackUpDirectoryMapPath() + "\\" + backupRootFolder + "\\" + moduleName + "\\" + DateTime.Now.ToFileTime() + "_" + fileAppendix;
        }


        /// <summary>
        /// Recycles a web site Application Pool (including the current web site).
        /// Requires to reference Microsoft.Web.Administration and System.Web.Hosting.
        /// IMPORTANT: The IIS user requires extended permissions to recycle application pool(s).
        /// </summary>
        /// <param name="siteName">The site name: leave it NULL to recycle the current site's App Pool.</param>
        /// <returns>TRUE if the site's App Pool has been recycled; FALSE if no site has been found with the given name.</returns>
        /// <summary>
        /// Recycles the application pool by 'touching' the web.config file.
        /// </summary>
        public static bool RecycleApplicationPool(string siteName = null)
        {
            try
            {
                RetryableAction.Retry5TimesWith2SecondsDelay(() => File.SetLastWriteTime(Globals.ApplicationMapPath + "\\web.config", DateTime.Now), "Touching config file");
                return true;
            }
            catch (Exception)
            {
                return false;
            }

        }

        /// <summary>
        /// Clones a module from one tab to another.
        /// </summary>
        public static void CloneModule(int moduleid, int fromTabId, int toTabId)
        {
            if ((toTabId > 0) && (fromTabId > 0) && (fromTabId != toTabId))
            {
                var existingmodule = ModuleController.Instance.GetModule(moduleid, toTabId, true);
                if (existingmodule != null)
                {
                    if (existingmodule.IsDeleted)
                    {
                        ModuleController.Instance.DeleteTabModule(toTabId, moduleid, false) ;
                    }
                    existingmodule = ModuleController.Instance.GetModule(moduleid, toTabId, true);
                }
                if (existingmodule == null)
                {
                    ModuleInfo fmi = ModuleController.Instance.GetModule(moduleid, fromTabId, true);
                    ModuleInfo newModule = fmi.Clone();

                    newModule.UniqueId = Guid.NewGuid(); // Cloned Module requires a different uniqueID 
                    newModule.TabID = toTabId;
                    ModuleController.Instance.AddModule(newModule);
                }

            }

        }


        /// <summary>
        /// Clears file locks on thumbnail images by disposing of them from the cache.
        /// </summary>
        public static void ClearThumbnailLock()
        {
            //Images in Cache still retain the file lock, we must dispose of then out of cache.
            try
            {
                var l = CacheUtils.GetGroupCache("DNNrocketThumb");
                foreach (Bitmap i in l)
                {
                    i.Dispose();
                }
                CacheUtils.ClearAllCache("DNNrocketThumb");
            }
            catch (Exception)
            {
                // ignore
            }
        }

        /// <summary>
        /// Clears temporary records except prebuild jobs.
        /// </summary>
        public static void ClearTempDB()
        {
            var objCtrl = new DNNrocketController();
            objCtrl.ExecSql("DELETE FROM {databaseOwner}[{objectQualifier}DNNrocketTemp] WHERE TypeCode IS NULL OR TypeCode NOT IN ('ROCKETPREBUILDJOB','ROCKETPREBUILDIMPORT')");
        }

        #region "DNN cache"

        public static void SetCache(string cacheKey, object objObject)
        {
            SetCache(cacheKey, objObject, 2);
        }
        /// <summary>
        /// Sets an object in the DNN cache with a specified expiration.
        /// </summary>
        public static void SetCache(string cacheKey, object objObject, int keephours)
        {
            DataCache.SetCache(cacheKey, objObject, DateTime.Now + new TimeSpan(0, keephours, 0, 0));
        }
        /// <summary>
        /// Gets an object from the DNN cache.
        /// </summary>
        public static object GetCache(string cacheKey)
        {
            return DataCache.GetCache(cacheKey);
        }
        /// <summary>
        /// Removes an object from the DNN cache.
        /// </summary>
        public static void RemoveCache(string cacheKey)
        {
            DataCache.RemoveCache(cacheKey);
        }
        /// <summary>
        /// Clears the entire DNN cache.
        /// </summary>
        public static void ClearAllCache()
        {
            DataCache.ClearCache();
        }
        public static void ClearPortalCache()
        {
            DataCache.ClearPortalCache(PortalSettings.Current.PortalId, true);
        }

        /// <summary>
        /// Clears the cache for a specific portal.
        /// </summary>
        public static void ClearPortalCache(int portalId)
        {
            DataCache.ClearPortalCache(portalId, true);
        }

        /// <summary>
        /// Synchronizes the module content between cache and database. + Update ModifiedContentDate
        /// </summary>
        /// <param name="moduleID">The module ID.</param>
        public static void SynchronizeModule(int moduleId)
        {
            ModuleController.SynchronizeModule(moduleId);
        }


        #endregion

        #region "NavigateURL"
        public static string NavigateURL()
        {
            return Globals.NavigateURL().ToString();
        }
        public static string NavigateURL(int tabId)
        {
            return Globals.NavigateURL(tabId).ToString();
        }
        public static string NavigateURL(int tabId, string[] param)
        {
            return Globals.NavigateURL(tabId, "", param).ToString();
        }
        public static string NavigateURL(int tabId, Dictionary<string, string> dictParams)
        {
            return NavigateURL(tabId, dictParams, "").ToString();
        }
        public static string NavigateURL(int tabId, Dictionary<string,string> dictParams, string seoname)        
        {
            if (seoname != "")
            {
                var fn = GeneralUtils.UrlFriendly(seoname);
                if (!dictParams.ContainsKey(fn)) dictParams.Add(fn, "");
            }

            var param = new string[dictParams.Count * 2];
            var lp = 0;
            foreach(var d in dictParams)
            {
                param[lp] = d.Key;
                param[lp + 1] = d.Value;
                lp += 2;
            }
            return Globals.NavigateURL(tabId, "", param).ToString();
        }
        public static string NavigateURL(int tabId, string cultureCode, string[] param)
        {
            return Globals.NavigateURL(tabId, false, PortalSettings.Current, "", cultureCode, param).ToString();
        }
        public static string NavigateURL(int tabId, string controlKey, string cultureCode, string[] param)
        {
            return Globals.NavigateURL(tabId, false, PortalSettings.Current, controlKey, cultureCode, param).ToString();
        }
        public static string NavigateURL(int tabId, PortalSettings portalSettings, string controlKey, string cultureCode, string[] param)
        {
            return Globals.NavigateURL(tabId, false, portalSettings, controlKey, cultureCode, param).ToString();
        }
        /// <summary>
        /// A wrapper for the DNN Globals.NavigateURL method to generate URLs for pages.
        /// </summary>
        public static string NavigateURL(int tabId, bool isSuperTab, PortalSettings portalSettings, string controlKey, string cultureCode, string[] param)
        {
            return Globals.NavigateURL(tabId, isSuperTab, portalSettings, controlKey, cultureCode, param).ToString();
        }
        #endregion
        /// <summary>
        /// Converts a string into a URL-friendly format.
        /// </summary>
        public static string UrlFriendly(string textstring)
        {
            return GeneralUtils.UrlFriendly(textstring);
        }
        /// <summary>
        /// Converts a time string (e.g., 'HH:mm:ss') into a double representation of hours.
        /// </summary>
        public static double ConvertTimeToDouble(string timeString)
        {
            if (timeString == "") return -1;
            string[] samplesplit = timeString.Split(':');
            if (samplesplit.Length == 2) return double.Parse(samplesplit[0]) + double.Parse(samplesplit[1]) / 60;
            if (samplesplit.Length == 3) return double.Parse(samplesplit[0]) + double.Parse(samplesplit[1]) / 60 + double.Parse(samplesplit[2]) / 6000;
            return -1;
        }
        public static string GetDomainFromUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "";
            try
            {
                if (!url.Contains("://"))
                    url = "http://" + url;

                var host = new Uri(url).Host; // e.g. "www.example.co.uk"
                var parts = host.Split('.');

                if (parts.Length <= 2)
                    return host; // already just "example.com"

                // Country-code TLDs (e.g. .co.uk, .com.au) have a 2-char TLD — keep last 3 parts
                // Standard TLDs (e.g. .com, .org) — keep last 2 parts
                var tld = parts[parts.Length - 1];
                return tld.Length == 2
                    ? string.Join(".", parts, parts.Length - 3, 3)  // e.g. "example.co.uk"
                    : string.Join(".", parts, parts.Length - 2, 2); // e.g. "example.com"
            }
            catch (UriFormatException)
            {
                return "";
            }
        }
        public static string DropFirstSubDomainFromUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return "";
            try
            {
                if (!url.Contains("://"))
                    url = "http://" + url;

                var host = new Uri(url).Host; // e.g. "test1.dev.gomapp02.cloud"
                var parts = host.Split('.');

                if (parts.Length <= 2)
                    return host; // already just "example.com"

                // Country-code TLDs (e.g. .co.uk, .com.au) have a 2-char TLD — the base domain needs 3 parts
                // Standard TLDs (e.g. .com, .org) — the base domain needs 2 parts
                var tld = parts[parts.Length - 1];
                var minParts = tld.Length == 2 ? 3 : 2;

                if (parts.Length <= minParts)
                    return host;

                // Only strip the left-most label (the actual subdomain), keep the rest intact
                // e.g. "test1.dev.gomapp02.cloud" -> "dev.gomapp02.cloud"
                return string.Join(".", parts, 1, parts.Length - 1);
            }
            catch (UriFormatException)
            {
                return "";
            }
        }

        /// <summary>
        /// Obfuscates an email address in HTML to protect it from scrapers.
        /// </summary>
        public static string ProtectEmail(this string email, string subject = "", string visibleText = "")
        {
            if (string.IsNullOrEmpty(email)) return "";

            var onload = "";

            var dataAttribs = "data-contact='" + Convert.ToBase64String(Encoding.UTF8.GetBytes(email)) + "'";
            if (string.IsNullOrEmpty(visibleText))
            {
                onload = $"<img src onerror='this.outerHTML = atob(\"{Convert.ToBase64String(Encoding.UTF8.GetBytes(email))}\")'>"; //nice hack to mimic an onload event
            }
            var onfocus = "this.href='mailto:'+atob(this.dataset.contact)";
            if (!string.IsNullOrEmpty(subject))
            {
                dataAttribs = dataAttribs + " data-subj='" + Convert.ToBase64String(Encoding.UTF8.GetBytes(subject)) + "'";
                onfocus = onfocus + "+'?subject=' + atob(this.dataset.subj || '')";
            }
            var result = $"<a href='#' {dataAttribs} onfocus=\"{onfocus}\">{visibleText}{onload}</a>";
            return result;
        }
        /// <summary>
        /// Truncates a string to a maximum size for SEO purposes (e.g. title = 60, description = 160),
        /// cutting only on full words so the text never ends mid-word.
        /// </summary>
        public static string SuccinctOnSpace(this string value, int size)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";
            value = value.Trim();
            if (value.Length <= size) return value;

            var rtn = value.Substring(0, size);
            // Back off to the last whole word (don't cut mid-word).
            var lastSpace = rtn.LastIndexOf(' ');
            if (lastSpace > 0)
            {
                rtn = rtn.Substring(0, lastSpace);
            }
            return rtn.TrimEnd(' ', ',', ';', ':', '.', '-');
        }

        /// <summary>
        /// Truncates a string to a maximum number of characters, ensuring it doesn't cut off in the middle of a word.
        /// </summary>
        public static string TruncateWords(this string text, int maxCharacters, string trailingText)
        {
            if (string.IsNullOrEmpty(text) || maxCharacters <= 0 || text.Length <= maxCharacters)
                return text;

            // trunctate the text, then remove the partial word at the end
            return Regex.Replace(text.Truncate(maxCharacters), @"\s+[^\s]+$", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled) + trailingText;
        }
        /// <summary>
        /// Truncates text to a number of characters
        /// </summary>
        /// <param name="text"></param>
        /// <param name="maxCharacters"></param>
        /// <returns></returns>
        public static string Truncate(this string text, int maxCharacters)
        {
            return text.Truncate(maxCharacters, null);
        }

        /// <summary>
        /// Truncates text to a number of characters and adds trailing text, i.e. elipses, to the end
        /// </summary>
        /// <param name="text"></param>
        /// <param name="maxCharacters"></param>
        /// <param name="trailingText"></param>
        /// <returns></returns>
        /// <summary>
        /// Truncates a string to a maximum number of characters.
        /// </summary>
        public static string Truncate(this string text, int maxCharacters, string trailingText)
        {
            if (string.IsNullOrEmpty(text) || maxCharacters <= 0 || text.Length <= maxCharacters)
                return text;
            else
                return text.Substring(0, maxCharacters) + trailingText;
        }
        private static string lockobjectUpdateSqlIndex = "lockit";
        /// <summary>
        /// Updates or creates a SQL index record in the DNNrocket database.
        /// </summary>
        public static void UpdateSqlIndex(SimplisityRecord idx)
        {
            lock (lockobjectUpdateSqlIndex)
            {
                var itemid = -1;
                var objCtrl = new DNNrocketController();
                var systemKey = idx.GetXmlProperty("genxml/systemkey");
                var sqlindexref = idx.GetXmlProperty("genxml/ref");
                var entityTypeCode = idx.GetXmlProperty("genxml/typecode");
                var idxinfo2 = objCtrl.GetRecordByGuidKey(-1, -1, "SYSTEMLINK", entityTypeCode);
                if (idxinfo2 == null)
                {
                    idxinfo2 = new SimplisityRecord();
                    idxinfo2.TypeCode = "SYSTEMLINK";
                    idxinfo2.GUIDKey = entityTypeCode;
                    idxinfo2.XMLData = idx.XMLData;
                    itemid = objCtrl.Update(idxinfo2);
                }
                else
                {
                    idxinfo2.XMLData = idx.XMLData;
                    itemid = objCtrl.Update(idxinfo2);
                }
                if (itemid > 0)
                {
                    var itemid3 = -1;
                    var idxinfo3 = objCtrl.GetList(-1, -1, "SYSTEMLINKIDX", " and ParentItemId = " + itemid + " and GUIdKey = '" + sqlindexref + "' ", "", "", 1);
                    if (idxinfo3.Count == 0)
                    {
                        var idxRec = new SimplisityRecord();
                        idxRec.TypeCode = "SYSTEMLINKIDX";
                        idxRec.GUIDKey = sqlindexref;
                        idxRec.XMLData = idx.XMLData;
                        idxRec.ParentItemId = itemid;
                        itemid3 = objCtrl.Update(idxRec);
                    }
                    else
                    {
                        var idxRec = idxinfo3.First();
                        idxRec.XMLData = idx.XMLData;
                        itemid3 = objCtrl.Update(idxRec);
                    }
                }
            }
        }

        /// <summary>
        /// Determines if the current request is from a mobile device.
        /// </summary>
        public static bool IsMobile()
        {
            return (HttpContext.Current.Request.Browser != null) && (ClientCapabilityProvider.Instance() != null) && ClientCapabilityProvider.CurrentClientCapability.IsMobile;
        }
        /// <summary>
        /// Updates fields in a SimplisityInfo object from another SimplisityInfo object based on an XPath selector.
        /// </summary>
        public static SimplisityInfo UpdateSimplsityInfoFields(SimplisityInfo newInfo, SimplisityInfo postInfo, string xpathListSelect)
        {
            var textList = postInfo.XMLDoc.SelectNodes(xpathListSelect);
            if (textList != null)
            {
                foreach (XmlNode nod in textList)
                {
                    newInfo.SetXmlProperty(xpathListSelect.Replace("*", "") + nod.Name, nod.InnerText);
                }
            }
            return newInfo;
        }
        /// <summary>
        /// Updates fields in a SimplisityRecord object from a SimplisityInfo object based on an XPath selector.
        /// </summary>
        public static SimplisityRecord UpdateSimplsityRecordFields(SimplisityRecord newRec, SimplisityInfo postInfo, string xpathListSelect)
        {
            var textList = postInfo.XMLDoc.SelectNodes(xpathListSelect);
            if (textList != null)
            {
                foreach (XmlNode nod in textList)
                {
                    newRec.SetXmlProperty(xpathListSelect.Replace("*", "") + nod.Name, nod.InnerText);
                }
            }
            return newRec;
        }
        /// <summary>
        /// Gets a query parameter from a URL string.  This function parses the URL string to get the parameter.
        /// it assumes friendly URL format first and the uses HttpUtility.ParseQueryString(url.Query).
        /// Because friendly format may have a page the same name as a key, be careful with the name of query keys.
        /// </summary>
        /// <param name="key"></param>
        /// <param name="requesturl"></param>
        /// <returns></returns>
        /// <summary>
        /// Parses a URL to get a specific query parameter value, checking both friendly URL format and standard query string.
        /// </summary>
        public static string ParseQueryString(string key, string requesturl)
        {
            // check for friendly url (default)
            char[] s1 = { '/', '#' };
            var l = requesturl.Split(s1);
            var lp = (l.Length - 2);
            while (lp > 0)
            {
                if (l[lp] == key) return l[lp + 1];
                lp -= 1;
            }
            // check query params
            var url = new Uri(requesturl);
            var parseQuery = HttpUtility.ParseQueryString(url.Query);
            foreach (String s in parseQuery.AllKeys)
            {
                if (s == key) return parseQuery[key];
            }
            return "";
        }
        /// <summary>
        /// Gets a list of ModuleBase objects for all modules in a portal.
        /// </summary>
        public static List<ModuleBase> GetModList(int portalId, bool includeDeleted = false)
        {
            var rtnList = new List<ModuleBase>();
            // get template
            var objCtrl = new DNNrocketController();
            var dataList = objCtrl.GetList(portalId, -1, "MODSETTINGS", "", "", " order by [XMLData].value('(genxml/data/tabid)[1]', 'int'), [XMLData].value('(genxml/settings/name)[1]', 'varchar(max)') ");
            foreach (var sInfo in dataList)
            {
                var mData = new ModuleBase(portalId, sInfo.GUIDKey, sInfo.ModuleId, sInfo.GetXmlPropertyInt("genxml/data/tabid"));
                if (mData != null)
                {
                    if (includeDeleted)
                        rtnList.Add(mData);
                    else
                        if (!IsModuleDeleted(mData.ModuleId)) rtnList.Add(mData);
                }
            }
            return rtnList;
        }
        /// <summary>
        /// Gets a portal-level content record by its reference ID, using caching.
        /// </summary>
        public static SimplisityRecord GetPortalContentRecByRefId(int portalId, string systemKey, string tableName)
        {
            var entityTypeCode = "PortalSettingsRef_" + systemKey + portalId;
            var rtn = (SimplisityRecord)CacheUtils.GetCache(entityTypeCode);
            if (rtn == null)
            {
                var objCtrl = new DNNrocketController();
                var refRec = objCtrl.GetRecordByGuidKey(portalId, -1, entityTypeCode, entityTypeCode, "", tableName);
                if (refRec != null)
                {
                    rtn = objCtrl.GetRecord(refRec.ParentItemId, tableName);
                    CacheUtils.SetCache(entityTypeCode, rtn);
                }
            }
            return rtn;
        }
        /// <summary>
        /// Deletes a document from the DNN search index.
        /// </summary>
        public static void DeleteSearchDocument(int portalId, string queryString)
        {
            var searchDoc = new SearchDocument
            {
                QueryString = queryString,
                PortalId = portalId
            };
            InternalSearchController.Instance.DeleteSearchDocument(searchDoc);
        }
        /// <summary>
        /// Gets a dictionary of configured query parameter keys and their associated data for a portal.
        /// </summary>
        public static Dictionary<string, QueryParamsData> GetQueryKeys(int portalId)
        {
            var cacheKeyQueryparams = "PLSETTINGSqueryparams" + portalId;
            var paramidList = (Dictionary<string, QueryParamsData>)CacheUtils.GetCache(cacheKeyQueryparams, "portalid" + portalId);
            if (paramidList == null)
            {
                paramidList = new Dictionary<string, QueryParamsData>();
                var objCtrl = new DNNrocketController();
                var plRecord = objCtrl.GetRecordByGuidKey(portalId, -1, "PLSETTINGS", "PLSETTINGS");
                if (plRecord != null)
                {
                    foreach (SimplisityRecord mp in plRecord.GetRecordList("queryparams"))
                    {
                        var qkey = mp.GetXmlProperty("genxml/textbox/queryparam");
                        if (!paramidList.ContainsKey(qkey))
                        {
                            var queryParamsData = new QueryParamsData();
                            queryParamsData.queryparam = mp.GetXmlProperty("genxml/textbox/queryparam");
                            queryParamsData.tablename = mp.GetXmlProperty("genxml/select/tablename");
                            queryParamsData.systemkey = mp.GetXmlProperty("genxml/textbox/systemkey");
                            var datatype = mp.GetXmlProperty("genxml/select/datatype");
                            if (String.IsNullOrEmpty(datatype)) datatype = "article"; // legacy with no datatype
                            queryParamsData.datatype = datatype;
                            queryParamsData.metatype = mp.GetXmlProperty("genxml/select/metatype");
                            queryParamsData.queryparamvalue = "";
                            paramidList.Add(qkey, queryParamsData);                            
                        }
                    }
                    CacheUtils.SetCache(cacheKeyQueryparams, paramidList, "portalid" + portalId);
                }
            }
            return paramidList;
        }
        /// <summary>
        /// Deletes files in a folder that are older than a specified number of days.
        /// </summary>
        public static void DeleteOldFiles(string folderPath, uint maximumAgeInDays, params string[] filesToExclude)
        {
            DateTime minimumDate = DateTime.Now.AddDays(-maximumAgeInDays);

            var filesToDelete = Directory.EnumerateFiles(folderPath).Where(x => !IsExcluded(x, filesToExclude));

            foreach (var eligibleFileToDelete in filesToDelete)
            {
                DeleteFileIfOlderThan(eligibleFileToDelete, minimumDate);
            }
        }
        private static bool IsExcluded(string item, string[] exclusions)
        {
            return exclusions.Contains(item, StringComparer.CurrentCultureIgnoreCase);
        }
        /// <summary>
        /// Deletes a single file if it is older than a specified date.
        /// </summary>
        public static void DeleteFileIfOlderThan(string path, DateTime date)
        {
            var RetriesOnError = 3;
            var DelayOnRetry = 1000;
            for (int i = 0; i < RetriesOnError; ++i)
            {
                try
                {
                    var file = new System.IO.FileInfo(path);
                    if (file.CreationTime < date)
                        file.Delete();
                }
                catch (IOException)
                {
                    System.Threading.Thread.Sleep(DelayOnRetry);
                }
                catch (UnauthorizedAccessException)
                {
                    System.Threading.Thread.Sleep(DelayOnRetry);
                }
            }
        }
        /// <summary>
        /// Starts a new background thread.
        /// </summary>
        public static void StartBackgroundThread(ThreadStart threadStart)
        {
            if (threadStart != null)
            {
                Thread thread = new Thread(threadStart);
                thread.IsBackground = true;
                thread.Start();
            }
        }
        /// <summary>
        /// Gets a list of dependency records for an app theme, processing URL tokens.
        /// </summary>
        public static List<SimplisityRecord> DependanciesList(string moduleRef, AppThemeBase appTheme, string domainUrl, string appThemeSystemFolder)
        {
            var rtn = new List<SimplisityRecord>();
            if (appTheme != null && appTheme.Exists)
            {
                foreach (var depfile in appTheme.GetTemplatesDep())
                {
                    var dep = appTheme.GetDep(depfile.Key, moduleRef);
                    foreach (var r in dep.GetRecordList("deps"))
                    {
                        var urlstr = r.GetXmlProperty("genxml/url");
                        if (urlstr.Contains("{"))
                        {
                            urlstr = urlstr.Replace("{domainurl}", domainUrl);
                            urlstr = urlstr.Replace("{appthemefolder}", appTheme.AppThemeVersionFolderRel);
                            urlstr = urlstr.Replace("{appthemesystemfolder}", appThemeSystemFolder);
                            if (urlstr.Contains("{appthemeshareddirectory}"))
                            {
                                var appThemeShared = new AppThemeLimpet(appTheme.PortalId, "rocketdirectoryapi.01shared", "1.0", appTheme.ProjectName);
                                if (appThemeShared != null && appThemeShared.Exists) urlstr = urlstr.Replace("{appthemeshareddirectory}", appThemeShared.AppThemeVersionFolderRel);
                            }
                            if (urlstr.Contains("{appthemesharedcontent}"))
                            {
                                var appThemeShared = new AppThemeLimpet(appTheme.PortalId, "rocketcontentapi.01shared", "1.0", appTheme.ProjectName);
                                if (appThemeShared != null && appThemeShared.Exists) urlstr = urlstr.Replace("{appthemesharedcontent}", appThemeShared.AppThemeVersionFolderRel);
                            }
                        }
                        r.SetXmlProperty("genxml/id", CacheUtils.Md5HashCalc(urlstr));
                        r.SetXmlProperty("genxml/url", urlstr);
                        rtn.Add(r);
                    }
                }
            }
            return rtn;
        }
        /// <summary>
        /// Gets a cached list of Dependency objects to be injected into a page.
        /// </summary>
        public static List<Dependency> InjectDependencies(string moduleRef, AppThemeBase appTheme, bool ecoMode, string skinSrc, string domainUrl, string appThemeSystemFolder)
        {
            var rtn = (List<Dependency>)CacheUtils.GetCache("dependencyList" + moduleRef, moduleRef);
            if (rtn == null)
            {
                rtn = new List<Dependency>();
                foreach (var dep in DependanciesList(moduleRef, appTheme, domainUrl, appThemeSystemFolder))
                {
                    var dependencyData = new Dependency(dep); 
                    if (dependencyData.ecofriendly == ecoMode || ecoMode == false)
                    {
                        if (!dependencyData.IgnoreOnSkin(skinSrc)) rtn.Add(dependencyData);
                    }
                }
                CacheUtils.SetCache("dependencyList" + moduleRef,rtn, moduleRef);
            }
            return rtn;
        }
        // Use for WebForms
        public static void InjectDependacies(string moduleRef, Page page, AppThemeBase appTheme, bool ecoMode, string skinSrc, string domainUrl, string appThemeSystemFolder)
        {
            InjectDependacies(moduleRef, page, appTheme, ecoMode, skinSrc, domainUrl, appThemeSystemFolder, "");
        }
        /// <summary>
        /// Injects CSS and JS dependencies into a WebForms page.
        /// </summary>
        public static void InjectDependacies(string moduleRef, Page page, AppThemeBase appTheme, bool ecoMode, string skinSrc, string domainUrl, string appThemeSystemFolder, string displayTemplate)
        {
            var cssDep = (Dictionary<string, string>)CacheUtils.GetCache("cssdep" + moduleRef, moduleRef);
            var jsDep = (Dictionary<string, string>)CacheUtils.GetCache("jsdep" + moduleRef, moduleRef);

            if (cssDep == null)
            {
                cssDep = new Dictionary<string, string>();
                jsDep = new Dictionary<string, string>();

                foreach (var dep in DependanciesList(moduleRef, appTheme, domainUrl, appThemeSystemFolder))
                {
                    var ctrltype = dep.GetXmlProperty("genxml/ctrltype");
                    var id = dep.GetXmlProperty("genxml/id");
                    var urlstr = dep.GetXmlProperty("genxml/url");
                    var skinignore = dep.GetXmlProperty("genxml/ignoreonskin");
                    var ecofriendly = dep.GetXmlPropertyBool("genxml/ecofriendly");
                    var depTemplate = dep.GetXmlProperty("genxml/ignoreontemplate");

                    // Skip if eco mode doesn't match and eco mode is enabled
                    if (ecofriendly != ecoMode && ecoMode)
                    {
                        continue;
                    }

                    // Skip if template should be ignored
                    if (!string.IsNullOrEmpty(displayTemplate) &&
                        !string.IsNullOrEmpty(depTemplate) &&
                        depTemplate.Split(',').Any(t => t.Trim().Equals(displayTemplate, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    var ignoreFile = PageIncludes.IgnoreOnSkin(skinSrc, skinignore);
                    if (ignoreFile)
                    {
                        continue;
                    }

                    // Process CSS dependencies
                    if (ctrltype == "css")
                    {
                        var cssUrl = GetDependencyUrl(urlstr, appTheme, moduleRef);
                        cssDep.Add(id, cssUrl);
                    }
                    // Process JS dependencies
                    else if (ctrltype == "js")
                    {
                        var jsUrl = GetDependencyUrl(urlstr, appTheme, moduleRef);
                        jsDep.Add(id, jsUrl);
                    }
                }

                CacheUtils.SetCache("cssdep" + moduleRef, cssDep, moduleRef);
                CacheUtils.SetCache("jsdep" + moduleRef, jsDep, moduleRef);
            }

            // Include CSS files
            foreach (var cDep in cssDep)
            {
                PageIncludes.IncludeCssFile(page, cDep.Key, cDep.Value);
            }

            // Include JS files
            foreach (var jDep in jsDep)
            {
                if (jDep.Value == "{jquery}")
                {
                    JavaScript.RequestRegistration(CommonJs.jQuery);
                }
                else
                {
                    PageIncludes.IncludeJsFile(page, jDep.Key, jDep.Value);
                }
            }
        }

        private static string GetDependencyUrl(string urlstr, AppThemeBase appTheme, string moduleRef)
        {
            if (urlstr.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return urlstr;
            }

            var relUrl = appTheme.GetTemplateRelPath(Path.GetFileName(urlstr), moduleRef);
            return string.IsNullOrEmpty(relUrl) ? urlstr : relUrl;
        }
        /// <summary>
        /// Checks if a module is marked as deleted by its ID.
        /// </summary>
        public static bool IsModuleDeleted(int moduleId)
        {
            var objModCtrl = new ModuleController();
            var objModInfo = objModCtrl.GetModule(moduleId, Null.NullInteger, true);
            if (objModInfo == null) return true;
            return objModInfo.IsDeleted;
        }

        public static string ExecSqlXmlJson(string sqlCmd)
        {
            var objCtrl = new DNNrocketController();
            var xmlList = objCtrl.ExecSqlXml(sqlCmd);
            if (string.IsNullOrEmpty(xmlList))
                return "[]";

            var xml = new XmlDocument();
            xml.LoadXml("<root>" + xmlList + "</root>");

            var list = new List<Dictionary<string, string>>();
            foreach (XmlNode row in xml.SelectNodes("/root/row"))
            {
                var dict = new Dictionary<string, string>();
                foreach (XmlAttribute attr in row.Attributes)
                    dict[attr.Name] = attr.Value;
                list.Add(dict);
            }

            var jsonString = JsonConvert.SerializeObject(list);
            var jsonToConvert = jsonString.TrimStart().StartsWith("[") ? "{\"genxml\":" + jsonString + "}" : jsonString;
            return jsonToConvert;
        }


        #region "Temp Storage"

        private static string SaveTempStorage(string XmlData,string key, int keephours = 24)
        {
            if (keephours == 0) keephours = 1;
            if (key == "") key = GeneralUtils.GetGuidKey();
            var objCtrl = new DNNrocketController();
            var sInfo = objCtrl.GetByGuidKey(-1, -1, "ACTIONRETURN", key, "", "DNNrocketTemp");
            if (sInfo == null)
            {
                sInfo = new SimplisityInfo();
                sInfo.XMLData = XmlData;
                sInfo.GUIDKey = key;
                sInfo.TypeCode = "ACTIONRETURN";
                sInfo.ItemID = -1;
            }
            else
            {
                sInfo.XMLData = XmlData;
            }

            var keepdatetime = DateTime.Now.AddHours(keephours);
            sInfo.SetXmlProperty(sInfo.RootNodeName + "/keepdatetime", keepdatetime.ToString("O"), TypeCode.DateTime);
            objCtrl.Update(sInfo, "DNNrocketTemp");
            return key;
        }
        /// <summary>
        /// Saves a SimplisityInfo object to temporary database storage with an expiration.
        /// </summary>
        public static string SetTempStorage(SimplisityInfo value, string key = "", int keephours = 24)
        {
            return SaveTempStorage(value.XMLData, key, keephours);
        }
        /// <summary>
        /// Retrieves a SimplisityInfo object from temporary storage.
        /// </summary>
        public static SimplisityInfo GetTempStorage(string key, bool deleteAfterRead = false)
        {
            var objCtrl = new DNNrocketController();            
            var rtn = objCtrl.GetByGuidKey(-1, -1, "ACTIONRETURN", key, "", "DNNrocketTemp");
            if (deleteAfterRead && rtn != null) objCtrl.Delete(rtn.ItemID, "DNNrocketTemp");
            return rtn;
        }
        /// <summary>
        /// Saves a SimplisityRecord object to temporary database storage.
        /// </summary>
        public static string SetTempRecordStorage(SimplisityRecord value, string key = "", int keephours = 24)
        {
            return SaveTempStorage(value.XMLData, key, keephours);
        }
        /// <summary>
        /// Retrieves a SimplisityRecord object from temporary storage.
        /// </summary>
        public static SimplisityRecord GetTempRecordStorage(string key, bool deleteAfterRead = false)
        {
            var objCtrl = new DNNrocketController();
            var rtn = objCtrl.GetRecordByGuidKey(-1, -1, "ACTIONRETURN", key, "", "DNNrocketTemp");
            if (deleteAfterRead && rtn != null) objCtrl.Delete(rtn.ItemID, "DNNrocketTemp");
            return rtn;
        }
        /// <summary>
        /// Deletes an item from temporary storage by its key.
        /// </summary>
        public static void DeleteTempStorage(string key)
        {
            var objCtrl = new DNNrocketController();
            var rtn = objCtrl.GetByGuidKey(-1, -1, "ACTIONRETURN", key, "", "DNNrocketTemp");
            if (rtn != null) objCtrl.Delete(rtn.ItemID, "DNNrocketTemp");
        }
        /// <summary>
        /// Deletes all expired items from the temporary storage table.
        /// </summary>
        public static void ClearOldTempStorage()
        {
            var objCtrl = new DNNrocketController();
            objCtrl.ExecSql("delete from [DNNrocketTemp] where TypeCode = 'ACTIONRETURN' and isnull(XMLData.value('(genxml/keepdatetime)[1]','datetime'),GETDATE()) <= GETDATE()");
        }


        #endregion

        #region "Export/Import"

        /// <summary>
        /// Initiates a DNN website import process from a given package file.
        /// </summary>
        public static ExportImportJob ImportWebsite(int portalId, string importDataMapPath)
        {
            try
            {
                var helper = new DnnSiteExportImportHelper();
                var userId = UserUtils.GetCurrentUserId();

                var packageMapPath = PrepareImportPackage(importDataMapPath);
                if (String.IsNullOrEmpty(packageMapPath)) return null;
                var packageId = Path.GetFileNameWithoutExtension(packageMapPath);

                // Export portal with ID 0, performed by user with ID 1
                var exportJob = helper.ImportWebsiteAndWait(
                    portalId: portalId,
                    userId: userId,
                    packageId: packageId
                );

                return exportJob;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return null;
        }
        /// <summary>
        /// Prepares an import package by extracting it to the DNN Export/Import directory.
        /// </summary>
        /// <param name="packageFilePath">The full file path to the export package (.zip file).</param>
        /// <returns>The package ID (folder name) to use for import.</returns>
        private static string PrepareImportPackage(string packageFilePath)
        {
            if (!System.IO.File.Exists(packageFilePath))
            {
                throw new System.IO.FileNotFoundException($"Import package file not found: {packageFilePath}", packageFilePath);
            }

            // Generate a unique package ID (folder name)
            var packageId = System.IO.Path.GetFileNameWithoutExtension(packageFilePath) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");

            // Get the DNN Export/Import directory path
            var exportImportPath = System.IO.Path.Combine(
                DotNetNuke.Common.Globals.ApplicationMapPath,
                "App_Data",
                "ExportImport",
                packageId
            );

            // Create the directory if it doesn't exist
            if (!System.IO.Directory.Exists(exportImportPath))
            {
                System.IO.Directory.CreateDirectory(exportImportPath);
            }

            // Extract the zip file to the export/import directory
            System.IO.Compression.ZipFile.ExtractToDirectory(packageFilePath, exportImportPath);

            return packageId;
        }
        #endregion


        #region "Portal - obsolete"

        [Obsolete("Use PortalUtils instead")]
        public static List<int> GetPortals() { return PortalUtils.GetPortals(); }
        [Obsolete("Use PortalUtils instead")]
        public static int GetPortalId(){return PortalUtils.GetPortalId();}
        [Obsolete("Use PortalUtils instead")]
        public static PortalSettings GetPortalSettings(){return PortalUtils.GetPortalSettings();}
        [Obsolete("Use PortalUtils instead")]
        public static PortalSettings GetPortalSettings(int portalId){return PortalUtils.GetPortalSettings(portalId);}
        [Obsolete("Use PortalUtils instead")]
        public static int GetPortalByModuleID(int moduleId)
        {
             return PortalUtils.GetPortalByModuleID(moduleId);
        }
        [Obsolete("Use PortalUtils instead")]
        public static List<int> GetAllPortalIds()
        {
            return PortalUtils.GetAllPortalIds();
        }
        [Obsolete("Use PortalUtils instead")]
        public static List<SimplisityRecord> GetAllPortalRecords()
        {
            return PortalUtils.GetAllPortalRecords();
        }
        [Obsolete("Use PortalUtils instead")]
        public static void CreatePortalFolder(PortalSettings PortalSettings, string FolderName)
        {
            PortalUtils.CreatePortalFolder(PortalSettings, FolderName);
        }
        [Obsolete("Use PortalUtils instead")]
        public static PortalSettings GetCurrentPortalSettings()
        {
            return PortalUtils.GetCurrentPortalSettings();
        }
        [Obsolete("Method1 is deprecated, please use PortalUtils.DefaultPortalAlias(portalId) instead.")]
        public static string GetDefaultWebsiteDomainUrl(int portalId = -1)
        {
            return PortalUtils.DefaultPortalAlias(portalId);
        }
        [Obsolete("Use PortalUtils instead")]
        public static List<string> GetPortalAliases(int portalId)
        {
            return PortalUtils.GetPortalAliases(portalId);
        }
        [Obsolete("Use PortalUtils instead")]
        public static string DefaultPortalAlias(int portalId = -1)
        {
            return PortalUtils.DefaultPortalAlias(portalId);
        }
        [Obsolete("Use PortalUtils instead")]
        public static string GetPortalAlias(string lang, int portalid = -1)
        {
            return PortalUtils.GetPortalAlias(lang, portalid);
        }

        #endregion

        #region "Host Settings"

        /// <summary>
        /// Gets a host setting value from the [HostSettings] table.
        /// </summary>
        public static string GetHostSetting(string settingName, string defaultValue = "")
        {
            return DotNetNuke.Entities.Controllers.HostController.Instance.GetString(settingName, defaultValue);
        }

        /// <summary>
        /// Adds or updates a host setting value in the [HostSettings] table (upsert).
        /// DNN has no separate Add method; Update creates the setting if it does not already exist.
        /// </summary>
        public static void UpdateHostSetting(string settingName, string settingValue, bool clearCache = true)
        {
            DotNetNuke.Entities.Controllers.HostController.Instance.Update(settingName, settingValue, clearCache);
        }

        #endregion


    }
}
