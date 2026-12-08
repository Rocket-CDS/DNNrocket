<style>
	details.clean-accordion {
		background-color: #fff; /* Changed to white */
		border: 1px solid #ddd;
		border-radius: 5px;
		margin-bottom: 0.5em;
		overflow: hidden;
	}
	details.clean-accordion summary {
		font-weight: 600;
		padding: 0.6em 1em; /* Reduced padding */
		cursor: pointer;
		background-color: #f5f5f5;
		border-bottom: 1px solid #ddd;
		transition: background-color 0.2s;
		list-style: none;
		display: block;
	}
	details.clean-accordion summary::-webkit-details-marker {
		display: none;
	}
	details.clean-accordion[open] > summary {
		background-color: #e9e9e9;
	}
	details.clean-accordion summary:hover {
		background-color: #e1e1e1;
	}
	details.clean-accordion .token-details {
		padding: 0.8em 1em 1em 2em; /* Reduced padding, kept indent */
		font-size: 0.9em;
	}
	details.clean-accordion .token-details p {
		margin-top: 0;
	}
	details.clean-accordion .token-details pre {
		white-space: pre-wrap;
	}
</style>
<details class="clean-accordion">
	<summary>AddRoleToModule</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Grants &#39;EDIT&#39; and &#39;DEPLOY&#39; permissions for a specific role to a module.</p>
		<strong>Signature</strong>
		<pre><code>public static void AddRoleToModule(int portalId, int moduleid, int roleid)</code></pre>
		<strong>Example</strong>
		<pre><code>AddRoleToModule(portalId, moduleid, roleid)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>AppendFileModifiedDate</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Appends a version number based on the file&#39;s last modified date to a relative path. Useful for cache-busting CSS and JS files.</p>
		<strong>Signature</strong>
		<pre><code>public static string AppendFileModifiedDate(string relPath, string paramname = &quot;v&quot;, bool useCache = true)</code></pre>
		<strong>Example</strong>
		<pre><code>AppendFileModifiedDate(relPath, paramname, useCache)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>BackUpNewFileName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Generates a new backup file name, based on the date and time.  (May not be unique) Generates a new backup file name in a structured backup directory, based on the current date and time.</p>
		<strong>Signature</strong>
		<pre><code>public static string BackUpNewFileName(string backupRootFolder, string moduleName, string fileAppendix = &quot;BackUp.xml&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>BackUpNewFileName(backupRootFolder, moduleName, fileAppendix)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ClearAllCache</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Clears the entire DNN cache.</p>
		<strong>Signature</strong>
		<pre><code>public static void ClearAllCache()</code></pre>
		<strong>Example</strong>
		<pre><code>ClearAllCache()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ClearOldTempStorage</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Deletes all expired items from the temporary storage table.</p>
		<strong>Signature</strong>
		<pre><code>public static void ClearOldTempStorage()</code></pre>
		<strong>Example</strong>
		<pre><code>ClearOldTempStorage()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ClearPortalCache</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Clears the cache for a specific portal.</p>
		<strong>Signature</strong>
		<pre><code>public static void ClearPortalCache()</code></pre>
		<strong>Example</strong>
		<pre><code>ClearPortalCache()</code></pre>
		<strong>Signature</strong>
		<pre><code>public static void ClearPortalCache(int portalId)</code></pre>
		<strong>Example</strong>
		<pre><code>ClearPortalCache(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ClearTempDB</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Deletes all data from the &#39;DNNrocketTemp&#39; table.</p>
		<strong>Signature</strong>
		<pre><code>public static void ClearTempDB()</code></pre>
		<strong>Example</strong>
		<pre><code>ClearTempDB()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ClearThumbnailLock</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Clears file locks on thumbnail images by disposing of them from the cache.</p>
		<strong>Signature</strong>
		<pre><code>public static void ClearThumbnailLock()</code></pre>
		<strong>Example</strong>
		<pre><code>ClearThumbnailLock()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>CloneModule</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Clones a module from one tab to another.</p>
		<strong>Signature</strong>
		<pre><code>public static void CloneModule(int moduleid, int fromTabId, int toTabId)</code></pre>
		<strong>Example</strong>
		<pre><code>CloneModule(moduleid, fromTabId, toTabId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ConvertObjectToXMLString</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Convert Object to XML. Exmaple: var xmlString = ConvertObjectToXMLString(p); XElement xElement = XElement.Parse(xmlString); Serializes an object into an XML string.</p>
		<strong>Signature</strong>
		<pre><code>public static string ConvertObjectToXMLString(object classObject)</code></pre>
		<strong>Example</strong>
		<pre><code>ConvertObjectToXMLString(classObject)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ConvertTimeToDouble</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Converts a time string (e.g., &#39;HH:mm:ss&#39;) into a double representation of hours.</p>
		<strong>Signature</strong>
		<pre><code>public static double ConvertTimeToDouble(string timeString)</code></pre>
		<strong>Example</strong>
		<pre><code>ConvertTimeToDouble(timeString)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>CreateDefaultRocketRoles</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Creates the default set of DNNrocket roles (Collaborator, Editor, Manager, etc.) for a given portal.</p>
		<strong>Signature</strong>
		<pre><code>public static void CreateDefaultRocketRoles(int portalId)</code></pre>
		<strong>Example</strong>
		<pre><code>CreateDefaultRocketRoles(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>CreateFolder</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Creates a folder using the DNN FolderManager to work around potential medium trust issues.</p>
		<strong>Signature</strong>
		<pre><code>public static void CreateFolder(string fullfolderPath)</code></pre>
		<strong>Example</strong>
		<pre><code>CreateFolder(fullfolderPath)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>CreateRole</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Creates a new security role in a portal if it does not already exist.</p>
		<strong>Signature</strong>
		<pre><code>public static void CreateRole(int portalId, string roleName, string description = &quot;&quot;, float serviceFee = 0, int billingPeriod = 0, string billingFrequency = &quot;M&quot;, float trialFee = 0, int trialPeriod = 0, string trialFrequency = &quot;N&quot;, bool isPublic = false, bool isAuto = false)</code></pre>
		<strong>Example</strong>
		<pre><code>CreateRole(portalId, roleName, description, serviceFee, billingPeriod, billingFrequency, trialFee, trialPeriod, trialFrequency, isPublic, isAuto)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>Decrypt</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Decrypts a string using the portal&#39;s GUID as the default passkey.</p>
		<strong>Signature</strong>
		<pre><code>public static String Decrypt(String value, String passkey = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>Decrypt(value, passkey)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DefaultRoleExist</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Checks if the default &#39;Collaborator&#39; role exists for a given portal.</p>
		<strong>Signature</strong>
		<pre><code>public static bool DefaultRoleExist(int portalId)</code></pre>
		<strong>Example</strong>
		<pre><code>DefaultRoleExist(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DeleteCookieValue</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Deletes a cookie by setting its expiration date to the past.</p>
		<strong>Signature</strong>
		<pre><code>public static void DeleteCookieValue(string name)</code></pre>
		<strong>Example</strong>
		<pre><code>DeleteCookieValue(name)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DeleteFileIfOlderThan</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Deletes a single file if it is older than a specified date.</p>
		<strong>Signature</strong>
		<pre><code>public static void DeleteFileIfOlderThan(string path, DateTime date)</code></pre>
		<strong>Example</strong>
		<pre><code>DeleteFileIfOlderThan(path, date)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DeleteOldFiles</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Deletes files in a folder that are older than a specified number of days.</p>
		<strong>Signature</strong>
		<pre><code>public static void DeleteOldFiles(string folderPath, uint maximumAgeInDays, params string[] filesToExclude)</code></pre>
		<strong>Example</strong>
		<pre><code>DeleteOldFiles(folderPath, maximumAgeInDays, filesToExclude)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DeleteSearchDocument</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Deletes a document from the DNN search index.</p>
		<strong>Signature</strong>
		<pre><code>public static void DeleteSearchDocument(int portalId, string queryString)</code></pre>
		<strong>Example</strong>
		<pre><code>DeleteSearchDocument(portalId, queryString)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DeleteTempStorage</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Deletes an item from temporary storage by its key.</p>
		<strong>Signature</strong>
		<pre><code>public static void DeleteTempStorage(string key)</code></pre>
		<strong>Example</strong>
		<pre><code>DeleteTempStorage(key)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DependanciesList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of dependency records for an app theme, processing URL tokens.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;SimplisityRecord&gt; DependanciesList(string moduleRef, AppThemeBase appTheme, string domainUrl, string appThemeSystemFolder)</code></pre>
		<strong>Example</strong>
		<pre><code>DependanciesList(moduleRef, appTheme, domainUrl, appThemeSystemFolder)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>DropFirstSubDomainFromUrl</summary>
	<div class="token-details">
		<strong>Signature</strong>
		<pre><code>public static string DropFirstSubDomainFromUrl(string url)</code></pre>
		<strong>Example</strong>
		<pre><code>DropFirstSubDomainFromUrl(url)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>Email</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the email address of the specified portal or the current portal.</p>
		<strong>Signature</strong>
		<pre><code>public static string Email(int portalId = -1)</code></pre>
		<strong>Example</strong>
		<pre><code>Email(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>Encrypt</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Encrypts a string using the portal&#39;s GUID as the default passkey.</p>
		<strong>Signature</strong>
		<pre><code>public static String Encrypt(String value, String passkey = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>Encrypt(value, passkey)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>EncryptFileName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Encrypts a file name and replaces any invalid file name characters.</p>
		<strong>Signature</strong>
		<pre><code>public static string EncryptFileName(string encryptkey, string fileName)</code></pre>
		<strong>Example</strong>
		<pre><code>EncryptFileName(encryptkey, fileName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>EventProviderAfter</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Executes the &#39;AfterEvent&#39; method on all active event providers for a system.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, object&gt; EventProviderAfter(string paramCmd, SystemLimpet systemData, SimplisityInfo postInfo, SimplisityInfo paramInfo, string editlang)</code></pre>
		<strong>Example</strong>
		<pre><code>EventProviderAfter(paramCmd, systemData, postInfo, paramInfo, editlang)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>EventProviderBefore</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Executes the &#39;BeforeEvent&#39; method on all active event providers for a system.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, object&gt; EventProviderBefore(string paramCmd, SystemLimpet systemData, SimplisityInfo postInfo, SimplisityInfo paramInfo, string editlang)</code></pre>
		<strong>Example</strong>
		<pre><code>EventProviderBefore(paramCmd, systemData, postInfo, paramInfo, editlang)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ExecSqlXmlJson</summary>
	<div class="token-details">
		<strong>Signature</strong>
		<pre><code>public static string ExecSqlXmlJson(string sqlCmd)</code></pre>
		<strong>Example</strong>
		<pre><code>ExecSqlXmlJson(sqlCmd)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ExtractZipFolder</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Extracts a zip archive to a specified folder.</p>
		<strong>Signature</strong>
		<pre><code>public static void ExtractZipFolder(string zipFileMapPath, string outFolderMapPath, bool overwrite)</code></pre>
		<strong>Example</strong>
		<pre><code>ExtractZipFolder(zipFileMapPath, outFolderMapPath, overwrite)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ForceDocDownload</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Forces a file to be downloaded by the browser.</p>
		<strong>Signature</strong>
		<pre><code>public static void ForceDocDownload(string docFilePath, string fileName, HttpResponse response)</code></pre>
		<strong>Example</strong>
		<pre><code>ForceDocDownload(docFilePath, fileName, response)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ForceStringDownload</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Forces a string of data to be downloaded by the browser as a file.</p>
		<strong>Signature</strong>
		<pre><code>public static void ForceStringDownload(HttpResponse response, string fileName, string fileData)</code></pre>
		<strong>Example</strong>
		<pre><code>ForceStringDownload(response, fileName, fileData)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetAllCultureCodeList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of SimplisityInfo objects representing all available .NET cultures, including display name, code, and a flag image URL.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;SimplisityInfo&gt; GetAllCultureCodeList()</code></pre>
		<strong>Example</strong>
		<pre><code>GetAllCultureCodeList()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetAllCultureCodeNameList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of all culture codes and their display names available in the .NET framework.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, string&gt; GetAllCultureCodeNameList()</code></pre>
		<strong>Example</strong>
		<pre><code>GetAllCultureCodeNameList()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetAllModulesInPortal</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of all non-deleted module IDs in a portal.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;int&gt; GetAllModulesInPortal(int portalId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetAllModulesInPortal(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetAllModulesOnPage</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of all non-deleted module IDs on a specific page (tab).</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;int&gt; GetAllModulesOnPage(int tabId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetAllModulesOnPage(tabId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCache</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets an object from the DNN cache.</p>
		<strong>Signature</strong>
		<pre><code>public static object GetCache(string cacheKey)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCache(cacheKey)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCookieValue</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the value of a cookie by its name.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetCookieValue(string name)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCookieValue(name)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCountryCode</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Extracts the country code part from a full culture code.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetCountryCode(string cultureCode)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCountryCode(cultureCode)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCountryCodeList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of all country codes and their names for a given portal.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;String, String&gt; GetCountryCodeList(int portalId = -1)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCountryCodeList(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCountryName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the name of a country from its country code.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetCountryName(string countryCode, int portalId = -1)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCountryName(countryCode, portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCultureCodeList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of enabled culture codes for a portal.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;string&gt; GetCultureCodeList(int portalId = -1)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCultureCodeList(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCultureCodeName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the display name for a given culture code.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetCultureCodeName(string cultureCode)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCultureCodeName(cultureCode)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCultureCodeNameList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of enabled culture codes and their native names for a portal.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, string&gt; GetCultureCodeNameList(int portalId = -1)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCultureCodeNameList(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCurrencyList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of available currencies for a portal from the &#39;Currency&#39; DNN list.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, string&gt; GetCurrencyList(int portalId = -1)</code></pre>
		<strong>Example</strong>
		<pre><code>GetCurrencyList(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCurrentCountryCode</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the country code part (e.g., &#39;US&#39;) from the current culture.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetCurrentCountryCode()</code></pre>
		<strong>Example</strong>
		<pre><code>GetCurrentCountryCode()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCurrentCulture</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the name of the current thread&#39;s culture.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetCurrentCulture()</code></pre>
		<strong>Example</strong>
		<pre><code>GetCurrentCulture()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetCurrentLanguageCode</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the language code part (e.g., &#39;en&#39;) from the current culture.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetCurrentLanguageCode()</code></pre>
		<strong>Example</strong>
		<pre><code>GetCurrentLanguageCode()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetDataResponseAsString</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Fetches the content of a URL as a string. Can optionally pass data in the request header.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetDataResponseAsString(string dataurl, string headerFieldId = &quot;&quot;, string headerFieldData = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetDataResponseAsString(dataurl, headerFieldId, headerFieldData)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetDomainFromUrl</summary>
	<div class="token-details">
		<strong>Signature</strong>
		<pre><code>public static string GetDomainFromUrl(string url)</code></pre>
		<strong>Example</strong>
		<pre><code>GetDomainFromUrl(url)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetEditCulture</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the current editing culture from the URL parameter &#39;editlang&#39; or the &#39;simplisity_editlanguage&#39; cookie.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetEditCulture()</code></pre>
		<strong>Example</strong>
		<pre><code>GetEditCulture()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetEntityTypeCode</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the entity type code from an interface&#39;s info, defaulting to the uppercase interface key if not specified.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetEntityTypeCode(SimplisityInfo interfaceInfo)</code></pre>
		<strong>Example</strong>
		<pre><code>GetEntityTypeCode(interfaceInfo)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetFiles</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of FileInfo objects for all files in a specified folder.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;System.IO.FileInfo&gt; GetFiles(string FolderMapPath)</code></pre>
		<strong>Example</strong>
		<pre><code>GetFiles(FolderMapPath)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetHostSetting</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a host setting value from the [HostSettings] table.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetHostSetting(string settingName, string defaultValue = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetHostSetting(settingName, defaultValue)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetLanguageCode</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Extracts the language code part from a full culture code.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetLanguageCode(string cultureCode)</code></pre>
		<strong>Example</strong>
		<pre><code>GetLanguageCode(cultureCode)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetLibraryVersion</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the version string of an installed DNN library package.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetLibraryVersion(string packageName)</code></pre>
		<strong>Example</strong>
		<pre><code>GetLibraryVersion(packageName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetLocalizedString</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a localized string from a resource file.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetLocalizedString(string Key, string resourceFileRoot, string lang)</code></pre>
		<strong>Example</strong>
		<pre><code>GetLocalizedString(Key, resourceFileRoot, lang)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetModList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of ModuleBase objects for all modules in a portal.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;ModuleBase&gt; GetModList(int portalId, bool includeDeleted = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetModList(portalId, includeDeleted)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetModuleInterfaceKey</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Use the module name as DNNrocket interface key. Gets the DNNrocket interface key associated with a module, derived from its module name (e.g., &#39;systemkey_interfacekey&#39;).</p>
		<strong>Signature</strong>
		<pre><code>public static string GetModuleInterfaceKey(int moduleId, int tabId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetModuleInterfaceKey(moduleId, tabId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetModuleSystemInfo</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the system information for a module, caching the result.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityInfo GetModuleSystemInfo(string systemkey, int moduleId, bool loadSystemXml = true)</code></pre>
		<strong>Example</strong>
		<pre><code>GetModuleSystemInfo(systemkey, moduleId, loadSystemXml)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetModuleSystemKey</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Use the First DNN Module definition as the DNNrocket systemkey Gets the DNNrocket system key associated with a module, derived from its module name (e.g., &#39;systemkey_interfacekey&#39;).</p>
		<strong>Signature</strong>
		<pre><code>public static string GetModuleSystemKey(int moduleId, int tabId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetModuleSystemKey(moduleId, tabId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetModuleTabId</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the Tab ID for a module by its unique GUID.</p>
		<strong>Signature</strong>
		<pre><code>public static int GetModuleTabId(Guid uniqueId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetModuleTabId(uniqueId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetModuleVersion</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the version string of a DNN module.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetModuleVersion(int moduleId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetModuleVersion(moduleId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetPortalContentRecByRefId</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a portal-level content record by its reference ID, using caching.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityRecord GetPortalContentRecByRefId(int portalId, string systemKey, string tableName)</code></pre>
		<strong>Example</strong>
		<pre><code>GetPortalContentRecByRefId(portalId, systemKey, tableName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetPortalLanguageList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of unique two-letter language codes (e.g., &#39;en&#39;, &#39;fr&#39;) enabled for a portal.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;string&gt; GetPortalLanguageList(int portalId = -1)</code></pre>
		<strong>Example</strong>
		<pre><code>GetPortalLanguageList(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetProviderReturn</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Executes a command on an API provider (APInterface) and returns the result.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, object&gt; GetProviderReturn(string paramCmd, SimplisityInfo systemInfo, RocketInterface rocketInterface, SimplisityInfo postInfo, SimplisityInfo paramInfo, string templateRelPath, string editlang)</code></pre>
		<strong>Example</strong>
		<pre><code>GetProviderReturn(paramCmd, systemInfo, rocketInterface, postInfo, paramInfo, templateRelPath, editlang)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetQueryKeys</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of configured query parameter keys and their associated data for a portal.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, QueryParamsData&gt; GetQueryKeys(int portalId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetQueryKeys(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetRegionList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of regions for a given country code from a DNN list.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, string&gt; GetRegionList(string countrycode, string dnnlistname = &quot;Region&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetRegionList(countrycode, dnnlistname)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetRegionName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the name of a region from a combined country and region code key.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetRegionName(string countryRegionCodeKey, string dnnlistname = &quot;Region&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetRegionName(countryRegionCodeKey, dnnlistname)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetResourceData</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of all resource values (Text, Help, etc.) for a given resource key.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;String, String&gt; GetResourceData(String resourcePath, String resourceKey, String lang = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetResourceData(resourcePath, resourceKey, lang)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetResourceFileMapPath</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets the full physical map path for a resource file.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetResourceFileMapPath(String resourcePath, String resourceFileName, String cultureCode = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetResourceFileMapPath(resourcePath, resourceFileName, cultureCode)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetResourceFileRelPath</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Constructs the relative path to a resource file based on path, filename, and culture code.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetResourceFileRelPath(String resourcePath, String resourceFileName, String cultureCode = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetResourceFileRelPath(resourcePath, resourceFileName, cultureCode)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetResourceString</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a specific value from a resource file based on the key and extension.</p>
		<strong>Signature</strong>
		<pre><code>public static String GetResourceString(String resourcePath, String resourceKey, String resourceExt = &quot;Text&quot;, String lang = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetResourceString(resourcePath, resourceKey, resourceExt, lang)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetRoleByName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a RoleInfo object for a role by its name.</p>
		<strong>Signature</strong>
		<pre><code>public static RoleInfo GetRoleByName(int portalId, string roleName)</code></pre>
		<strong>Example</strong>
		<pre><code>GetRoleByName(portalId, roleName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetSystemByName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a system&#39;s SimplisityInfo data by its system key.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityInfo GetSystemByName(string systemkey)</code></pre>
		<strong>Example</strong>
		<pre><code>GetSystemByName(systemkey)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTabInfo</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a TabInfo object for a given tab ID and portal ID.</p>
		<strong>Signature</strong>
		<pre><code>public static TabInfo GetTabInfo(int portalid, int tabid, bool ignoreCache = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTabInfo(portalid, tabid, ignoreCache)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTabInfoRecord</summary>
	<div class="token-details">
		<strong>Signature</strong>
		<pre><code>public static SimplisityRecord GetTabInfoRecord(int portalId,int tabid, bool ignoreCache = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTabInfoRecord(portalId, tabid, ignoreCache)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTabList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a list of all tabs in a portal as SimplisityRecord objects.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;SimplisityRecord&gt; GetTabList(int portalId)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTabList(portalId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTabModuleTitles</summary>
	<div class="token-details">
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;int,string&gt; GetTabModuleTitles(int tabid, bool getDeleted = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTabModuleTitles(tabid, getDeleted)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTempRecordStorage</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Retrieves a SimplisityRecord object from temporary storage.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityRecord GetTempRecordStorage(string key, bool deleteAfterRead = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTempRecordStorage(key, deleteAfterRead)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTempStorage</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Retrieves a SimplisityInfo object from temporary storage.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityInfo GetTempStorage(string key, bool deleteAfterRead = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTempStorage(key, deleteAfterRead)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTreeTabList</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of tabs in a hierarchical (tree) structure, suitable for a dropdown list.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;int, string&gt; GetTreeTabList(bool showAllTabs = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTreeTabList(showAllTabs)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetTreeTabListOnTabId</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a dictionary of tabs in a hierarchical structure, where the key is the TabId.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;int, string&gt; GetTreeTabListOnTabId(bool showAllTabs = false)</code></pre>
		<strong>Example</strong>
		<pre><code>GetTreeTabListOnTabId(showAllTabs)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>GetUniqueFileName</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Generates a unique file name for a given folder by appending an index if the file already exists.</p>
		<strong>Signature</strong>
		<pre><code>public static string GetUniqueFileName(string fileName, string folderMapPath, int idx = 1, string originalFileName = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>GetUniqueFileName(fileName, folderMapPath, idx, originalFileName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>Handle404Exception</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Handles a 404 Not Found error by redirecting to the portal&#39;s defined 404 page or by returning a standard 404 response.</p>
		<strong>Signature</strong>
		<pre><code>public static void Handle404Exception(HttpResponse response, PortalSettings portalSetting)</code></pre>
		<strong>Example</strong>
		<pre><code>Handle404Exception(response, portalSetting)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>HtmlDecode</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Decodes an HTML-encoded string.</p>
		<strong>Signature</strong>
		<pre><code>public static string HtmlDecode(String htmlString)</code></pre>
		<strong>Example</strong>
		<pre><code>HtmlDecode(htmlString)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>HtmlEncode</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Encodes a plain text string into an HTML-safe string.</p>
		<strong>Signature</strong>
		<pre><code>public static string HtmlEncode(String planStr)</code></pre>
		<strong>Example</strong>
		<pre><code>HtmlEncode(planStr)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>HtmlOf</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Decodes an HTML-encoded string.</p>
		<strong>Signature</strong>
		<pre><code>public static string HtmlOf(String htmlString)</code></pre>
		<strong>Example</strong>
		<pre><code>HtmlOf(htmlString)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ImportWebsite</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Initiates a DNN website import process from a given package file.</p>
		<strong>Signature</strong>
		<pre><code>public static ExportImportJob ImportWebsite(int portalId, string importDataMapPath)</code></pre>
		<strong>Example</strong>
		<pre><code>ImportWebsite(portalId, importDataMapPath)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>InjectDependacies</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Injects CSS and JS dependencies into a WebForms page.</p>
		<strong>Signature</strong>
		<pre><code>public static void InjectDependacies(string moduleRef, Page page, AppThemeBase appTheme, bool ecoMode, string skinSrc, string domainUrl, string appThemeSystemFolder)</code></pre>
		<strong>Example</strong>
		<pre><code>InjectDependacies(moduleRef, page, appTheme, ecoMode, skinSrc, domainUrl, appThemeSystemFolder)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static void InjectDependacies(string moduleRef, Page page, AppThemeBase appTheme, bool ecoMode, string skinSrc, string domainUrl, string appThemeSystemFolder, string displayTemplate)</code></pre>
		<strong>Example</strong>
		<pre><code>InjectDependacies(moduleRef, page, appTheme, ecoMode, skinSrc, domainUrl, appThemeSystemFolder, displayTemplate)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>InjectDependencies</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a cached list of Dependency objects to be injected into a page.</p>
		<strong>Signature</strong>
		<pre><code>public static List&lt;Dependency&gt; InjectDependencies(string moduleRef, AppThemeBase appTheme, bool ecoMode, string skinSrc, string domainUrl, string appThemeSystemFolder)</code></pre>
		<strong>Example</strong>
		<pre><code>InjectDependencies(moduleRef, appTheme, ecoMode, skinSrc, domainUrl, appThemeSystemFolder)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>IsMobile</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Determines if the current request is from a mobile device.</p>
		<strong>Signature</strong>
		<pre><code>public static bool IsMobile()</code></pre>
		<strong>Example</strong>
		<pre><code>IsMobile()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>IsModuleDeleted</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Checks if a module is marked as deleted by its ID.</p>
		<strong>Signature</strong>
		<pre><code>public static bool IsModuleDeleted(int moduleId)</code></pre>
		<strong>Example</strong>
		<pre><code>IsModuleDeleted(moduleId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>MapPath</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Converts a relative web path to a physical file system path.</p>
		<strong>Signature</strong>
		<pre><code>public static string MapPath(string relpath)</code></pre>
		<strong>Example</strong>
		<pre><code>MapPath(relpath)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>MapPathReverse</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Converts a physical file system path back to a relative web path.</p>
		<strong>Signature</strong>
		<pre><code>public static string MapPathReverse(string fullMapPath)</code></pre>
		<strong>Example</strong>
		<pre><code>MapPathReverse(fullMapPath)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ModuleExists</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Checks if a module exists on a specific tab.</p>
		<strong>Signature</strong>
		<pre><code>public static bool ModuleExists(int tabid, int moduleid)</code></pre>
		<strong>Example</strong>
		<pre><code>ModuleExists(tabid, moduleid)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ModuleIsDeleted</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Checks if a module is marked as deleted.</p>
		<strong>Signature</strong>
		<pre><code>public static bool ModuleIsDeleted(int tabid, int moduleid)</code></pre>
		<strong>Example</strong>
		<pre><code>ModuleIsDeleted(tabid, moduleid)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>NavigateURL</summary>
	<div class="token-details">
		<p><strong>Description:</strong> A wrapper for the DNN Globals.NavigateURL method to generate URLs for pages.</p>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL()</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL()</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId, string[] param)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId, param)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId, Dictionary&lt;string, string&gt; dictParams)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId, dictParams)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId, Dictionary&lt;string,string&gt; dictParams, string seoname)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId, dictParams, seoname)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId, string cultureCode, string[] param)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId, cultureCode, param)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId, string controlKey, string cultureCode, string[] param)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId, controlKey, cultureCode, param)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId, PortalSettings portalSettings, string controlKey, string cultureCode, string[] param)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId, portalSettings, controlKey, cultureCode, param)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string NavigateURL(int tabId, bool isSuperTab, PortalSettings portalSettings, string controlKey, string cultureCode, string[] param)</code></pre>
		<strong>Example</strong>
		<pre><code>NavigateURL(tabId, isSuperTab, portalSettings, controlKey, cultureCode, param)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ParseQueryString</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a query parameter from a URL string.  This function parses the URL string to get the parameter. it assumes friendly URL format first and the uses HttpUtility.ParseQueryString(url.Query). Because friendly format may have a page the same name as a key, be careful with the name of query keys. Parses a URL to get a specific query parameter value, checking both friendly URL format and standard query string.</p>
		<strong>Signature</strong>
		<pre><code>public static string ParseQueryString(string key, string requesturl)</code></pre>
		<strong>Example</strong>
		<pre><code>ParseQueryString(key, requesturl)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ProtectEmail</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Obfuscates an email address in HTML to protect it from scrapers.</p>
		<strong>Signature</strong>
		<pre><code>public static string ProtectEmail(this string email, string subject = &quot;&quot;, string visibleText = &quot;&quot;)</code></pre>
		<strong>Example</strong>
		<pre><code>ProtectEmail(email, subject, visibleText)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>RecycleApplicationPool</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Recycles a web site Application Pool (including the current web site). Requires to reference Microsoft.Web.Administration and System.Web.Hosting. IMPORTANT: The IIS user requires extended permissions to recycle application pool(s). Recycles the application pool by &#39;touching&#39; the web.config file.</p>
		<strong>Signature</strong>
		<pre><code>public static bool RecycleApplicationPool(string siteName = null)</code></pre>
		<strong>Example</strong>
		<pre><code>RecycleApplicationPool(siteName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>RemoveCache</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Removes an object from the DNN cache.</p>
		<strong>Signature</strong>
		<pre><code>public static void RemoveCache(string cacheKey)</code></pre>
		<strong>Example</strong>
		<pre><code>RemoveCache(cacheKey)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>RemoveRoleToModule</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Removes permissions for a specific role from a module.</p>
		<strong>Signature</strong>
		<pre><code>public static void RemoveRoleToModule(int portalId, int moduleid, int roleid)</code></pre>
		<strong>Example</strong>
		<pre><code>RemoveRoleToModule(portalId, moduleid, roleid)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>RenderDocumentSelect</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Renders a document selection interface using a specified Razor template.</p>
		<strong>Signature</strong>
		<pre><code>public static string RenderDocumentSelect(ModuleParams moduleParams, bool selectsingle = true, bool autoreturn = false)</code></pre>
		<strong>Example</strong>
		<pre><code>RenderDocumentSelect(moduleParams, selectsingle, autoreturn)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string RenderDocumentSelect(string systemkey, string documentFolderRel, bool selectsingle = true, bool autoreturn = false)</code></pre>
		<strong>Example</strong>
		<pre><code>RenderDocumentSelect(systemkey, documentFolderRel, selectsingle, autoreturn)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>RenderImageSelect</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Render the image select template Renders an image selection interface using a specified Razor template.</p>
		<strong>Signature</strong>
		<pre><code>public static string RenderImageSelect(string systemkey, string imageFolderRel, bool selectsingle = true, bool autoreturn = false)</code></pre>
		<strong>Example</strong>
		<pre><code>RenderImageSelect(systemkey, imageFolderRel, selectsingle, autoreturn)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>RequestParam</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a request parameter from the form or query string.</p>
		<strong>Signature</strong>
		<pre><code>public static string RequestParam(HttpContextBase context, string paramName)</code></pre>
		<strong>Example</strong>
		<pre><code>RequestParam(context, paramName)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string RequestParam(HttpContextWrapper context, string paramName)</code></pre>
		<strong>Example</strong>
		<pre><code>RequestParam(context, paramName)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string RequestParam(HttpContext context, string paramName)</code></pre>
		<strong>Example</strong>
		<pre><code>RequestParam(context, paramName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>RequestQueryStringParam</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Gets a request parameter from the query string.</p>
		<strong>Signature</strong>
		<pre><code>public static string RequestQueryStringParam(HttpRequestBase Request, string paramName)</code></pre>
		<strong>Example</strong>
		<pre><code>RequestQueryStringParam(Request, paramName)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string RequestQueryStringParam(HttpContextWrapper context, string paramName)</code></pre>
		<strong>Example</strong>
		<pre><code>RequestQueryStringParam(context, paramName)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string RequestQueryStringParam(HttpRequest Request, string paramName)</code></pre>
		<strong>Example</strong>
		<pre><code>RequestQueryStringParam(Request, paramName)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string RequestQueryStringParam(HttpContext context, string paramName)</code></pre>
		<strong>Example</strong>
		<pre><code>RequestQueryStringParam(context, paramName)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ResxValues</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Extracts all key-value pairs from a .resx file that end with a specific key extension.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, string&gt; ResxValues(string resourceFileName, string cultureCode, string keyExtension)</code></pre>
		<strong>Example</strong>
		<pre><code>ResxValues(resourceFileName, cultureCode, keyExtension)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ReturnString</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Creates a dictionary for a standard API response, containing an HTML output string and an optional JSON object.</p>
		<strong>Signature</strong>
		<pre><code>public static Dictionary&lt;string, object&gt; ReturnString(string strOut, object jsonOut = null)</code></pre>
		<strong>Example</strong>
		<pre><code>ReturnString(strOut, jsonOut)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SetCache</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Sets an object in the DNN cache with a specified expiration.</p>
		<strong>Signature</strong>
		<pre><code>public static void SetCache(string cacheKey, object objObject)</code></pre>
		<strong>Example</strong>
		<pre><code>SetCache(cacheKey, objObject)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static void SetCache(string cacheKey, object objObject, int keephours)</code></pre>
		<strong>Example</strong>
		<pre><code>SetCache(cacheKey, objObject, keephours)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SetCookieValue</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Sets a cookie with a specified name and value.</p>
		<strong>Signature</strong>
		<pre><code>public static void SetCookieValue(string name, string value)</code></pre>
		<strong>Example</strong>
		<pre><code>SetCookieValue(name, value)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SetCurrentCulture</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Sets the current thread&#39;s culture and updates the &#39;language&#39; and &#39;simplisity_language&#39; cookies.</p>
		<strong>Signature</strong>
		<pre><code>public static void SetCurrentCulture(string cultureCode)</code></pre>
		<strong>Example</strong>
		<pre><code>SetCurrentCulture(cultureCode)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static void SetCurrentCulture()</code></pre>
		<strong>Example</strong>
		<pre><code>SetCurrentCulture()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SetEditCulture</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Sets the editing culture by storing it in a cookie.</p>
		<strong>Signature</strong>
		<pre><code>public static string SetEditCulture(string editlang)</code></pre>
		<strong>Example</strong>
		<pre><code>SetEditCulture(editlang)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SetTempRecordStorage</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Saves a SimplisityRecord object to temporary database storage.</p>
		<strong>Signature</strong>
		<pre><code>public static string SetTempRecordStorage(SimplisityRecord value, string key = &quot;&quot;, int keephours = 24)</code></pre>
		<strong>Example</strong>
		<pre><code>SetTempRecordStorage(value, key, keephours)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SetTempStorage</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Saves a SimplisityInfo object to temporary database storage with an expiration.</p>
		<strong>Signature</strong>
		<pre><code>public static string SetTempStorage(SimplisityInfo value, string key = &quot;&quot;, int keephours = 24)</code></pre>
		<strong>Example</strong>
		<pre><code>SetTempStorage(value, key, keephours)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>StartBackgroundThread</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Starts a new background thread.</p>
		<strong>Signature</strong>
		<pre><code>public static void StartBackgroundThread(ThreadStart threadStart)</code></pre>
		<strong>Example</strong>
		<pre><code>StartBackgroundThread(threadStart)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SuccinctOnSpace</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Truncates a string to a maximum size for SEO purposes (e.g. title = 60, description = 160), cutting only on full words so the text never ends mid-word.</p>
		<strong>Signature</strong>
		<pre><code>public static string SuccinctOnSpace(this string value, int size)</code></pre>
		<strong>Example</strong>
		<pre><code>SuccinctOnSpace(value, size)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SynchronizeModule</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Synchronizes the module content between cache and database. + Update ModifiedContentDate</p>
		<strong>Signature</strong>
		<pre><code>public static void SynchronizeModule(int moduleId)</code></pre>
		<strong>Example</strong>
		<pre><code>SynchronizeModule(moduleId)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SystemThemeImgDirectoryMapPath</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Returns the physical map path to the system theme image directory.</p>
		<strong>Signature</strong>
		<pre><code>public static string SystemThemeImgDirectoryMapPath()</code></pre>
		<strong>Example</strong>
		<pre><code>SystemThemeImgDirectoryMapPath()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>SystemThemeImgDirectoryRel</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Returns the relative path to the system theme image directory.</p>
		<strong>Signature</strong>
		<pre><code>public static string SystemThemeImgDirectoryRel()</code></pre>
		<strong>Example</strong>
		<pre><code>SystemThemeImgDirectoryRel()</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>Truncate</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Truncates text to a number of characters</p>
		<strong>Signature</strong>
		<pre><code>public static string Truncate(this string text, int maxCharacters)</code></pre>
		<strong>Example</strong>
		<pre><code>Truncate(text, maxCharacters)</code></pre>
		<strong>Signature</strong>
		<pre><code>public static string Truncate(this string text, int maxCharacters, string trailingText)</code></pre>
		<strong>Example</strong>
		<pre><code>Truncate(text, maxCharacters, trailingText)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>TruncateWords</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Truncates a string to a maximum number of characters, ensuring it doesn&#39;t cut off in the middle of a word.</p>
		<strong>Signature</strong>
		<pre><code>public static string TruncateWords(this string text, int maxCharacters, string trailingText)</code></pre>
		<strong>Example</strong>
		<pre><code>TruncateWords(text, maxCharacters, trailingText)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>UpdateFieldXpath</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Updates the XPath for a list of fields in a SimplisityRecord based on their type and name.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityRecord UpdateFieldXpath(SimplisityInfo postInfo, SimplisityRecord record, string listname)</code></pre>
		<strong>Example</strong>
		<pre><code>UpdateFieldXpath(postInfo, record, listname)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>UpdateHostSetting</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Adds or updates a host setting value in the [HostSettings] table (upsert). DNN has no separate Add method; Update creates the setting if it does not already exist.</p>
		<strong>Signature</strong>
		<pre><code>public static void UpdateHostSetting(string settingName, string settingValue, bool clearCache = true)</code></pre>
		<strong>Example</strong>
		<pre><code>UpdateHostSetting(settingName, settingValue, clearCache)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>UpdateModuleTitle</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Updates the title of a module.</p>
		<strong>Signature</strong>
		<pre><code>public static void UpdateModuleTitle(int tabid, int moduleid, string title)</code></pre>
		<strong>Example</strong>
		<pre><code>UpdateModuleTitle(tabid, moduleid, title)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>UpdateSimplsityInfoFields</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Updates fields in a SimplisityInfo object from another SimplisityInfo object based on an XPath selector.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityInfo UpdateSimplsityInfoFields(SimplisityInfo newInfo, SimplisityInfo postInfo, string xpathListSelect)</code></pre>
		<strong>Example</strong>
		<pre><code>UpdateSimplsityInfoFields(newInfo, postInfo, xpathListSelect)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>UpdateSimplsityRecordFields</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Updates fields in a SimplisityRecord object from a SimplisityInfo object based on an XPath selector.</p>
		<strong>Signature</strong>
		<pre><code>public static SimplisityRecord UpdateSimplsityRecordFields(SimplisityRecord newRec, SimplisityInfo postInfo, string xpathListSelect)</code></pre>
		<strong>Example</strong>
		<pre><code>UpdateSimplsityRecordFields(newRec, postInfo, xpathListSelect)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>UpdateSqlIndex</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Updates or creates a SQL index record in the DNNrocket database.</p>
		<strong>Signature</strong>
		<pre><code>public static void UpdateSqlIndex(SimplisityRecord idx)</code></pre>
		<strong>Example</strong>
		<pre><code>UpdateSqlIndex(idx)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>UrlFriendly</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Converts a string into a URL-friendly format.</p>
		<strong>Signature</strong>
		<pre><code>public static string UrlFriendly(string textstring)</code></pre>
		<strong>Example</strong>
		<pre><code>UrlFriendly(textstring)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ValidCulture</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Checks if a given culture code is enabled for the current portal.</p>
		<strong>Signature</strong>
		<pre><code>public static bool ValidCulture(string cultureCode)</code></pre>
		<strong>Example</strong>
		<pre><code>ValidCulture(cultureCode)</code></pre>
	</div>
</details>
<details class="clean-accordion">
	<summary>ZipFolder</summary>
	<div class="token-details">
		<p><strong>Description:</strong> Creates a zip archive from a folder.</p>
		<strong>Signature</strong>
		<pre><code>public static void ZipFolder(string folderMapPath, string zipFileMapPath)</code></pre>
		<strong>Example</strong>
		<pre><code>ZipFolder(folderMapPath, zipFileMapPath)</code></pre>
	</div>
</details>
