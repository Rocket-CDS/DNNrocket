using DNNrocketAPI.Components;
using DotNetNuke.Common.Utilities;
using DotNetNuke.Entities.Modules;
using DotNetNuke.Entities.Portals;
using DotNetNuke.UI.Skins;
using DotNetNuke.UI.Containers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using DotNetNuke.Web.Client.ClientResourceManagement;
using ClientDependency.Core;

namespace DNNrocketAPI.Components
{
    /// <summary>
    /// HTTP Module to replace the skin and clear old skin's scripts
    /// </summary>
    public class HttpModuleRocket : IHttpModule
    {
        private const string WebAppOriginAssociationPath = "/.well-known/web-app-origin-association";
        private const string DefaultWebAppId = "";

        private const string HstsHeaderName = "Strict-Transport-Security";

        public void Init(HttpApplication application)
        {
            application.BeginRequest += OnBeginRequest; // Earlier!
            application.PreRequestHandlerExecute += OnPreRequestHandlerExecute;
            application.PreSendRequestHeaders += OnPreSendRequestHeaders;
        }

        private void OnBeginRequest(object source, EventArgs e)
        {
            HttpContext context = HttpContext.Current;

            if (TryServeWebAppOriginAssociation(context))
                return;

            var portalSettings = PortalUtils.GetCurrentPortalSettings();
            if (portalSettings != null)
            {
                string cookieName = "_SkinSrc" + portalSettings.PortalId;
                if (context.Request.Cookies[cookieName] != null)
                {
                    // Remove from request cookies (current request)
                    context.Request.Cookies.Remove(cookieName);

                    // Expire in response (future requests)
                    HttpCookie cookie = new HttpCookie(cookieName)
                    {
                        Expires = DateTime.Now.AddDays(-1)
                    };
                    context.Response.Cookies.Add(cookie);
                }
            }

            CheckLoginRedirect(context);
        }

        /// <summary>
        /// Adds the Strict-Transport-Security (HSTS) response header, but only when
        /// the current request is actually secure (HTTPS). This ties the header
        /// directly to the real connection state of each request, so it can never
        /// disagree with the site's own SSL enforcement (e.g. DNN's "SSL Enforced"
        /// portal alias setting) - if a request isn't secure, the header is simply
        /// not added for that response.
        /// </summary>
        private void OnPreSendRequestHeaders(object sender, EventArgs e)
        {
            var application = sender as HttpApplication;
            var response = application?.Response;
            var request = application?.Request;

            if (response == null || request == null)
            {
                return;
            }

            var globalData = new SystemGlobalData();
            if (!globalData.HstsEnabled)
            {
                return;
            }

            // Only add the header on genuinely secure requests.
            // If SSL Enforced is ever off for a given portal alias, this request
            // simply won't be secure, and the header is correctly skipped.
            if (!request.IsSecureConnection)
            {
                return;
            }

            // Avoid adding it twice (e.g. if IIS or another layer already added it).
            if (response.Headers[HstsHeaderName] != null)
            {
                return;
            }

            response.Headers.Add(HstsHeaderName, "max-age=" + globalData.HstsMaxAge);
        }

        /// <summary>
        /// Answers /.well-known/web-app-origin-association directly,
        /// can treat this site as in scope (manifest scope_extensions). DNN's URL rewriter would otherwise
        /// return a 404 for this extension-less URL. The app id is the origin of the External API entry with
        /// "LOGINREDIRECT" in its ApiKey (the login hub), falling back to the redirect site.
        /// </summary>
        private bool TryServeWebAppOriginAssociation(HttpContext context)
        {
            try
            {
                var rawUrl = context.Request.RawUrl ?? string.Empty;
                var queryIndex = rawUrl.IndexOf('?');
                var path = queryIndex >= 0 ? rawUrl.Substring(0, queryIndex) : rawUrl;

                if (!string.Equals(path.TrimEnd('/'), WebAppOriginAssociationPath, StringComparison.OrdinalIgnoreCase))
                    return false;

                var appId = DefaultWebAppId;
                try
                {
                    var globalData = new SystemGlobalData();
                    foreach (var apiEntry in globalData.GetExternalAPIs())
                    {
                        if (!string.IsNullOrEmpty(apiEntry.ApiKey) &&
                            apiEntry.ApiKey.Contains("LOGINREDIRECT") &&
                            !string.IsNullOrEmpty(apiEntry.ApiUrl) &&
                            Uri.TryCreate(apiEntry.ApiUrl, UriKind.Absolute, out Uri hubUri))
                        {
                            // The manifest id is the origin only, so drop any path or query on the login URL.
                            appId = hubUri.GetLeftPart(UriPartial.Authority) + "/";
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogUtils.LogException(ex);
                }

                var json = "{\"" + appId.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\":{\"scope\":\"/\"}}";

                context.Response.Clear();
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                context.Response.Cache.SetCacheability(HttpCacheability.Public);
                context.Response.Cache.SetMaxAge(TimeSpan.FromHours(1));
                context.Response.Write(json);
                context.ApplicationInstance.CompleteRequest();
                return true;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
                return false;
            }
        }

        /// <summary>
        /// Intercepts requests that resolve to DNN's own Login page (either via a direct
        /// request to /Login or ctl=Login, or because DNN already issued its own 302 to
        /// that page) and forwards the browser to an externally configured login hub,
        /// when an External API entry with "LOGINREDIRECT" in its ApiKey is configured.
        /// </summary>
        private void CheckLoginRedirect(HttpContext context)
        {
            try
            {
                var rawUrl = context.Request.RawUrl ?? string.Empty;

                bool isLoginRequest =
                    rawUrl.IndexOf("/Login", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rawUrl.IndexOf("ctl=Login", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    rawUrl.IndexOf("ctl/Login", StringComparison.OrdinalIgnoreCase) >= 0;

                if (!isLoginRequest)
                    return;

                var globalData = new SystemGlobalData();
                var apiList = globalData.GetExternalAPIs();

                foreach (var apiEntry in apiList)
                {
                    if (!string.IsNullOrEmpty(apiEntry.ApiKey) &&
                        apiEntry.ApiKey.Contains("LOGINREDIRECT") &&
                        !string.IsNullOrEmpty(apiEntry.ApiUrl))
                    {
                        var redirectUrl = apiEntry.ApiUrl;

                        // Determine the requested culture directly from the request,
                        // since Thread.CurrentThread.CurrentCulture is not yet set this early in the pipeline.
                        string cultureCode = null;
                        if (context.Request.QueryString["language"] != null)
                        {
                            cultureCode = context.Request.QueryString["language"];
                        }
                        else if (context.Request.Cookies["language"] != null)
                        {
                            cultureCode = context.Request.Cookies["language"].Value;
                        }

                        if (!string.IsNullOrEmpty(cultureCode))
                        {
                            redirectUrl += (redirectUrl.IndexOf("?", StringComparison.Ordinal) >= 0 ? "&" : "?") + "language=" + cultureCode.ToLower();
                        }

                        context.Response.Clear();
                        context.Response.StatusCode = 302;
                        context.Response.RedirectLocation = redirectUrl;
                        context.Response.End();
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        private void OnPreRequestHandlerExecute(object source, EventArgs e)
        {
            try
            {
                HttpContext context = HttpContext.Current;
                if (!(context.Handler is Page page))
                {
                    return;
                }

                if (context.Items["HttpModuleRocket_InitCompleteHooked"] != null)
                {
                    return;
                }

                context.Items["HttpModuleRocket_InitCompleteHooked"] = true;
                page.InitComplete += Page_InitComplete;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }

        private void Page_InitComplete(object sender, EventArgs e)
        {
            try
            {
                Page page = (Page)sender;
                HttpContext context = HttpContext.Current;

                // Clear the SkinSrc cookie set by RocketSkinModelFactory
                var portalSettings = PortalUtils.GetCurrentPortalSettings();
                if (portalSettings != null)
                {
                    string cookieName = "_SkinSrc" + portalSettings.PortalId;
                    if (context.Request.Cookies[cookieName] != null)
                    {
                        HttpCookie cookie = new HttpCookie(cookieName)
                        {
                            Expires = DateTime.Now.AddDays(-1)
                        };
                        context.Response.Cookies.Add(cookie);
                    }
                }

                // Get ctl parameter
                var ctl = GetCtlParameter(context);
                if (string.IsNullOrEmpty(ctl)) return;

                // Only apply the Rocket skin for Rocket modules
                if (!IsRocketModule(context)) return;

                // Determine which skin to apply
                string newSkinSrc = DetermineSkinToApply(portalSettings, ctl);
                if (string.IsNullOrEmpty(newSkinSrc)) return;

                // Format the skin source
                string formattedSkinSrc = SkinController.FormatSkinSrc(newSkinSrc + ".ascx", portalSettings);

                // Find the existing Skin control
                Skin existingSkin = FindSkinControl(page);
                if (existingSkin == null) return;

                // Load the NEW skin
                Skin newSkin = LoadSkinDirectly(page, formattedSkinSrc);
                if (newSkin == null) return;

                // Replace the skin
                ReplaceSkinControl(page, existingSkin, newSkin);

                // Also force a title-less container for this module. Swapping the
                // Skin only replaces the page chrome; the Container (which renders
                // the module title bar) is a separate, independent DNN assignment
                // that the skin swap above does not touch.
                int moduleId = GetModuleIdParameter(context);
                if (moduleId > 0)
                {
                    SwapModuleContainer(page, portalSettings, moduleId);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }

        private int GetModuleIdParameter(HttpContext context)
        {
            var midStr = DNNrocketUtils.RequestQueryStringParam(context, "mid");
            if (string.IsNullOrEmpty(midStr)) midStr = DNNrocketUtils.RequestQueryStringParam(context, "moduleid");
            int.TryParse(midStr, out int moduleId);
            return moduleId;
        }

        /// <summary>
        /// Replaces the Container control wrapping the given module with a
        /// title-less container. Rather than tearing the already-initialized
        /// module control out of the old container (which left the control
        /// tree in a broken state - blank page on some DNN versions), the new
        /// container is given the module's ModuleInfo via the same public
        /// SetModuleConfiguration API that DNN itself uses, so it builds its
        /// own fresh ModuleHost/module control through the normal pipeline.
        /// </summary>
        private void SwapModuleContainer(Page page, PortalSettings portalSettings, int moduleId)
        {
            try
            {
                var containerSrc = PortalController.GetPortalSetting(
                    "rocketnonecontainer", portalSettings.PortalId, "[G]Containers/RocketEdit/None");

                string formattedContainerSrc = SkinController.FormatSkinSrc(containerSrc + ".ascx", portalSettings);

                Container existingContainer = FindContainerControl(page, moduleId);
                if (existingContainer == null) return;

                ModuleInfo moduleConfiguration = existingContainer.ModuleConfiguration;
                if (moduleConfiguration == null) return;

                if (!(page.LoadControl(formattedContainerSrc) is Container newContainer)) return;

                Control parent = existingContainer.Parent;
                if (parent == null) return;
                int index = parent.Controls.IndexOf(existingContainer);
                if (index < 0) return;

                parent.Controls.RemoveAt(index);
                parent.Controls.AddAt(index, newContainer);

                newContainer.SetModuleConfiguration(moduleConfiguration);
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }

        private Container FindContainerControl(Control root, int moduleId)
        {
            if (root is Container container &&
                container.ModuleConfiguration != null &&
                container.ModuleConfiguration.ModuleID == moduleId)
            {
                return container;
            }

            foreach (Control child in root.Controls)
            {
                var found = FindContainerControl(child, moduleId);
                if (found != null) return found;
            }
            return null;
        }

        private Skin LoadSkinDirectly(Page page, string skinPath)
        {
            try
            {
                var loadSkinMethod = typeof(Skin).GetMethod("LoadSkin",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

                if (loadSkinMethod != null)
                {
                    var skin = (Skin)loadSkinMethod.Invoke(null, new object[] { page, skinPath });
                    return skin;
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return null;
        }

        private Skin FindSkinControl(Control root)
        {
            if (root is Skin skin) return skin;

            foreach (Control child in root.Controls)
            {
                var found = FindSkinControl(child);
                if (found != null) return found;
            }
            return null;
        }

        private void ReplaceSkinControl(Page page, Skin oldSkin, Skin newSkin)
        {
            try
            {
                Control parent = oldSkin.Parent;
                if (parent == null) return;

                int index = parent.Controls.IndexOf(oldSkin);
                if (index < 0) return;

                parent.Controls.RemoveAt(index);
                parent.Controls.AddAt(index, newSkin);
                newSkin.ID = "dnn";
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }

        /// <summary>
        /// Returns true only when the module referenced by the "mid" query string parameter
        /// has a DesktopModule.ModuleName that starts with "Rocket".
        /// </summary>
        private bool IsRocketModule(HttpContext context)
        {
            var midStr = DNNrocketUtils.RequestQueryStringParam(context, "mid");
            if (string.IsNullOrEmpty(midStr)) midStr = DNNrocketUtils.RequestQueryStringParam(context, "moduleid");
            if (string.IsNullOrEmpty(midStr)) return false;

            if (!int.TryParse(midStr, out int moduleId)) return false;

            try
            {
                var moduleController = new ModuleController();
                ModuleInfo moduleInfo = moduleController.GetModule(moduleId, Null.NullInteger, true);
                if (moduleInfo == null) return false;
                if (moduleInfo.DesktopModule == null) return false;

                return moduleInfo.DesktopModule.ModuleName.StartsWith("Rocket", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
                return false;
            }
        }

        private string GetCtlParameter(HttpContext context)
        {
            var ctl = DNNrocketUtils.RequestQueryStringParam(context, "ctl");
            if (!string.IsNullOrEmpty(ctl)) return ctl;

            var segments = context.Request.Url.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < segments.Length - 1; i++)
            {
                if (segments[i].Equals("ctl", StringComparison.OrdinalIgnoreCase))
                    return segments[i + 1];
            }
            return null;
        }
        private string DetermineSkinToApply(PortalSettings portalSettings, string ctlValue)
        {
            if (string.IsNullOrEmpty(ctlValue)) return null;

            var rocketAdmin = PortalController.GetPortalSetting("rocketadminskin", portalSettings.PortalId, "[G]Skins/rocketedit/rocketadmin");
            var rocketEdit = PortalController.GetPortalSetting("rocketeditskin", portalSettings.PortalId, "[G]Skins/rocketedit/rocketedit");

            switch (ctlValue.ToLower())
            {
                case "adminpanel":
                    return rocketAdmin;
                case "edit":
                case "formbuilder":
                case "rocketedit":
                case "apptheme":
                case "module":
                case "settings":
                case "recyclebin":
                    return rocketEdit;
                default:
                    return null;
            }
        }

        public void Dispose() { }
    }
}