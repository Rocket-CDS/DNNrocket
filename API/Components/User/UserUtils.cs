using DotNetNuke.Abstractions.Portals;
using DotNetNuke.Common;
using DotNetNuke.Common.Lists;
using DotNetNuke.Common.Utilities;
using DotNetNuke.Entities.Controllers;
using DotNetNuke.Entities.Host;
using DotNetNuke.Entities.Modules;
using DotNetNuke.Entities.Portals;
using DotNetNuke.Entities.Profile;
using DotNetNuke.Entities.Tabs;
using DotNetNuke.Entities.Users;
using DotNetNuke.Entities.Users.Membership;
using DotNetNuke.Security;
using DotNetNuke.Security.Cookies;
using DotNetNuke.Security.Membership;
using DotNetNuke.Security.Roles;
using DotNetNuke.Services.FileSystem;
using DotNetNuke.Services.Localization;
using DotNetNuke.Services.Mail;
using DotNetNuke.UI.Skins.Controls;
using DotNetNuke.UI.UserControls;
using RazorEngine;
using RazorEngine.Configuration;
using RazorEngine.Templating;
using Simplisity;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.PeerToPeer;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;
using System.Web.Security;
using System.Web.UI.WebControls;
using System.Xml;

namespace DNNrocketAPI.Components
{
    public static class UserUtils
    {
        public static int GetCurrentUserId()
        {
            try
            {
                if (UserController.Instance.GetCurrentUserInfo() != null)
                {
                    if (HttpContext.Current != null && HttpContext.Current.User.Identity.IsAuthenticated)
                    {
                        return UserController.Instance.GetCurrentUserInfo().UserID;
                    }
                }
                return -1;
            }
            catch (Exception ex)
            {
                var ms = ex.ToString();
                return -1;
            }
        }
        /// <summary>
        /// Remove user from recyclebin (hard delete)
        /// </summary>
        /// <param name="portalId"></param>
        /// <param name="userId"></param>
        /// <param name="notify"></param>
        /// <param name="deleteAdmin"></param>
        public static void RemoveUser(int portalId, int userId, bool notify = false, bool deleteAdmin = false)
        {
            try
            {
                var userInfo = UserController.Instance.GetUserById(portalId, userId);
                if (userInfo != null)
                {
                    var username = userInfo.Username;
                    UserController.RemoveUser(userInfo);

                    // Force ASP.NET Membership provider to drop its internal user cache
                    // This cache survives requests and causes stale UserIDs on re-add
                    System.Web.Security.Membership.GetUser(username, false);

                    // Clear DNN's own cache layers
                    DataCache.ClearPortalCache(portalId, true);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        /// <summary>
        /// Move user to recycle bin.
        /// </summary>
        /// <param name="portalId"></param>
        /// <param name="userId"></param>
        /// <param name="notify"></param>
        /// <param name="deleteAdmin"></param>
        public static void DeleteUser(int portalId, int userId, bool notify = false, bool deleteAdmin = false)
        {
            try
            {
                var userInfo = UserController.Instance.GetUserById(portalId, userId);
                if (userInfo != null)
                {
                    UserController.DeleteUser(ref userInfo, notify, deleteAdmin);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }

        }
        public static void UnDeleteUser(int portalId, int userId)
        {
            try
            {
                var userInfo = UserController.Instance.GetUserById(portalId, userId);
                if (userInfo != null)
                {
                    UserController.RestoreUser(ref userInfo);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }

        }
        public static void SetRemovalRequest(int portalId, int userId, bool remove = true)
        {
            try
            {
                var userInfo = UserController.Instance.GetUserById(portalId, userId);
                if (userInfo != null)
                {
                    UserController.UserRequestsRemoval(userInfo, remove);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        public static string GetCurrentUserDisplayName()
        {
            if (UserController.Instance.GetCurrentUserInfo() != null)
            {
                return UserController.Instance.GetCurrentUserInfo().DisplayName;
            }
            return "";
        }
        public static void SetCurrentUserDisplayName(string displayName)
        {
            try
            {
                var userInfo = UserController.Instance.GetCurrentUserInfo();
                if (userInfo != null && HttpContext.Current != null && HttpContext.Current.User.Identity.IsAuthenticated)
                {
                    userInfo.UpdateDisplayName(displayName);
                    UserController.UpdateUser(userInfo.PortalID, userInfo);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }
        /// <summary>
        /// Sets the display name for any user identified by portalId/userId (not just the current user).
        /// </summary>
        public static void SetDisplayName(int portalId, int userId, string displayName)
        {
            try
            {
                var userInfo = UserController.Instance.GetUserById(portalId, userId);
                if (userInfo != null)
                {
                    userInfo.UpdateDisplayName(displayName);
                    UserController.UpdateUser(portalId, userInfo);
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
        }

        public static string GetCurrentUserName()
        {
            if (UserController.Instance.GetCurrentUserInfo() != null)
            {
                return UserController.Instance.GetCurrentUserInfo().Username;
            }
            return "";
        }
        public static string GetCurrentUserEmail()
        {
            if (UserController.Instance.GetCurrentUserInfo() != null)
            {
                return UserController.Instance.GetCurrentUserInfo().Email;
            }
            return "";
        }
        public static List<string> GetUserRoles(int portalid = -1, int userId = -1)
        {
            var rtnList = new List<string>();
            var u = UserController.Instance.GetCurrentUserInfo();
            if (portalid >= 0 && userId > 0) u = UserController.Instance.GetUserById(portalid, userId);
            foreach (var r in u.Roles)
            {
                rtnList.Add(r);
            }
            return rtnList;
        }
        public static bool ResetPass(string emailaddress, bool sendEmail)
        {
            try
            {
                if (MembershipProviderConfig.PasswordRetrievalEnabled || MembershipProviderConfig.PasswordResetEnabled)
                {
                    var objUser = UserController.GetUserByEmail(PortalSettings.Current.PortalId, emailaddress);
                    if (objUser != null)
                    {

                        var settings = new MembershipPasswordSettings(objUser.PortalID);
                        var expiry = DateTime.Now.AddMinutes(settings.ResetLinkValidity);
                        if (objUser.PasswordResetExpiration < DateTime.Now)
                        {
                            objUser.PasswordResetExpiration = expiry;
                            objUser.PasswordResetToken = Guid.NewGuid();
                            UserController.UpdateUser(objUser.PortalID, objUser);
                        }
                        else if (objUser.PasswordResetExpiration > expiry)
                        {
                            objUser.PasswordResetExpiration = expiry;
                            UserController.UpdateUser(objUser.PortalID, objUser);
                        }

                        var portalSettings = PortalUtils.GetCurrentPortalSettings();

                        if (sendEmail) Mail.SendMail(objUser, MessageType.PasswordReminder, portalSettings);

                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return false;
        }
        public static bool ChangePassword(int portalId, int userId, string newPassword)
        {
            var c = ChangePasswordAction(portalId, userId, newPassword);
            if (c == 0) return true;
            return false;
        }
        /// <summary>
        /// 
        /// 0 = OK
        /// 1 = password length fail
        /// 2 = Validate minimum non-alphanumeric characters fail
        /// 3 = Validate password strength regex fail
        /// 4 = general fail
        /// 
        /// </summary>
        /// <param name="portalId"></param>
        /// <param name="userId"></param>
        /// <param name="newPassword"></param>
        /// <returns></returns>
        public static int ChangePasswordAction(int portalId, int userId, string newPassword)
        {
            try
            {
                var objUser = UserController.GetUserById(portalId, userId);
                if (objUser == null)
                {
                    LogUtils.LogSystem("ChangePasswordAction: user not found, userId=" + userId);
                    return 4;
                }

                // Validate minimum length from ASP.NET Membership provider
                if (newPassword.Length < Membership.MinRequiredPasswordLength)
                    return 1;

                // Validate minimum non-alphanumeric characters
                int nonAlphaCount = newPassword.Count(c => !char.IsLetterOrDigit(c));
                if (nonAlphaCount < Membership.MinRequiredNonAlphanumericCharacters)
                    return 2;

                // Validate password strength regex (if configured)
                if (!string.IsNullOrEmpty(Membership.PasswordStrengthRegularExpression))
                {
                    if (!Regex.IsMatch(newPassword, Membership.PasswordStrengthRegularExpression))
                        return 3;
                }

                // ── DIAGNOSTIC: dump membership state ──────────────────────────
                var membershipUser = System.Web.Security.Membership.GetUser(objUser.Username);
                if (membershipUser == null)
                {
                    LogUtils.LogSystem("ChangePasswordAction: MembershipUser not found - " + objUser.Username);
                    return 4;
                }
                LogUtils.LogSystem(string.Format(
                    "ChangePasswordAction: user={0}, IsApproved={1}, IsLockedOut={2}, LastPasswordChanged={3}, MinPwdAge(days) not directly exposed",
                    objUser.Username,
                    membershipUser.IsApproved,
                    membershipUser.IsLockedOut,
                    membershipUser.LastPasswordChangedDate));

                // ── STEP 1: Reset to a DNN temp password ───────────────────────
                string tempPassword;
                try
                {
                    tempPassword = membershipUser.ResetPassword();
                    LogUtils.LogSystem("ChangePasswordAction: ResetPassword() succeeded for " + objUser.Username);
                }
                catch (Exception exReset)
                {
                    LogUtils.LogSystem("ChangePasswordAction: ResetPassword() FAILED - " + exReset.Message);
                    return 4;
                }

                // ── STEP 2: Change from temp → new ─────────────────────────────
                bool changed;
                try
                {
                    changed = membershipUser.ChangePassword(tempPassword, newPassword);
                    LogUtils.LogSystem("ChangePasswordAction: ChangePassword() result=" + changed + " for " + objUser.Username);
                }
                catch (Exception exChange)
                {
                    // SqlMembershipProvider throws here for min-age violations
                    LogUtils.LogSystem("ChangePasswordAction: ChangePassword() THREW - " + exChange.Message);
                    return 4;
                }

                if (!changed)
                {
                    LogUtils.LogSystem("ChangePasswordAction: ChangePassword() returned false (password history / min-age policy?) for " + objUser.Username);
                    return 4;
                }
                // ───────────────────────────────────────────────────────────────

                // Clear DNN's user cache
                DataCache.ClearUserCache(portalId, objUser.Username);

                // Expire auth cookie if this is the current user
                var currentAuthCookie = HttpContext.Current?.Request.Cookies[FormsAuthentication.FormsCookieName];
                if (currentAuthCookie != null)
                {
                    AuthCookieController.Instance.DeleteByValue(currentAuthCookie.Value);
                    var expiredCookie = new HttpCookie(FormsAuthentication.FormsCookieName)
                    {
                        Expires = DateTime.Now.AddDays(-1),
                        Path = FormsAuthentication.FormsCookiePath,
                        Secure = FormsAuthentication.RequireSSL,
                    };
                    HttpContext.Current.Response.Cookies.Set(expiredCookie);
                }
                return 0;
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return 4;
        }


        public static bool DoLogin(SessionParams sessionParams, string username, string password, bool rememberme)
        {
            return UserLogin(PortalUtils.GetCurrentPortalId(), sessionParams.UserHostAddress, username, password, rememberme);
        }

        [Obsolete("Deprecated: relies on ambient PortalSettings.Current.PortalId which is unreliable in AJAX/API pipelines. Use 'bool UserLogin(int portalId, string userHostAddress, string username, string password, bool rememberme)' instead.")]
        public static bool UserLogin(string userHostAddress, string username, string password, bool rememberme)
        {
            return UserLogin(PortalUtils.GetCurrentPortalId(), userHostAddress, username, password, rememberme);
        }

        /// <summary>
        /// Validates and logs in a user, using an explicit portalId rather than ambient PortalSettings.Current.
        /// This ensures the correct portal-level lockout/security settings (MaxInvalidPasswordAttempts, etc.)
        /// are enforced, which is critical in AJAX/API request pipelines where PortalSettings.Current
        /// may not be reliably populated.
        /// </summary>
        public static bool UserLogin(int portalId, string userHostAddress, string username, string password, bool rememberme)
        {
            UserLoginStatus loginStatus = new UserLoginStatus();
            var portalName = DotNetNuke.Entities.Portals.PortalController.Instance.GetPortal(portalId)?.PortalName ?? "";

            UserInfo objUser;
            if (GeneralUtils.IsEmail(username))
            {
                objUser = UserController.GetUserByEmail(portalId, username);
            }
            else
            {
                objUser = UserController.GetUserByName(portalId, username);
            }

            if (objUser == null)
            {
                LogUtils.LogSystem("UserUtils.UserLogin: no user found for '" + username + "' on portal " + portalId + ".");
                return false;
            }

            var userValid = UserController.ValidateUser(objUser, portalId, false);
            if (userValid == UserValidStatus.VALID)
            {
                UserController.UserLogin(portalId, objUser.Username, password, "", portalName, userHostAddress, ref loginStatus, rememberme);
                if (loginStatus == UserLoginStatus.LOGIN_SUCCESS || loginStatus == UserLoginStatus.LOGIN_SUPERUSER)
                {
                    return true;
                }
                else
                {
                    LogUtils.LogSystem("UserUtils.UserLogin: login failed for '" + username + "' on portal " + portalId + " with status: " + loginStatus.ToString());
                }
            }
            else
            {
                LogUtils.LogSystem("UserUtils.UserLogin: ValidateUser rejected '" + username + "' on portal " + portalId + " with status: " + userValid.ToString());
            }
            return false;
        }

        /// <summary>
        /// Logs a user in WITHOUT password verification. Used for trust-based flows
        /// (e.g. SSO token consumption, auto-login) where identity has already been
        /// established by another mechanism (signed token, etc).
        /// </summary>
        public static void UserLoginNoPassword(int portalId, string portalName, string userHostAddress, string username, bool rememberme)
        {
            UserInfo objUser;
            if (GeneralUtils.IsEmail(username))
            {
                objUser = UserController.GetUserByEmail(portalId, username);
            }
            else
            {
                objUser = UserController.GetUserByName(portalId, username);
            }
            if (objUser != null)
            {
                var userValid = UserController.ValidateUser(objUser, portalId, false);
                if (userValid == UserValidStatus.VALID)
                {
                    UserController.UserLogin(portalId, objUser, portalName, userHostAddress, rememberme);
                }
            }
        }


        /// <summary>
        /// Do login using gereric login form data. xpath must use...
        /// 
        /// var username = postInfo.GetXmlProperty("genxml/text/username");
        /// var password = postInfo.GetXmlProperty("genxml/hidden/password");
        /// var rememberme = postInfo.GetXmlPropertyBool("genxml/checkbox/rememberme");
        /// 
        /// </summary>
        /// <param name="postInfo"></param>
        /// <param name="paramInfo"></param>
        /// <returns></returns>
        public static bool DoLogin(SimplisityInfo postInfo, SimplisityInfo paramInfo)
        {
            var username = postInfo.GetXmlProperty("genxml/text/username");
            var password = postInfo.GetXmlProperty("genxml/hidden/password");
            var rememberme = postInfo.GetXmlPropertyBool("genxml/checkbox/rememberme");
            var sessionParams = new SessionParams(paramInfo);

            return DoLogin(sessionParams, username, password, rememberme);
        }
        [Obsolete("Deprecated, please use 'bool DoLogin(SessionParams sessionParams, string username, string password, bool rememberme = false )' instead.")]
        public static string DoLogin(string systemKey, SimplisityInfo sInfo, string userHostAddress)
        {
            var paramInfo = new SimplisityInfo();
            paramInfo.SetXmlProperty("genxml/userhostaddress", userHostAddress);

            var rtnInfo = new SimplisityInfo();
            if (DoLogin(sInfo, paramInfo))
                rtnInfo.SetXmlProperty("genxml/loginstatus", "ok");
            else
                rtnInfo.SetXmlProperty("genxml/loginstatus", "fail");

            var strOut = LoginForm(systemKey, rtnInfo, "login", -1);

            return strOut;
        }
        public static string LoginForm(string systemkey, SimplisityInfo sInfo, string interfacekey, int userid)
        {
            if (userid > 0)
            {
                sInfo.SetXmlProperty("genxml/securityaccess", "You do not have security access");
            }
            var _appSystemTheme = new AppThemeSystemLimpet(PortalUtils.GetCurrentPortalId(), systemkey);
            var razorTempl = _appSystemTheme.GetTemplate("LoginForm.cshtml");
            if (razorTempl == "")
            {
                // get default login form
                var apiAppTheme = new AppThemeRocketApiLimpet();
                razorTempl = apiAppTheme.GetTemplate("LoginForm.cshtml");
            }
            sInfo.SetXmlProperty("genxml/interfacekey", interfacekey); // make sure the login form has the correct interface command.
            return RenderRazorUtils.RazorDetail(razorTempl, sInfo);
        }

        public static string RegisterForm(SimplisityInfo systemInfo, SimplisityInfo sInfo, string interfacekey, int userid)
        {
            //if (systemInfo != null)
            //{
            //    // clear cookie for cmd.  This could cause a fail login loop.
            //    // A module MUST always have a tabid and a valid users.  Invalid cookies without tabid could cause a loop.
            //    DNNrocketUtils.DeleteCookieValue("s-cmd-menu-" + systemInfo.GUIDKey);
            //    DNNrocketUtils.DeleteCookieValue("s-fields-menu-" + systemInfo.GUIDKey);
            //}

            if (userid > 0)
            {
                sInfo.SetXmlProperty("genxml/securityaccess", "You do not have security access");
            }
            var razorTempl = RenderRazorUtils.GetRazorTemplateData("RegisterForm.cshtml", "/DesktopModules/DNNrocket/API", "config-w3", DNNrocketUtils.GetCurrentCulture(), "1.0", true);
            sInfo.SetXmlProperty("genxml/interfacekey", interfacekey); // make sure the login form has the correct interface command.
            return RenderRazorUtils.RazorDetail(razorTempl, sInfo);
        }

        public static string RegisterUser(SimplisityInfo sInfo, string currentCulture = "")
        {
            var portalId = PortalUtils.GetPortalId();
            var portal = PortalController.Instance.GetPortal(portalId);
            if (portal == null ||
                (portal.UserRegistration != (int)Globals.PortalRegistrationType.PrivateRegistration &&
                 portal.UserRegistration != (int)Globals.PortalRegistrationType.PublicRegistration &&
                 portal.UserRegistration != (int)Globals.PortalRegistrationType.VerifiedRegistration))
            {
                LogUtils.LogSystem("RegisterUser rejected: registration is disabled or invalid for portal " + portalId);
                return GetUserCreateStatus(UserCreateStatus.UserRejected);
            }

            if (currentCulture == "") currentCulture = "en-US";

            CultureInfo.DefaultThreadCurrentCulture = new CultureInfo(currentCulture);

            var username = sInfo.GetXmlProperty("genxml/text/username");
            var useremail = sInfo.GetXmlProperty("genxml/text/email");
            var password = sInfo.GetXmlProperty("genxml/hidden/password");
            var confirmpassword = sInfo.GetXmlProperty("genxml/hidden/confirmpassword");
            var approved = portal.UserRegistration == (int)Globals.PortalRegistrationType.PublicRegistration;
            var randompassword = sInfo.GetXmlPropertyBool("genxml/checkbox/randompassword");
            if (randompassword)
            {
                password = GeneralUtils.GetUniqueString(1);
                confirmpassword = password;
            }
            var displayname = sInfo.GetXmlProperty("genxml/text/displayname");


            UserInfo objUser;
            objUser = new UserInfo
            {
                PortalID = portalId,
                UserID = Null.NullInteger,
                Username = username,
                Email = useremail,
                FirstName = username, // accessing this and others requires Profile property access
                LastName = string.Empty,
                DisplayName = displayname
            };
            objUser.Membership.Password = password;
            objUser.Membership.PasswordConfirm = confirmpassword;
            objUser.Membership.Approved = approved;
            objUser.Profile.PreferredLocale = currentCulture;
            var registerstatus = UserController.CreateUser(ref objUser, true);

            return GetUserCreateStatus(registerstatus);
        }
        public static string RegisterUser(string displayname, string username, string useremail, string password, string confirmpassword, string currentCulture, bool approved)
        {

            var culture = new CultureInfo(currentCulture);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            var portalSettings = PortalUtils.GetPortalSettings(PortalUtils.GetPortalId());

            UserInfo objUser;
            objUser = new UserInfo
            {
                PortalID = PortalUtils.GetPortalId(),
                UserID = Null.NullInteger,
                Username = username,
                Email = useremail,
                FirstName = username, // accessing this and others requires Profile property access
                LastName = string.Empty,
                DisplayName = displayname
            };
            objUser.Membership.Password = password;
            objUser.Membership.PasswordConfirm = confirmpassword;
            objUser.Membership.Approved = approved;
            objUser.Profile.PreferredLocale = currentCulture;
            if (portalSettings != null) objUser.Profile.PreferredTimeZone = portalSettings.TimeZone;
            objUser.Profile.FirstName = displayname;
            objUser.Profile.LastName = string.Empty;

            var registerstatus = UserController.CreateUser(ref objUser);

            return GetUserCreateStatus(registerstatus);
        }

        private static string GetUserCreateStatus(UserCreateStatus userRegistrationStatus)
        {
            switch (userRegistrationStatus)
            {
                case UserCreateStatus.DuplicateEmail:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.UserEmailExists");
                case UserCreateStatus.InvalidAnswer:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.InvalidAnswer");
                case UserCreateStatus.InvalidEmail:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.InvalidEmail");
                case UserCreateStatus.InvalidPassword:
                    string strInvalidPassword = DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.InvalidPassword");
                    strInvalidPassword = strInvalidPassword.Replace("[PasswordLength]", MembershipProviderConfig.MinPasswordLength.ToString());
                    strInvalidPassword = strInvalidPassword.Replace("[NoneAlphabet]", MembershipProviderConfig.MinNonAlphanumericCharacters.ToString());
                    return strInvalidPassword;
                case UserCreateStatus.PasswordMismatch:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.PasswordMismatch");
                case UserCreateStatus.InvalidQuestion:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.InvalidQuestion");
                case UserCreateStatus.InvalidUserName:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.InvalidUserName");
                case UserCreateStatus.InvalidDisplayName:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.InvalidDisplayName");
                case UserCreateStatus.DuplicateDisplayName:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.DuplicateDisplayName");
                case UserCreateStatus.UserRejected:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.UserRejected");
                case UserCreateStatus.DuplicateUserName:
                case UserCreateStatus.UserAlreadyRegistered:
                case UserCreateStatus.UsernameAlreadyExists:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.UserNameExists");
                case UserCreateStatus.BannedPasswordUsed:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.BannedPasswordUsed");
                case UserCreateStatus.ProviderError:
                case UserCreateStatus.DuplicateProviderUserKey:
                case UserCreateStatus.InvalidProviderUserKey:
                    return DNNrocketUtils.GetResourceString("/App_GlobalResources", "SharedResources.RegError");
                case UserCreateStatus.Success:
                    return "";
                default:
                    throw new ArgumentException("Unknown UserCreateStatus value encountered", "userRegistrationStatus");
            }
        }

        public static string CreateUser(int portalId, string username, string email, string roleName = "")
        {
            //if (portalId >= 0 && username != "" && GeneralUtils.IsEmail(email))
            if (portalId >= 0 && username != "")
            {
                UserInfo objUser = null;

                var ps = new PortalSettings(portalId);

                var userInfo = new UserInfo();
                userInfo.PortalID = portalId;
                userInfo.Username = username;
                userInfo.DisplayName = username;
                userInfo.Membership.Approved = true;
                userInfo.Membership.Password = UserController.GeneratePassword();
                userInfo.FirstName = username;
                userInfo.LastName = username;
                userInfo.Email = email;

                userInfo.Profile.PreferredLocale = DNNrocketUtils.GetCurrentCulture();
                userInfo.Profile.PreferredTimeZone = ps.TimeZone;
                userInfo.Profile.FirstName = userInfo.FirstName;
                userInfo.Profile.LastName = userInfo.LastName;

                var status = UserController.CreateUser(ref userInfo);

                if (status == UserCreateStatus.Success)
                {
                    // userInfo is updated by ref - use it directly, NEVER call GetUserByName here
                    // GetUserByName hits the cache and can return the old deleted UserID
                    objUser = userInfo;
                    try { UserController.AddUserPortal(portalId, objUser.UserID); } catch { /* already mapped */ }
                }
                else if (status == UserCreateStatus.DuplicateUserName
                    || status == UserCreateStatus.UserAlreadyRegistered
                    || status == UserCreateStatus.UsernameAlreadyExists)
                {
                    DataCache.ClearPortalCache(portalId, true);
                    objUser = UserController.GetUserByName(username);
                    if (objUser != null && objUser.UserID > 0)
                    {
                        try { UserController.AddUserPortal(portalId, objUser.UserID); } catch { /* already mapped */ }
                        status = UserCreateStatus.Success;
                    }
                    else
                    {
                        status = UserCreateStatus.UnexpectedError;
                    }
                }
                else if (status == UserCreateStatus.DuplicateEmail)
                {
                    DataCache.ClearPortalCache(portalId, true);
                    objUser = UserController.GetUserByEmail(portalId, email);
                    if (objUser != null && objUser.UserID > 0)
                    {
                        try { UserController.AddUserPortal(portalId, objUser.UserID); } catch { /* already mapped */ }
                        status = UserCreateStatus.Success;
                    }
                }

                if (status == UserCreateStatus.Success && objUser != null)
                {
                    if (objUser.IsDeleted) UserController.RestoreUser(ref objUser);
                    if (objUser.Membership.LockedOut) UserController.UnLockUser(objUser);
                }
                if (objUser != null)
                {
                    var l = RoleController.Instance.GetRoles(portalId);
                    foreach (RoleInfo r in l)
                    {
                        if (r.AutoAssignment || r.RoleName == roleName)
                        {
                            UserUtils.AddUserRole(portalId, objUser.UserID, r.RoleID);
                        }
                    }
                }

                return GetUserCreateStatus(status); // return status: "" for success
            }
            return ""; // Invalid Data - return success flag.
                       // We should read user after return, using the "portalid,email" to see if valid and get the userid. 
        }
        public static UserData GetUserDataByUsername(int portalId, string username)
        {
            var userId = GetUserIdByUserName(portalId, username);
            return GetUserData(portalId, userId);
        }
        public static UserData GetUserDataByEmail(int portalId, string email)
        {
            var userId = UserUtils.GetUserIdByEmail(portalId, email);
            return GetUserData(portalId, userId);
        }
        public static UserData GetUserData(int portalId, int userId)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            var userData = new UserData();

            userData.PortalId = portalId;
            userData.UserId = userId;

            userData.Username = "";
            userData.Email = "";
            userData.FirstName = "";
            userData.LastName = "";

            userData.CreatedOnDate = DateTime.MinValue;
            userData.LastLoginDate = DateTime.MinValue;
            userData.LastPasswordChangeDate = DateTime.MinValue;
            userData.IsLockedOut = false;
            userData.Approved = false;
            userData.IsDeleted = false;
            userData.DisplayName = "";
            userData.Exists = false;

            if (userInfo != null)
            {
                userData.Username = userInfo.Username;
                userData.Email = userInfo.Email;
                userData.FirstName = userInfo.FirstName;
                userData.LastName = userInfo.LastName;

                userData.CreatedOnDate = userInfo.CreatedOnDate;
                userData.LastLoginDate = userInfo.Membership.LastLoginDate;
                userData.LastPasswordChangeDate = userInfo.Membership.LastPasswordChangeDate;
                userData.IsLockedOut = userInfo.Membership.LockedOut;
                userData.Approved = userInfo.Membership.Approved;
                userData.IsDeleted = userInfo.IsDeleted;
                userData.DisplayName = userInfo.DisplayName;
                userData.Exists = true;
            }

            return userData;
        }
        public static bool IsAuthorised()
        {
            if (PortalSettings.Current == null) return false;
            return IsAuthorised(PortalSettings.Current.PortalId, UserController.Instance.GetCurrentUserInfo().UserID);
        }
        public static bool IsAuthorised(int portalId, int userId)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            if (userInfo != null) return userInfo.Membership.Approved;
            return false;
        }
        public static void UnAuthoriseUser(int portalId, int userId)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            if (userInfo != null)
            {
                userInfo.Membership.Approved = false;
                UserController.UpdateUser(portalId, userInfo);
            }
        }
        public static void AuthoriseUser(int portalId, int userId)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            if (userInfo != null)
            {
                userInfo.Membership.Approved = true;
                UserController.UpdateUser(portalId, userInfo);
            }
        }
        /// <summary>
        /// Updates the user's email address and, if the portal is configured to use email as
        /// username, also updates the username to match the new email.
        /// </summary>
        /// <param name="portalId">The portal ID the user belongs to.</param>
        /// <param name="userId">The ID of the user to update.</param>
        /// <param name="newEmail">The new email address.</param>
        /// <exception cref="ArgumentException">Thrown when the user cannot be found.</exception>
        public static UserData UpdateEmail(int portalId, int userId, string newEmail)
        {
            var portalSettings = new PortalSettings(portalId);

            var user = UserController.Instance.GetUserById(portalId, userId);
            if (user == null)
            {
                throw new ArgumentException($"User with ID {userId} was not found in portal {portalId}.");
            }

            // Update the email on the user object.
            user.Email = newEmail;

            // Persist all user details (including the new email) to the database.
            UserController.UpdateUser(portalId, user);

            // If the portal requires email and username to be the same, sync the username.
            if (portalSettings.Registration.UseEmailAsUserName && !user.Username.Equals(newEmail, StringComparison.OrdinalIgnoreCase))
            {
                UserController.ChangeUsername(user.UserID, newEmail);
            }
            return GetUserData(portalId, userId);
        }

        /// <summary>
        /// Updates the user's display name.
        /// </summary>
        /// <param name="portalId">The portal ID the user belongs to.</param>
        /// <param name="userId">The ID of the user to update.</param>
        /// <param name="displayName">The new display name.</param>
        /// <exception cref="ArgumentException">Thrown when the user cannot be found.</exception>
        public static UserData UpdateDisplayName(int portalId, int userId, string displayName)
        {
            var user = UserController.Instance.GetUserById(portalId, userId);
            if (user == null)
            {
                throw new ArgumentException($"User with ID {userId} was not found in portal {portalId}.");
            }

            user.DisplayName = displayName;
            UserController.UpdateUser(portalId, user);

            return GetUserData(portalId, userId);
        }

        #region "Obsolete"

        [Obsolete("Use UserUtils.GetUserData(portalId, userId) instead")]
        public static string GetUserEmail(int userId)
        {
            return GetUserEmail(PortalSettings.Current.PortalId, userId);
        }
        [Obsolete("Use UserUtils.GetUserData(portalId, userId) instead")]
        public static string GetUserEmail(int portalId, int userId)
        {
            if (userId <= 0) return "";
            var userInfo = UserController.GetUserById(portalId, userId);
            return userInfo.Email;
        }
        [Obsolete("Use UserUtils.GetUserData(portalId, userId) instead")]
        public static string GetUsername(int userId)
        {
            return GetUsername(PortalSettings.Current.PortalId, userId);
        }
        [Obsolete("Use UserUtils.GetUserData(portalId, userId) instead")]
        public static string GetUsername(int portalId, int userId)
        {
            if (userId <= 0) return "";
            var userInfo = UserController.GetUserById(portalId, userId);
            return userInfo.Username;
        }
        #endregion

        /// <summary>
        /// Returns the key/value pairs of a DNN profile list field (e.g. a dropdown such as "Location").
        /// The list entries are looked up from the DNN Lists table using the profile property's list name.
        /// </summary>
        /// <param name="portalId">The portal ID.</param>
        /// <param name="fieldName">The profile property name (e.g. "Location").</param>
        /// <returns>A dictionary where the key is the list entry Value and the value is the display Text.</returns>
        public static Dictionary<string, string> GetUserProfileListField(int portalId, string fieldName)
        {
            var result = new Dictionary<string, string>();
            try
            {
                // In DNN, dropdown profile properties store their options as a named list
                // in the Lists table. The list name matches the profile property's DataType
                // list name, which by convention is the same as the property name.
                // First try to resolve the list name from the ProfilePropertyDefinition.
                var listName = fieldName;
                var propertyDefinition = ProfileController.GetPropertyDefinitionByName(portalId, fieldName);
                if (propertyDefinition != null)
                {
                    // DataType is an EntryID in the "DataType" list; the associated list name
                    // for the dropdown entries is stored as the list source / property name.
                    // For a custom list the list name in Lists table equals the property name.
                    var listController = new ListController();
                    var dataTypeEntry = listController.GetListEntryInfo("DataType", propertyDefinition.DataType);
                    if (dataTypeEntry != null && !string.IsNullOrEmpty(dataTypeEntry.Value) && dataTypeEntry.Value != "List") return result;
                }

                var listEntries = new ListController().GetListEntryInfoItems(listName, string.Empty, portalId);
                if (listEntries != null)
                {
                    foreach (ListEntryInfo entry in listEntries)
                    {
                        if (!result.ContainsKey(entry.Value))
                            result.Add(entry.Value, entry.Text);
                    }
                }
            }
            catch (Exception ex)
            {
                // Return empty dictionary on error
                var ms = ex.ToString();
            }
            return result;
        }
        public static Dictionary<string, string> GetUserProfileProperties(int portalId, int userId)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            return GetUserProfileProperties(userInfo);
        }
        public static Dictionary<string, string> GetUserProfileProperties(string userId)
        {
            if (!GeneralUtils.IsNumeric(userId)) return null;
            var userInfo = UserController.GetUserById(PortalSettings.Current.PortalId, Convert.ToInt32(userId));
            return GetUserProfileProperties(userInfo);
        }

        private static Dictionary<string, string> GetUserProfileProperties(UserInfo userInfo)
        {
            var prop = new Dictionary<string, string>();
            if (userInfo == null) return prop;

            // Use the DNN Profile API to load properties rather than querying
            // ProfilePropertyDefinition/UserProfile directly with a guessed PortalID.
            // DNNProfileProvider.GetUserProfile internally resolves the correct scope
            // (e.g. Globals.glbSuperUserAppName for SuperUser accounts), so re-implementing
            // that logic in raw SQL risks reading the wrong PortalID scope.
            ProfileController.GetUserProfile(ref userInfo);

            foreach (ProfilePropertyDefinition propDef in userInfo.Profile.ProfileProperties)
            {
                if (!string.IsNullOrEmpty(propDef.PropertyName) && !prop.ContainsKey(propDef.PropertyName))
                    prop[propDef.PropertyName] = propDef.PropertyValue ?? "";
            }

            if (!prop.ContainsKey("Email")) prop["Email"] = userInfo.Email;
            if (!prop.ContainsKey("Username")) prop["Username"] = userInfo.Username;
            if (!prop.ContainsKey("DisplayName")) prop["DisplayName"] = userInfo.DisplayName;

            return prop;
        }
        private static void SetUserProfileProperties(UserInfo userInfo, Dictionary<string, string> properties)
        {
            if (userInfo == null) return;

            // Load the user's existing profile properties from DB
            ProfileController.GetUserProfile(ref userInfo);

            foreach (var p in properties)
            {
                var propDef = userInfo.Profile.GetProperty(p.Key);

                if (propDef == null)
                {
                    // Property has never been set for this user - it won't be in the loaded collection.
                    // Get the portal-level definition (which has the correct PropertyDefinitionID)
                    // and add it to the user's profile so UpdateUserProfile can persist it.
                    propDef = ProfileController.GetPropertyDefinitionByName(userInfo.PortalID, p.Key);
                    if (propDef != null)
                    {
                        userInfo.Profile.ProfileProperties.Add(propDef);
                    }
                }

                // Use SetProfileProperty (not a direct PropertyValue assignment) because it is the
                // only path that flips UserProfile.IsDirty, which UserController.UpdateUser relies
                // on internally to decide whether to persist the profile at all.
                userInfo.Profile.SetProfileProperty(p.Key, p.Value);
            }

            if (properties.ContainsKey("DisplayName"))
            {
                userInfo.UpdateDisplayName(properties["DisplayName"]);
            }

            // ProfileController.UpdateUserProfile is the API that actually writes to the
            // UserProfile table (gated by user.Profile.IsDirty, which SetProfileProperty sets).
            // UserController.UpdateUser only persists core Users-table fields (e.g. DisplayName) -
            // it does not reliably persist Profile property changes - so both calls are required.
            ProfileController.UpdateUserProfile(userInfo);
            UserController.UpdateUser(userInfo.PortalID, userInfo);
        }
        public static void SetUserProfileProperties(String userId, Dictionary<string, string> properties)
        {
            if (GeneralUtils.IsNumeric(userId))
            {
                var userInfo = UserController.GetUserById(PortalSettings.Current.PortalId, Convert.ToInt32(userId));
                SetUserProfileProperties(userInfo, properties);
            }
        }
        public static void SetUserProfileProperties(int portalId, int userId, Dictionary<string, string> properties)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            SetUserProfileProperties(userInfo, properties);
        }
        public static int GetUserIdByUserName(int portalId, string username)
        {
            try
            {
                if (username == "") return -1;
                var objUser = UserController.GetUserByName(portalId, username);
                if (objUser != null) return objUser.UserID;
                return -1;
            }
            catch (Exception ex)
            {
                var ms = ex.ToString();
                return 0; // use zero;
            }
        }
        /// <summary>
        /// Return list of users in XML SimplisityRecord.  XML Format "user/email user/username user/userid user/displayname"
        /// </summary>
        /// <param name="portalId"></param>
        /// <param name="inRole"></param>
        /// <returns></returns>
        public static List<SimplisityRecord> GetUsers(int portalId, string inRole = "")
        {
            var rtnList = new List<SimplisityRecord>();
            var l = UserController.GetUsers(portalId);
            foreach (UserInfo u in l)
            {
                if (inRole == "" || u.IsInRole(inRole))
                {
                    rtnList.Add(PopulateUserData(u));
                }
            }
            return rtnList;
        }
        public static List<SimplisityRecord> GetUsers(int portalId, int pageNumber, int pageSize, ref int totalRecord, bool includeDeleted = false, bool superUsersOnly = false)
        {
            if (pageNumber > 0) pageNumber = pageNumber - 1; //zero based paging... weird.
            var rtnList = new List<SimplisityRecord>();
            var l = UserController.GetUsers(portalId, pageNumber, pageSize, ref totalRecord, includeDeleted, superUsersOnly);
            foreach (UserInfo u in l)
            {
                rtnList.Add(PopulateUserData(u));
            }
            return rtnList;
        }
        public static List<SimplisityRecord> GetUsers(int portalId, string searchtext, int returnLimit = 100)
        {
            var objCtrl = new DNNrocketController();
            var safeSearchtext = searchtext.Replace("'", "''");
            var sqlcmd = "select top " + returnLimit + " userid from {databaseOwner}[{objectQualifier}users] where (username like '%" + safeSearchtext + "%' or FirstName like '%" + safeSearchtext + "%' or LastName like '%" + safeSearchtext + "%' or DisplayName like '%" + safeSearchtext + "%' or Email like '%" + safeSearchtext + "%') and IsDeleted = 0 and IsSuperUser = 0 for xml raw ";
            var xmlList = objCtrl.ExecSqlXmlList(sqlcmd);
            var rtnList = new List<SimplisityRecord>();
            foreach (SimplisityRecord uRec in xmlList)
            {
                var userId = uRec.GetXmlPropertyInt("row/@userid");
                if (userId > 0)
                {
                    var userInfo = UserController.GetUserById(portalId, userId);
                    if (userInfo != null) rtnList.Add(PopulateUserData(userInfo));
                }
            }
            return rtnList;
        }
        public static List<UserData> GetUsersUserData(int portalId, string searchtext, int returnLimit = 100)
        {
            var objCtrl = new DNNrocketController();
            var safeSearchtext = searchtext.Replace("'", "''");
            var sqlcmd = "select top " + returnLimit + " userid from {databaseOwner}[{objectQualifier}users] where (username like '%" + safeSearchtext + "%' or FirstName like '%" + safeSearchtext + "%' or LastName like '%" + safeSearchtext + "%' or DisplayName like '%" + safeSearchtext + "%' or Email like '%" + safeSearchtext + "%') and IsDeleted = 0 and IsSuperUser = 0 for xml raw ";
            var xmlList = objCtrl.ExecSqlXmlList(sqlcmd);
            var rtnList = new List<UserData>();
            foreach (SimplisityInfo uInfo in xmlList)
            {
                var userId = uInfo.GetXmlPropertyInt("row/@userid");
                if (userId > 0)
                {
                    var u = GetUserData(portalId, userId);
                    rtnList.Add(u);
                }
            }
            return rtnList;
        }
        public static List<SimplisityRecord> GetSuperUsers()
        {
            return GetUsers(-1, "SuperUser");
        }

        private static SimplisityRecord PopulateUserData(UserInfo u)
        {
            var sRec = new SimplisityRecord();
            sRec.SetXmlProperty("user/username", u.Username);
            sRec.SetXmlProperty("user/email", u.Email);
            sRec.SetXmlPropertyInt("user/userid", u.UserID.ToString());
            sRec.SetXmlProperty("user/displayname", u.DisplayName);
            return sRec;
        }

        public static int GetUserIdByEmail(int portalId, string email)
        {
            try
            {
                if (email == "") return -1;
                var objUser = UserController.GetUserByEmail(portalId, email);
                if (objUser != null) return objUser.UserID;
                return -1;
            }
            catch (Exception ex)
            {
                var ms = ex.ToString();
                return 0; // use zero;
            }
        }

        public static bool IsInRole(int portalId, int userId, string role)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            return userInfo.IsInRole(role);
        }

        public static bool IsInRole(string role)
        {
            return UserController.Instance.GetCurrentUserInfo().IsInRole(role);
        }
        public static bool IsSuperUser(int portalId, int userId)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            return userInfo.IsSuperUser;
        }
        public static bool IsSuperUser()
        {
            if (!IsAuthorised()) return false;
            return UserController.Instance.GetCurrentUserInfo().IsSuperUser;
        }

        public static Boolean IsClientOnly()
        {
            if (!IsAuthorised()) return false;
            if (UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Collaborator) && (!UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Editor) && !UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Manager) && !UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Administrators)))
            {
                return true;
            }
            return false;
        }
        public static Boolean IsManager()
        {
            if (!IsAuthorised()) return false;
            if (UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Manager) ||
                UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Administrators))
            {
                return true;
            }
            return false;
        }
        public static Boolean IsEditor()
        {
            if (!IsAuthorised()) return false;
            if (UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Collaborator) ||
                UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Editor) ||
                UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Manager) ||
                UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Administrators))
            {
                return true;
            }
            return false;
        }
        public static Boolean IsAdministrator()
        {
            if (!IsAuthorised()) return false;
            if (UserController.Instance.GetCurrentUserInfo().IsInRole(DNNrocketRoles.Administrators)) return true;
            return false;
        }
        public static bool IsAdministrator(int portalId, int userId)
        {
            var userInfo = UserController.GetUserById(portalId, userId);
            return userInfo.IsAdmin;
        }
        public static UserInfo GetValidUser(int PortalId, string username, string password)
        {
            var userLoginStatus = new UserLoginStatus();
            return UserController.ValidateUser(PortalId, username, password, "", "", "", ref userLoginStatus);
        }

        public static bool IsValidUser(int PortalId, string username)
        {
            var u = UserController.GetUserByName(PortalId, username);
            if (u != null)
            {
                return true;
            }
            return false;
        }
        public static bool IsValidUser(int PortalId, string username, string password)
        {
            var u = GetValidUser(PortalId, username, password);
            if (u != null)
            {
                return true;
            }
            return false;
        }
        public static bool IsValidUser(int portalId, int userId)
        {
            var u = UserController.GetUserById(portalId, userId);
            if (u != null)
            {
                return true;
            }
            return false;
        }

        public static SimplisityRecord GetRoleById(int portalId, int roleId)
        {
            var r = RoleController.Instance.GetRoleById(portalId, roleId);
            var rtnRec = new SimplisityRecord();
            rtnRec.ItemID = roleId;
            rtnRec.SetXmlProperty("genxml/rolename", r.RoleName);
            rtnRec.SetXmlProperty("genxml/roleid", roleId.ToString());
            return rtnRec;
        }

        public static Dictionary<int, string> GetRoles(int portalId)
        {
            var rtnDic = new Dictionary<int, string>();
            var l = RoleController.Instance.GetRoles(portalId);
            foreach (RoleInfo r in l)
            {
                rtnDic.Add(r.RoleID, r.RoleName);
            }
            return rtnDic;
        }
        public static Dictionary<int, string> GetRoles(int portalId, List<int> roleGroupIds)
        {
            var rtnDic = new Dictionary<int, string>();
            var l = RoleController.Instance.GetRoles(portalId);
            foreach (RoleInfo r in l)
            {
                if (roleGroupIds == null || roleGroupIds.Count == 0 || roleGroupIds.Contains(r.RoleGroupID))
                {
                    rtnDic.Add(r.RoleID, r.RoleName);
                }
            }
            return rtnDic;
        }
        public static Dictionary<int, string> GetRoles(int portalId, List<string> roleGroupNames)
        {
            var roleGroupIds = new List<int>();
            foreach (RoleGroupInfo rg in RoleController.GetRoleGroups(portalId))
            {
                if (roleGroupNames.Contains(rg.RoleGroupName)) roleGroupIds.Add(rg.RoleGroupID);
            }
            return GetRoles(portalId, roleGroupIds);
        }
        public static Dictionary<int, string> GetRoleGroups(int portalId)
        {
            var rtnDic = new Dictionary<int, string>();
            foreach (RoleGroupInfo rg in RoleController.GetRoleGroups(portalId))
            {
                rtnDic.Add(rg.RoleGroupID, rg.RoleGroupName);
            }
            return rtnDic;
        }
        public static SimplisityRecord GetRoleByName(int portalId, string roleName)
        {
            var rtnRec = new SimplisityRecord();
            var rtnDic = new Dictionary<int, string>();
            var l = RoleController.Instance.GetRoles(portalId);
            foreach (RoleInfo r in l)
            {
                if (r.RoleName == roleName)
                {
                    rtnRec.ItemID = r.RoleID;
                    rtnRec.SetXmlProperty("genxml/rolename", r.RoleName);
                    rtnRec.SetXmlProperty("genxml/roleid", r.RoleID.ToString());
                }
            }
            return rtnRec;
        }
        public static void AddUserRole(int portalId, int userId, int roleId)
        {
            var u = UserController.GetUserById(portalId, userId);
            if (u != null)
            {
                RoleController.Instance.AddUserRole(portalId, userId, roleId, RoleStatus.Approved, false, Null.NullDate, Null.NullDate);
            }
        }
        public static void AddUserRole(int portalId, int userId, int roleId, bool notifyUser)
        {
            var u = UserController.GetUserById(portalId, userId);
            if (u != null)
            {
                var role = RoleController.Instance.GetRoleById(portalId, roleId);
                var ps = PortalUtils.GetPortalSettings(portalId);
                if (role != null && ps != null)
                {
                    RoleController.AddUserRole(u, role, ps, RoleStatus.Approved, Null.NullDate, Null.NullDate, notifyUser, false);
                }
            }
        }
        public static void RemoveUserRole(int portalId, int userId, int roleId)
        {
            var u = UserController.GetUserById(portalId, userId);
            if (u != null)
            {
                RoleController.Instance.UpdateUserRole(portalId, userId, roleId, RoleStatus.Approved, false, true);
            }
        }
        public static void SignOut()
        {
            var ps = new PortalSecurity();
            ps.SignOut();
        }

        /// <summary>
        /// Check if a user has access to a specific module
        /// </summary>
        /// <param name="portalId">Portal ID</param>
        /// <param name="userId">User ID to check</param>
        /// <param name="moduleId">Module ID to check access for</param>
        /// <param name="permissionKey">Permission key to check ("VIEW", "EDIT", "ADMIN")</param>
        /// <returns>True if user has access, false otherwise</returns>
        public static bool HasModuleAccess(int portalId, int userId, int moduleId, string permissionKey = "VIEW")
        {
            try
            {
                // Get the module info
                var moduleInfo = ModuleController.Instance.GetModule(moduleId, Null.NullInteger, true);
                if (moduleInfo == null) return false;

                // Get the user info
                var userInfo = UserController.GetUserById(portalId, userId);
                if (userInfo == null) return false;

                // Check if user is super user (has access to everything)
                if (userInfo.IsSuperUser) return true;

                // Use DNN's module permission controller to check access
                DotNetNuke.Security.SecurityAccessLevel accessLevel = DotNetNuke.Security.SecurityAccessLevel.View;
                if (permissionKey.Equals("EDIT", StringComparison.OrdinalIgnoreCase))
                {
                    accessLevel = DotNetNuke.Security.SecurityAccessLevel.Edit;
                }
                else if (permissionKey.Equals("ADMIN", StringComparison.OrdinalIgnoreCase))
                {
                    accessLevel = DotNetNuke.Security.SecurityAccessLevel.Admin;
                }
                // You can add more mappings if needed

                return DotNetNuke.Security.Permissions.ModulePermissionController.HasModuleAccess(accessLevel, permissionKey, moduleInfo);
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
                return false;
            }
        }

        /// <summary>
        /// Updates or creates a DNN user profile property for a user in the specified portal.
        /// If the property definition doesn't exist in the portal, it will be created.
        /// </summary>
        /// <param name="userId">The user ID to update the profile for.</param>
        /// <param name="key">The profile property name/key.</param>
        /// <param name="value">The value to set for the profile property.</param>
        /// <param name="portalId">The portal ID where the user profile should be updated (defaults to 0).</param>
        /// <param name="category">The category for the profile property if it needs to be created (defaults to "Custom").</param>
        /// <param name="visibilityAllUsers">The visibility mode for the property if it needs to be created (defaults to AdminOnly). True = All Users.</param>
        /// <returns>True if the operation was successful, false otherwise.</returns>
        public static bool UpdateOrCreateUserProfileProperty(int userId, string key, string value, int portalId = 0, string category = "Custom", bool visibilityAllUsers = false)
        {
            try
            {
                var visibility = UserVisibilityMode.AdminOnly;
                if (visibilityAllUsers) visibility = UserVisibilityMode.AllUsers;

                // Validate inputs
                if (userId <= 0 || string.IsNullOrWhiteSpace(key))
                {
                    return false;
                }

                // Get the user from the specified portal
                var user = UserController.GetUserById(portalId, userId);
                if (user == null)
                {
                    return false;
                }

                // Check if the profile property definition exists in the specified portal
                var propertyDefinition = ProfileController.GetPropertyDefinitionByName(portalId, key);

                if (propertyDefinition == null)
                {
                    // Property definition doesn't exist, create it in the specified portal
                    var listController = new ListController();
                    var dataTypes = listController.GetListEntryInfoDictionary("DataType");
                    var textType = dataTypes["DataType:Text"];

                    // Get the next view order for the portal
                    var existingProperties = ProfileController.GetPropertyDefinitionsByPortal(portalId);
                    var maxViewOrder = 0;
                    foreach (ProfilePropertyDefinition prop in existingProperties)
                    {
                        if (prop.ViewOrder > maxViewOrder)
                        {
                            maxViewOrder = prop.ViewOrder;
                        }
                    }

                    // Create the new property definition in the specified portal
                    propertyDefinition = new ProfilePropertyDefinition(portalId)
                    {
                        DataType = textType?.EntryID ?? -1,
                        DefaultValue = string.Empty,
                        ModuleDefId = Null.NullInteger,
                        PropertyCategory = category,
                        PropertyName = key,
                        Required = false,
                        ViewOrder = maxViewOrder + 2,
                        Visible = true,
                        Length = 255,
                        DefaultVisibility = visibility,
                        ReadOnly = false,
                        ValidationExpression = string.Empty
                    };

                    // Add the property definition to the specified portal
                    var definitionId = ProfileController.AddPropertyDefinition(propertyDefinition);
                    if (definitionId < 0)
                    {
                        return false;
                    }
                }

                // Now update the user's profile in the specified portal with the new value
                // First, ensure the user's profile has the property loaded
                ProfileController.GetUserProfile(ref user);

                // Set the profile property value
                user.Profile.SetProfileProperty(key, value ?? string.Empty);

                // Update the user profile
                ProfileController.UpdateUserProfile(user);

                return true;
            }
            catch (Exception)
            {
                // Log the exception if you have logging available
                // Logger.Error("Error updating user profile property", ex);
                return false;
            }
        }

        /// <summary>
        /// Unlocks a user account that has been locked out by DNN's membership provider
        /// (e.g. after too many failed login attempts). Also clears any pending
        /// "update password" requirement so the user can log in normally again.
        /// </summary>
        /// <param name="portalId"></param>
        /// <param name="userId"></param>
        /// <returns>true if the user was found and unlocked</returns>
        public static bool UnlockUser(int portalId, int userId)
        {
            try
            {
                var userInfo = UserController.Instance.GetUserById(portalId, userId);
                if (userInfo != null)
                {
                    if (userInfo.Membership.LockedOut)
                    {
                        UserController.UnLockUser(userInfo);
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return false;
        }
        /// <summary>
        /// Unlocks a user account by username or email.
        /// </summary>
        public static bool UnlockUser(int portalId, string usernameOrEmail)
        {
            try
            {
                UserInfo objUser;
                if (GeneralUtils.IsEmail(usernameOrEmail))
                {
                    objUser = UserController.GetUserByEmail(portalId, usernameOrEmail);
                }
                else
                {
                    objUser = UserController.GetUserByName(portalId, usernameOrEmail);
                }
                if (objUser != null)
                {
                    if (objUser.Membership.LockedOut)
                    {
                        UserController.UnLockUser(objUser);
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                LogUtils.LogException(ex);
            }
            return false;
        }

    }
}
