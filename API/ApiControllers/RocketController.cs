using DNNrocketAPI.Components;
using DotNetNuke.Entities.Portals;
using DotNetNuke.Security;
using DotNetNuke.Web.Api;
using Newtonsoft.Json;
using Simplisity;
using System;  
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing.Printing;
using System.IO;
using System.Linq;  
using System.Net;  
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Remoting.Contexts;
using System.Text;
using System.Web;
using System.Web.Http;
using System.Windows.Input;
using System.Xml;

namespace DNNrocketAPI.ApiControllers
{

    public class RocketController : DnnApiController
    {
        private SessionParams _sessionParams;
        public static string TemplateRelPath = "/DesktopModules/DNNrocket/api";
        private bool _debugapi;

        [AllowAnonymous]
        [HttpGet]
        [HttpPost]
        public HttpResponseMessage GetTest()
        {
            return this.Request.CreateResponse(HttpStatusCode.OK, "Test API2");
        }

        /// <summary>
        /// Normal Endpoint for Simplisity
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous]
        [HttpGet]
        [HttpPost]
        public HttpResponseMessage Action()
        {
            var context = (HttpContextWrapper)Request.Properties["MS_HttpContext"];

            if (!context.Request.QueryString.AllKeys.Contains("cmd"))
            {
                return this.Request.CreateResponse(HttpStatusCode.NotFound, "No 'cmd' or 'key' parameter in url.  Unable to process action.");
            }

            var paramCmd = context.Request.QueryString["cmd"];
            LogUtils.LogSystem("START - Action paramCmd: " + paramCmd);

            var systemkey = "";
            if (context.Request.QueryString.AllKeys.Contains("systemkey")) systemkey = context.Request.QueryString["systemkey"];
            if (systemkey == "" && context.Request.QueryString.AllKeys.Contains("s")) systemkey = context.Request.QueryString["s"]; // reduce chars.
            if (systemkey == "" || systemkey == "undefined") systemkey = paramCmd.Split('_')[0];
            var paramInfo = BuildParamInfo(context);
            var postInfo = BuildPostInfo(context);

            var systemData = SystemSingleton.Instance(systemkey);
            var interfacekey = paramCmd.Split('_')[0];
            var rocketInterface = new RocketInterface(systemData.SystemInfo, interfacekey);

            TrackCmd(ref paramCmd, systemData, ref rocketInterface, ref paramInfo);

            if (paramCmd == "login_signout")
            {
                var ps = new PortalSecurity();
                ps.SignOut();
                var signOutRtn = this.Request.CreateResponse(HttpStatusCode.OK, "", "text/plain");
                if (signOutRtn.Headers.Contains("Access-Control-Allow-Origin")) signOutRtn.Headers.Remove("Access-Control-Allow-Origin");
                signOutRtn.Headers.Add("Access-Control-Allow-Origin", "*");
                return signOutRtn;
            }

            var rtn = new HttpResponseMessage();
            var strOut = ProcessAction(postInfo, paramInfo, paramCmd, systemkey);
            if (strOut == "process") // no admin actions processed, so do normal provider command.
            {
                rtn = ProcessProvider(paramCmd, postInfo, paramInfo, systemData, rocketInterface);
            }
            else
            {
                rtn = this.Request.CreateResponse(HttpStatusCode.OK, strOut, "text/plain");
            }


            if (rtn.Headers.Contains("Access-Control-Allow-Origin")) rtn.Headers.Remove("Access-Control-Allow-Origin");
            rtn.Headers.Add("Access-Control-Allow-Origin", "*");
            // Access-Control-Allow-Origin must be setup of IIS, to allow iframes.  The header cannot be added more than once.

            LogUtils.LogSystem("END - Action paramCmd: " + paramCmd);

            return rtn;
        }
        /// <summary>
        /// Endpoint for Simplisity when we only want to deal with the Request Content
        /// Puts the content into a field "genxml/requestcontent".
        /// This is because we cannot pass the context to .Net Standard modules
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous]
        [HttpGet]
        [HttpPost]
        public HttpResponseMessage ActionContent()
        {
            HttpResponseMessage rtn;
            var context = (HttpContextWrapper)Request.Properties["MS_HttpContext"];
            var key = "";
            var paramCmd = "";
            if (context.Request.QueryString.AllKeys.Contains("k")) key = context.Request.QueryString["k"];
            if (context.Request.QueryString.AllKeys.Contains("cmd")) paramCmd = context.Request.QueryString["cmd"];
            LogUtils.LogSystem("START - ActionContent paramCmd: " + paramCmd);

            if (paramCmd == "" && key == "") return this.Request.CreateResponse(HttpStatusCode.NotFound, "No 'cmd' or 'key' parameter in url.  Unable to process action.");

            var paramInfo = BuildParamInfo(context, true);
            var postInfo = BuildPostInfo(context);

            if (paramCmd == "")
            {
                // if we do not have a "cmd" we may be passing a key to a data file.
                // This data file needs to keep the data required to process and should be created by a call to an external system that returns a POST. (like a Bank) 
                // This is to keep the URL smaller (for some payment providers) and also proves the call is initiated by this system. 
                var sRec = DNNrocketUtils.GetTempStorage(key, true);
                if (sRec == null)
                    return this.Request.CreateResponse(HttpStatusCode.OK, "No ACTIONRETURN data: " + key);
                else
                {
                    paramInfo.AddXmlNode(sRec.XMLData, sRec.RootNodeName, paramInfo.RootNodeName);
                    paramCmd = sRec.GetXmlProperty("genxml/data/cmd");
                    var systemkey = sRec.GetXmlProperty("genxml/data/systemkey");
                    var interfacekey = sRec.GetXmlProperty("genxml/data/interfacekey");
                    var systemData = SystemSingleton.Instance(systemkey);
                    var rocketInterface = new RocketInterface(systemData.SystemInfo, interfacekey);

                    foreach (var d in sRec.ToDictionary())
                    {
                        paramInfo.SetXmlProperty("genxml/data/" + d.Key, d.Value);
                    }

                    rtn = ProcessProvider(paramCmd, postInfo, paramInfo, systemData, rocketInterface);
                }
            }
            else
            {
                var systemkey = "";
                if (context.Request.QueryString.AllKeys.Contains("systemkey")) systemkey = context.Request.QueryString["systemkey"];
                if (systemkey == "" && context.Request.QueryString.AllKeys.Contains("s")) systemkey = context.Request.QueryString["s"]; // reduce chars.
                if (systemkey == "" || systemkey == "undefined") systemkey = paramCmd.Split('_')[0];

                var systemData = SystemSingleton.Instance(systemkey);
                var interfacekey = paramCmd.Split('_')[0];
                var rocketInterface = new RocketInterface(systemData.SystemInfo, interfacekey);
                rtn = ProcessProvider(paramCmd, postInfo, paramInfo, systemData, rocketInterface);
            }

            if (rtn.Headers.Contains("Access-Control-Allow-Origin")) rtn.Headers.Remove("Access-Control-Allow-Origin");
            rtn.Headers.Add("Access-Control-Allow-Origin", "*");
            LogUtils.LogSystem("END - ActionContent paramCmd: " + paramCmd);

            return rtn;
        }
        private SimplisityInfo BuildPostInfo(HttpContextWrapper context)
        {
            var requestJson = "";
            var postInfo = new SimplisityInfo();
            if (DNNrocketUtils.RequestParam(context, "inputjson") != "")
            {
                requestJson = HttpUtility.UrlDecode(DNNrocketUtils.RequestParam(context, "inputjson"));
                if (IsXml(requestJson)) // Allow XML to be passed by the API call.
                {
                    var sReturn = new SimplisityInfo();
                    sReturn.XMLData = requestJson;
                    return sReturn;
                }
                postInfo = SimplisityJson.GetSimplisityInfoFromJson(requestJson, "");
                postInfo.PortalId = PortalUtils.GetPortalId();

                if (_debugapi)
                {
                    var paramCmd = context.Request.QueryString["cmd"];
                    FileUtils.SaveFile(DNNrocketUtils.MapPath("/Portals/_default/RocketLogs/").TrimEnd('\\') + "\\" + paramCmd + "_inputjson.json", requestJson);
                }

            }
            return postInfo;
        }
        private bool IsXml(string paramJson)
        {
            if (string.IsNullOrWhiteSpace(paramJson))
                return false;

            var trimmed = paramJson.TrimStart();
            return trimmed.StartsWith("<");
        }
        private SimplisityInfo BuildParamInfo(HttpContextWrapper context, bool requestContent = false)
        {
            var paramJson = DNNrocketUtils.RequestParam(context, "paramjson");
            var paramJsonDecode = "";
            var paramInfo = new SimplisityInfo();
            if (paramJson != "")
            {
                paramJsonDecode = HttpUtility.UrlDecode(paramJson);
                if (IsXml(paramJsonDecode)) // Allow XML to be passed by the API call.
                {
                    var sReturn = new SimplisityInfo();
                    sReturn.XMLData = paramJson;
                    return sReturn;
                }
                paramInfo = SimplisityJson.GetSimplisityInfoFromJson(paramJsonDecode, "");

                // Add UserHostAddress, sometimes needed for login security
                paramInfo.SetXmlProperty("genxml/hidden/UserHostAddress", context.Request.UserHostAddress);
                paramInfo.SetXmlProperty("genxml/hidden/UserHostName", context.Request.UserHostName);

                _debugapi = paramInfo.GetXmlPropertyBool("genxml/hidden/debugapi");
                if (_debugapi)
                {
                    var paramCmd = context.Request.QueryString["cmd"];
                    FileUtils.SaveFile(DNNrocketUtils.MapPath("/Portals/_default/RocketLogs/") + "\\" + paramCmd + "_paramjson.json", paramJson);
                }

            }
            if (DNNrocketUtils.RequestParam(context, "localapi") != "")
            {
                // we may have a localapi for the module, to avoid CORS error.
                // This can be used on the templates to ensure we have the correct API call.
                paramInfo.SetXmlProperty("genxml/settings/apiurl", HttpUtility.UrlDecode(DNNrocketUtils.RequestParam(context, "localapi")));
            }            

            paramInfo.PortalId = PortalUtils.GetPortalId();



            // get all query string params
            foreach (string key in context.Request.QueryString.AllKeys)
            {
                var keyValue = context.Request.QueryString[key];
                paramInfo.SetXmlProperty("genxml/urlparams/" + key.ToLower(), keyValue);
            }
            // get all form data (drop the ones we already processed) 
            foreach (string key in context.Request.Form.AllKeys)
            {
                if (key != null)
                {
                    if (key.ToLower() != "paramjson" && key.ToLower() != "inputjson" && key.ToLower() != "remote")
                    {
                        var keyValue = DNNrocketUtils.RequestParam(context, key);
                        // NOTE: This does NOT work with an XML format data. (For XML use GeneralUtils.Base64Encode() and GeneralUtils.Base64Decode() in the data node value)
                        // [TODO: Allow XML format]
                        paramInfo.SetXmlProperty("genxml/form/" + key.ToLower(), keyValue);
                    }
                    if (key.ToLower() == "remote")
                    {
                        // add any remote data to paramsInfo
                        var keyValue = DNNrocketUtils.RequestParam(context, key);
                        var remoteData = new SimplisityInfo();
                        var remote = HttpUtility.UrlDecode(keyValue);
                        remote = GeneralUtils.Base64Decode(GeneralUtils.DeCode(remote)); // string uses decimal code, so it's not changed during post.
                        remoteData.FromXmlItem(remote);
                        paramInfo.AddXmlNode(remoteData.XMLData, "genxml/remote", "genxml");
                    }
                }
            }

            if (requestContent)
            {
                // put the content into a field. Usually used for validation of the request.
                // (WE CANNOT PASS CONTEXT TO .NET STANDARD)
                var requestBinaryContent = context.Request.BinaryRead(HttpContext.Current.Request.ContentLength);
                var requestStringContent = Encoding.ASCII.GetString(requestBinaryContent);
                paramInfo.SetXmlProperty("genxml/requestcontent", requestStringContent);
            }

            _sessionParams = new SessionParams(paramInfo);
            //Check for invalid CultureCode
            if (_sessionParams.CultureCode == "" || _sessionParams.CultureCode.Length > 5)
            {
                _sessionParams.CultureCode = DNNrocketUtils.GetCurrentCulture();
                paramInfo.SetXmlProperty("genxml/hidden/culturecode", DNNrocketUtils.GetCurrentCulture());
            }
            if (_sessionParams.CultureCodeEdit == "" || _sessionParams.CultureCodeEdit.Length > 5)
            {
                _sessionParams.CultureCodeEdit = DNNrocketUtils.GetEditCulture();
                paramInfo.SetXmlProperty("genxml/hidden/culturecode", DNNrocketUtils.GetEditCulture());
            }

            if (DNNrocketUtils.IsMobile())
            {
                paramInfo.SetXmlProperty("genxml/hidden/ismobile", "True");
            }
            else
            {
                paramInfo.SetXmlProperty("genxml/hidden/ismobile", "False");
            }

            // Get languages. (/culturecode) is now a legacy field.
            var simplisity_language = DNNrocketUtils.GetCookieValue("simplisity_language");
            if (simplisity_language == "")
            {
                simplisity_language = DNNrocketUtils.GetCurrentCulture();
                DNNrocketUtils.SetCookieValue("simplisity_language", simplisity_language);
            }
            var simplisity_editlanguage = DNNrocketUtils.GetCookieValue("simplisity_editlanguage");
            if (simplisity_editlanguage == "")
            {
                simplisity_editlanguage = DNNrocketUtils.GetCurrentCulture();
                DNNrocketUtils.SetCookieValue("simplisity_editlanguage", simplisity_editlanguage);
            }
            paramInfo.SetXmlProperty("genxml/hidden/simplisity_language", simplisity_language);
            paramInfo.SetXmlProperty("genxml/hidden/simplisity_editlanguage", simplisity_editlanguage);


            return paramInfo;
        }

        private void TrackCmd(ref string paramCmd, SystemLimpet systemData, ref RocketInterface rocketInterface, ref SimplisityInfo paramInfo)
        {
            var sessionParams = new SessionParams(paramInfo);
            var userParams = new UserParams(sessionParams.BrowserSessionId);
            if (paramInfo.GetXmlPropertyBool("genxml/hidden/reload"))
            {
                var menucmd = userParams.GetCommand(systemData.SystemKey);
                if (menucmd != "")
                {
                    paramCmd = menucmd;
                    paramInfo = userParams.GetParamInfo(systemData.SystemKey);
                    var interfacekey = userParams.GetInterfaceKey(systemData.SystemKey);
                    rocketInterface = new RocketInterface(systemData.SystemInfo, interfacekey);

                    // it might be a change of langauge (reload)
                    // Change the langauge to the session language.
                    paramInfo.SetXmlProperty("genxml/hidden/culturecode", sessionParams.CultureCode);
                    paramInfo.SetXmlProperty("genxml/hidden/culturecodeedit", sessionParams.CultureCodeEdit);
                }
            }
            else
            {
                if (paramInfo.GetXmlPropertyBool("genxml/hidden/track")) userParams.Track(systemData.SystemKey, paramCmd, paramInfo, rocketInterface.InterfaceKey);
            }
        }
        /// <summary>
        /// Admin Actions for Action Endpoint [TODO: rewrite to be cleaner]
        /// </summary>
        /// <param name="postInfo"></param>
        /// <param name="paramInfo"></param>
        /// <param name="paramCmd"></param>
        /// <param name="systemkey"></param>
        /// <returns></returns>
        private string ProcessAction(SimplisityInfo postInfo, SimplisityInfo paramInfo, string paramCmd, string systemkey)
        {
            var strOut = "ERROR ProcessAction Cmd: " + paramCmd;

            try
            {
                // Check if we have a "scmdprocess" param.
                // A specific process command allows activation of a command in this method and then continues processing the original command.
                // This is usually used for things like edit language change, where you do not want to reload the page.
                var scmdprocess = paramInfo.GetXmlProperty("genxml/hidden/scmdprocess");
                if (scmdprocess != "") paramCmd = scmdprocess; 
                
                var objCtrl = new DNNrocketController();

                systemkey = systemkey.Trim(' ');
                if (systemkey == "") paramInfo.GetXmlProperty("genxml/hidden/systemkey").Trim(' ');
                if (systemkey == "" && paramCmd.Contains("_")) systemkey = paramCmd.Split('_')[0];
                if (systemkey == "") systemkey = "dnnrocket";
                var systemData = SystemSingleton.Instance(systemkey);

                var interfacekey = paramInfo.GetXmlProperty("genxml/hidden/interfacekey");
                if (interfacekey == "") interfacekey = paramInfo.GetXmlProperty("genxml/urlparams/interfacekey").Trim(' ');
                if (interfacekey == "") interfacekey = paramInfo.GetXmlProperty("genxml/hidden/i").Trim(' '); // reduce chars
                if (interfacekey == "") interfacekey = paramInfo.GetXmlProperty("genxml/urlparams/i").Trim(' ');
                if (interfacekey == "") interfacekey = paramCmd.Split('_')[0];
                if (interfacekey == "") interfacekey = systemkey;

                paramInfo.SetXmlProperty("genxml/hidden/systemkey", systemkey);
                paramInfo.SetXmlProperty("genxml/hidden/userhostaddress", HttpContext.Current.Request.UserHostAddress);

                switch (paramCmd)
                {
                    case "changeculture":
                        var lang = paramInfo.GetXmlProperty("genxml/hidden/selectedculturecode");
                        if (lang == "") lang = paramInfo.GetXmlProperty("genxml/hidden/culturecode");
                        paramInfo.SetXmlProperty("genxml/hidden/simplisity_language", lang); // set the current value to the selected value.
                        DNNrocketUtils.SetCookieValue("simplisity_language", lang);
                        DNNrocketUtils.SetCookieValue("language", lang); // DNN legacy
                        strOut = lang; // the page will reload after the call
                        break;
                    case "changeeditculture":
                        var editlang = paramInfo.GetXmlProperty("genxml/hidden/selectedculturecode");
                        if (editlang == "") editlang = paramInfo.GetXmlProperty("genxml/hidden/culturecode");
                        paramInfo.SetXmlProperty("genxml/hidden/simplisity_editlanguage", editlang); // set the current value to the selected value.
                        DNNrocketUtils.SetCookieValue("simplisity_editlanguage", editlang);
                        DNNrocketUtils.SetCookieValue("editlang", editlang); // DNN legacy
                        strOut = editlang; // the page will reload after the call
                        break;
                    case "login_login":
                        UserUtils.DoLogin(postInfo, paramInfo);
                        strOut = ""; // the page will reload after the call
                        break;
                    case "login_register":
                        strOut = UserUtils.RegisterForm(systemData.SystemInfo, postInfo, interfacekey, UserUtils.GetCurrentUserId());
                        break;
                    case "login_doregister":
                        strOut = UserUtils.RegisterUser(postInfo, DNNrocketUtils.GetCurrentCulture());
                        if (strOut == "")
                        {
                            var registrationType = PortalUtils.GetUserRegistration(PortalUtils.GetPortalId());
                            if (registrationType == (int)DotNetNuke.Common.Globals.PortalRegistrationType.PublicRegistration)
                            {
                                UserUtils.DoLogin(postInfo, paramInfo);
                            }
                            else if (registrationType == (int)DotNetNuke.Common.Globals.PortalRegistrationType.PrivateRegistration)
                            {
                                strOut = DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.PrivateConfirmationMessage");
                            }
                            else
                            {
                                strOut = DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.VerifiedMembership");
                            }
                        }
                        break;
                    case "getsidemenu":
                        strOut = GetSideMenu(paramInfo, systemkey);
                        break;
                    case "gettopbar":
                        strOut = GetTopBar(paramInfo, systemkey);
                        break;
                    case "rocketapi_clearallcache":
                        if (UserUtils.IsAdministrator()) strOut = ClearCache();
                        break;
                    case "rocketapi_cleartempdb":
                        if (UserUtils.IsSuperUser()) strOut = ClearTempDB();
                        break;
                    case "rocketapi_recycleapppool":
                        if (UserUtils.IsSuperUser()) strOut = RecycleAppPool();
                        break;
                    case "global_globaldetail":
                        if (UserUtils.IsSuperUser()) strOut = SystemGlobalDetail(paramInfo);
                        break;
                    case "global_globalsave":
                        if (UserUtils.IsSuperUser())
                        {
                            SystemGlobalSave(postInfo);
                            strOut = SystemGlobalDetail(paramInfo);
                        }
                        break;
                    case "global_addexternalapi":
                        if (UserUtils.IsSuperUser()) strOut = AddGlobalExternalApi(paramInfo);
                        break;
                    case "global_deleteexternalapi":
                        if (UserUtils.IsSuperUser()) strOut = DeleteGlobalExternalApi(paramInfo);
                        break;                        
                    case "global_installscheduler":
                        if (UserUtils.IsSuperUser())
                        {
                            SchedulerUtils.SchedulerInstall();
                            strOut = SystemGlobalDetail(paramInfo);
                        }
                        break;
                    case "global_uninstallscheduler":
                        if (UserUtils.IsSuperUser())
                        {
                            SchedulerUtils.SchedulerUnInstall();
                            strOut = SystemGlobalDetail(paramInfo);
                        }
                        break;
                    case "global_resetaccesscodes":
                        if (UserUtils.IsSuperUser())
                        {
                            GlobalResetAccessCodes();
                            strOut = SystemGlobalDetail(paramInfo);
                        }
                        break;
                    case "rocketapi_autologin":
                        strOut = AutoLoginCodeFile(paramInfo);
                        break;

                    default:
                        strOut = "process"; // process the provider              
                        break;
                }
                if (scmdprocess != "") strOut = "process"; // continue processing
                if (strOut.StartsWith("ERROR")) LogUtils.LogSystem(strOut);
            }
            catch (Exception ex)
            {
                strOut = LogUtils.LogException(ex);
            }
            return strOut;
        }

        private HttpResponseMessage ProcessProvider(string paramCmd, SimplisityInfo postInfo, SimplisityInfo paramInfo, SystemLimpet systemData, RocketInterface rocketInterface)
        {
            var strOut = "ERROR ProcessProvider Cmd: " + paramCmd + " systemkey:" + systemData.SystemKey;
            object jsonReturn = null;
            object xmlReturn = null;
            var returnDictionary = new Dictionary<string, object>();

            // before event
            var rtnDictInfo = DNNrocketUtils.EventProviderBefore(paramCmd, systemData, postInfo, paramInfo, "");
            if (rtnDictInfo.ContainsKey("post")) postInfo = (SimplisityInfo)rtnDictInfo["post"];
            if (rtnDictInfo.ContainsKey("param")) paramInfo = (SimplisityInfo)rtnDictInfo["param"];

            // command action
            var statusCode = "00";
            var errorMsg = "";
            if (rocketInterface.Exists)
            {

                returnDictionary = DNNrocketUtils.GetProviderReturn(paramCmd, systemData.SystemInfo, rocketInterface, postInfo, paramInfo, TemplateRelPath, "");

                if (returnDictionary.ContainsKey("redirect"))
                {
                    var redirectResp = this.Request.CreateResponse(HttpStatusCode.Redirect);
                    if (Uri.TryCreate((string)returnDictionary["redirect"], UriKind.RelativeOrAbsolute, out var uri))
                    {
                        redirectResp.Headers.Location = uri;
                    }
                    return redirectResp;
                }
                if (returnDictionary.ContainsKey("outputhtml"))
                {
                    strOut = (string)returnDictionary["outputhtml"];
                }
                if (returnDictionary.ContainsKey("filenamepath"))
                {
                    var downloadname = "download.zip";
                    if (returnDictionary.ContainsKey("downloadname")) downloadname = (string)returnDictionary["downloadname"];
                    DownloadFile((string)returnDictionary["filenamepath"], downloadname);
                }
                if (returnDictionary.ContainsKey("downloadfiledata"))
                {
                    var downloadname = "download.zip";
                    if (returnDictionary.ContainsKey("downloadname")) downloadname = (string)returnDictionary["downloadname"];
                    DownloadStringAsFile((string)returnDictionary["downloadfiledata"], downloadname);
                }
                if (returnDictionary.ContainsKey("outputjson")) jsonReturn = returnDictionary["outputjson"];
                if (returnDictionary.ContainsKey("outputxml")) xmlReturn = returnDictionary["outputxml"];

                if (returnDictionary.ContainsKey("razor-statuscode")) statusCode = returnDictionary["razor-statuscode"].ToString();
                if (returnDictionary.ContainsKey("razor-errormsg")) errorMsg = returnDictionary["razor-errormsg"].ToString();

            }

            // after Event
            var returnDictionaryAfterEvent = DNNrocketUtils.EventProviderAfter(paramCmd, systemData, postInfo, paramInfo, "");
            if (returnDictionaryAfterEvent.ContainsKey("outputhtml")) strOut = (string)returnDictionaryAfterEvent["outputhtml"];
            if (returnDictionaryAfterEvent.ContainsKey("outputjson")) jsonReturn = returnDictionaryAfterEvent["outputjson"];
            if (returnDictionaryAfterEvent.ContainsKey("outputxml")) xmlReturn = returnDictionaryAfterEvent["outputxml"];

            #region "return results"

            HttpResponseMessage resp = null;

            if (jsonReturn != null)
            {
                if (jsonReturn.GetType() != typeof(string))
                    resp = this.Request.CreateResponse(HttpStatusCode.OK, jsonReturn, System.Net.Http.Formatting.JsonMediaTypeFormatter.DefaultMediaType);
                else
                {
                    resp = this.Request.CreateResponse(HttpStatusCode.OK);
                    resp.Content = new StringContent(jsonReturn.ToString(), System.Text.Encoding.UTF8, "application/json");
                }
            }
            if (xmlReturn != null)
            {
                if (xmlReturn.GetType() != typeof(string))
                    resp = this.Request.CreateResponse(HttpStatusCode.OK, xmlReturn, System.Net.Http.Formatting.XmlMediaTypeFormatter.DefaultMediaType);
                else
                {
                    resp = this.Request.CreateResponse(HttpStatusCode.OK);
                    resp.Content = new StringContent(xmlReturn.ToString(), System.Text.Encoding.UTF8, "application/xml");
                }
            }

            if (resp == null) resp = this.Request.CreateResponse(HttpStatusCode.OK, strOut, "text/plain");

            resp.Headers.Add("razor-statuscode", statusCode);
            resp.Headers.Add("razor-errormsg", GeneralUtils.Base64Encode(errorMsg));

            // add headers for SEO page
            foreach (var h in returnDictionary)
            {
                if (h.Key.StartsWith("remote-")) resp.Headers.Add(h.Key, GeneralUtils.Base64Encode(h.Value.ToString()));
            }

            return resp;

            #endregion

        }



        private string GetSideMenu(SimplisityInfo sInfo, string systemkey)
        {
            try
            {
                var rtn = (string)CacheUtils.GetCache("sidemenu" + systemkey + UserUtils.GetCurrentUserId(), PortalUtils.GetCurrentPortalId().ToString());
                if (rtn != null) return rtn;

                var systemData = SystemSingleton.Instance(systemkey);
                if (!systemData.Exists) return "ERROR: No SystemKey, Missing system.rules";

                var template = sInfo.GetXmlProperty("genxml/hidden/template");
                if (template == "") template = "SideMenu.cshtml";

                var razorTempl = "";
                if (systemkey == "rocketportal") // stop folder being created
                {
                    var appThemeDNNrocket = new AppThemeDNNrocketLimpet(systemkey);
                    razorTempl = appThemeDNNrocket.GetTemplate(template);
                }
                else
                {
                    var appThemeSystem = new AppThemeSystemLimpet(PortalUtils.GetCurrentPortalId(), systemkey);
                    razorTempl = appThemeSystem.GetTemplate(template);
                    if (razorTempl == "")
                    {
                        var appThemeDNNrocket = new AppThemeDNNrocketLimpet(systemkey);
                        razorTempl = appThemeDNNrocket.GetTemplate(template);
                    }
                }

                var dataObjects = new Dictionary<string, object>();
                dataObjects.Add("systemdata",systemData);
                var pr = RenderRazorUtils.RazorProcessData(razorTempl, null, dataObjects, null, _sessionParams, true);
                if (pr.ErrorMsg != "") return pr.ErrorMsg;
                CacheUtils.SetCache("sidemenu" + systemkey + UserUtils.GetCurrentUserId(), pr.RenderedText, PortalUtils.GetCurrentPortalId().ToString());
                return pr.RenderedText;
            }
            catch (Exception ex)
            {
                return ex.ToString();
            }
        }
        private string GetTopBar(SimplisityInfo sInfo, string systemkey)
        {
            try
            {
                var sessionParams = new SessionParams(sInfo); // reload to ensure we get the lastest langauge.
                var template = sInfo.GetXmlProperty("genxml/hidden/template");
                if (template == "") template = "TopBar.cshtml";
                var passSettings = sInfo.ToDictionary();

                var razorTempl = "";
                if (systemkey == "rocketportal") // stop folder being created
                {
                    var appThemeDNNrocket = new AppThemeDNNrocketLimpet(systemkey);
                    razorTempl = appThemeDNNrocket.GetTemplate(template);
                }
                else
                {
                    var appThemeSystem = new AppThemeSystemLimpet(PortalUtils.GetCurrentPortalId(), systemkey);
                    razorTempl = appThemeSystem.GetTemplate(template);
                    if (razorTempl == "")
                    {
                        var appThemeDNNrocket = new AppThemeDNNrocketLimpet(systemkey);
                        razorTempl = appThemeDNNrocket.GetTemplate(template);
                    }
                }

                var pr = RenderRazorUtils.RazorProcessData(razorTempl, sInfo, null, passSettings, sessionParams, true);
                if (pr.StatusCode != "00") return pr.ErrorMsg;
                return pr.RenderedText;
            }
            catch (Exception ex)
            {
                return ex.ToString();
            }
        }

        private string DownloadFile(string filenamepath, string downloadname)
        {
            var strOut = "";
            if (filenamepath != "")
            {
                strOut = filenamepath; // return this is error.
                if (downloadname == "") downloadname = Path.GetFileName(filenamepath);
                try
                {
                    HttpResponse response = HttpContext.Current.Response;
                    response.ClearContent();
                    response.Clear();
                    response.ContentType = "text/plain";
                    response.AppendHeader("content-disposition", "attachment; filename=" + downloadname);
                    response.TransmitFile(filenamepath);
                    response.Flush();
                    response.End();
                }
                catch (Exception ex)
                {
                    var errmsg = ex.ToString();
                    // ignore, robots can cause error on thread abort.
                }
            }
            return strOut;
        }

        private string DownloadStringAsFile(string filedata, string downloadname = "")
        {
            var strOut = "";
            if (filedata != "")
            {
                if (downloadname == "") downloadname = "downloadfile.txt";
                try
                {
                    HttpResponse response = HttpContext.Current.Response;
                    response.ClearContent();
                    response.Clear();
                    response.ContentType = "text/plain";
                    response.AppendHeader("content-disposition", "attachment; filename=" + downloadname);
                    response.Write(filedata);
                    response.Flush();
                    response.End();
                }
                catch (Exception ex)
                {
                    var errmsg = ex.ToString();
                    // ignore, robots can cause error on thread abort.
                }
            }
            return strOut;
        }

        private string ClearCache()
        {
            CacheFileUtils.ClearFileCacheAllPortals();
            CacheUtils.ClearAllCache();
            DNNrocketUtils.ClearAllCache();

            var appThemeSystem = new AppThemeDNNrocketLimpet(PortalUtils.GetCurrentPortalId(), "api");
            var razorTempl = appThemeSystem.GetTemplate("CloseParsonabar.cshtml");
            var globalData = new SystemGlobalData();

            var pr = RenderRazorUtils.RazorProcessData(razorTempl, globalData, null, null, _sessionParams, true);
            if (pr.StatusCode != "00") return pr.ErrorMsg;
            return pr.RenderedText;
        }
        private string ClearTempDB()
        {
            ClearCache();
            DNNrocketUtils.ClearTempDB();
            return "OK";
        }
        private string RecycleAppPool()
        {
            ClearCache();
            DNNrocketUtils.RecycleApplicationPool();

            var appThemeSystem = new AppThemeDNNrocketLimpet(PortalUtils.GetCurrentPortalId(), "api");
            var razorTempl = appThemeSystem.GetTemplate("CloseParsonabar.cshtml");
            var globalData = new SystemGlobalData();

            var pr = RenderRazorUtils.RazorProcessData(razorTempl, globalData, null, null, _sessionParams, true);
            if (pr.StatusCode != "00") return pr.ErrorMsg;
            return pr.RenderedText;
        }
        private string AutoLoginCodeFile(SimplisityInfo paramInfo)
        {
            if (UserUtils.IsAuthorised())
            {
                var redirectsystemkey = paramInfo.GetXmlProperty("genxml/hidden/redirectsystemkey");
                var newportal = paramInfo.GetXmlPropertyInt("genxml/hidden/newportal");
                paramInfo.SetXmlProperty("genxml/username", UserUtils.GetCurrentUserName());
                paramInfo.SetXmlProperty("genxml/useremail", UserUtils.GetCurrentUserEmail());
                paramInfo.SetXmlProperty("genxml/userhostaddress", HttpContext.Current.Request.UserHostAddress);                
                var logincode = DNNrocketUtils.SetTempStorage(paramInfo,"",1);
                var portalUrl = PortalUtils.DefaultPortalAlias(newportal);
                return "http://" + portalUrl + "?autologin=" + logincode;
            }
            return "";
        }
        
        private String SystemGlobalDetail(SimplisityInfo paramInfo)
        {
            var passSettings = paramInfo.ToDictionary();
            var appThemeSystem = new AppThemeDNNrocketLimpet(PortalUtils.GetCurrentPortalId(), "rocketportal");
            var razorTempl = appThemeSystem.GetTemplate("GlobalDetail.cshtml");

            SchedulerUtils.SchedulerIsInstalled();
            var globalData = new SystemGlobalData();
            var pr = RenderRazorUtils.RazorProcessData(razorTempl, globalData, null, passSettings, _sessionParams, true);
            if (pr.StatusCode != "00") return pr.ErrorMsg;
            return pr.RenderedText;
        }

        private void SystemGlobalSave(SimplisityInfo postInfo)
        {
            var globalData = new SystemGlobalData();
            globalData.Save(postInfo);
            ClearCache();
        }
        private String DisplayGlobalExternalApi(SimplisityInfo paramInfo)
        {
            var globalData = new SystemGlobalData();
            var passSettings = paramInfo.ToDictionary();
            var appThemeSystem = new AppThemeDNNrocketLimpet(PortalUtils.GetCurrentPortalId(), "rocketportal");
            var razorTempl = appThemeSystem.GetTemplate("ExternalApiList.cshtml");
            var pr = RenderRazorUtils.RazorProcessData(razorTempl, globalData, null, passSettings, _sessionParams, true);
            if (pr.StatusCode != "00") return pr.ErrorMsg;
            return pr.RenderedText;
        }

        private String AddGlobalExternalApi(SimplisityInfo paramInfo)
        {
            var globalData = new SystemGlobalData();
            globalData.AddExternalAPI();
            globalData.Update();
            return DisplayGlobalExternalApi(paramInfo);
        }
        private String DeleteGlobalExternalApi(SimplisityInfo paramInfo)
        {
            var globalData = new SystemGlobalData();
            var idx = paramInfo.GetXmlPropertyInt("genxml/hidden/idx");
            globalData.DeleteExternalAPI(idx);
            globalData.Update();
            return DisplayGlobalExternalApi(paramInfo);
        }
        private void GlobalResetAccessCodes()
        {
            var globalData = new SystemGlobalData();
            globalData.RegenerateAccessCodes();
            globalData.Update();
            ClearCache();
        }



    }

}
