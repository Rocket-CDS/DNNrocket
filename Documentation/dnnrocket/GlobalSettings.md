# Global Settings

The Global Settings screen (`RocketPortal\Themes\config-w3\1.0\default\GlobalDetail.cshtml`) manages host-wide configuration for DNNrocket, stored via `SystemGlobalData` (`API\Components\SystemGlobalData.cs`). Changes are saved with the **Save** button at the top of the panel, which posts the form back to the `global_globalsave` command.

## Settings

### Root Domain
Text field (`genxml/textbox/rootdomain`). The primary domain used for the installation (e.g. `mydomain.com`).

### Logo Razor Template
Text field (`genxml/textbox/logotemplate`). The name of the Razor template used to render the site logo. Defaults to `Logo.cshtml`.

### Precompile Razor Admin / Precompile Razor
Two checkboxes (`genxml/checkbox/precompilerazoradmin`, `genxml/checkbox/precompilerazor`). When enabled, Razor templates are precompiled for the admin UI and/or the front end respectively, improving first-load performance at the cost of needing a recompile step after template changes. A warning message explains the tradeoff.

### Scheduler
Shows whether the DNNrocket scheduler task is **installed** and **enabled** (read-only status, green/red icons). Provides an **Install**/**Uninstall** action button (`global_installscheduler` / `global_uninstallscheduler` commands) to toggle installation.

### Activate Logging
Checkbox (`genxml/checkbox/log`). Turns on DNNrocket's internal logging. Log files are written to `/Portals/_default/Logs`.

### Turn OFF Skin Override
Checkbox (`genxml/checkbox/turnoffskinoverride`). Used by `RocketSkinModelFactory` (in RocketContentRazor) to disable automatic skin overriding behavior.

### Maximum Log Days
Numeric field (`genxml/textbox/maxlogfiles`). The number of days log files are retained before being purged. Defaults to `30`.

### Activate HSTS (Strict-Transport-Security)
Checkbox (`genxml/checkbox/hstsenabled`). When enabled, `HttpModuleRocket` (`API\Components\HttpModuleRocket.cs`) adds the `Strict-Transport-Security` response header, but **only** on requests that are already secure (HTTPS). This cannot force HTTP-to-HTTPS redirection by itself — it only tells browsers that *already* connected over HTTPS to keep using HTTPS for future requests. If a request isn't secure (e.g. SSL Enforced is off for the portal alias), the header is simply skipped for that response.

### HSTS Max-Age (seconds)
Numeric field (`genxml/textbox/hstsmaxage`). The `max-age` value sent in the HSTS header, i.e. how long (in seconds) browsers should remember to force HTTPS for the domain. Defaults to `15552000` (180 days) if left blank or set to `0`.

> **Caution:** once a browser receives the HSTS header, it will keep enforcing HTTPS for the domain locally, even if you later disable "Activate HSTS" or turn off SSL Enforced on the server. See [Removing a cached HSTS policy from a browser](#removing-a-cached-hsts-policy-from-a-browser) below.

### DeepL API URL / DeepL AuthKey *(Host/SuperUser only)*
Text fields (`genxml/textbox/deeplurl`, `genxml/textbox/deeplauthkey`) used to configure the DeepL translation API integration.

### OpenAI ChatGpt Key *(Host/SuperUser only)*
Password field (`genxml/textbox/openaichatgptkey`) storing the API key used for ChatGPT/OpenAI integrations.

### External APIs *(Host/SuperUser only)*
Opens a modal to manage a list of external API entries (URL, key, and reference), used for integrations such as the login redirect hub referenced by `HttpModuleRocket`.

## Removing a cached HSTS policy from a browser

If a browser previously received the `Strict-Transport-Security` header for your domain, it will keep forcing HTTPS for that domain even after you disable **Activate HSTS** or turn off SSL Enforced on the server. To clear it:

### Microsoft Edge / Google Chrome (Chromium-based)
1. Open a new tab and go to `edge://net-internals/#hsts` (Edge) or `chrome://net-internals/#hsts` (Chrome). This is a special internal page — type it directly into the address bar.
2. (Optional) Use the **"Query HSTS/PKP domain"** section to confirm a policy exists for your domain.
3. Scroll to **"Delete domain security policies"**, enter the exact domain (no `http://`/`https://` prefix), and click **Delete**.
4. Restart the browser and test with a plain `http://` URL — it should no longer auto-upgrade to `https://`.

### Firefox
Firefox does not expose an equivalent UI page. Clearing "Cookies and Site Data" for the site, or clearing all browsing data, removes its HSTS cache (stored in `SiteSecurityServiceState.txt` in the profile folder).

> Note: if the header was sent with `includeSubDomains`, you must delete the parent domain's entry, not the subdomain's.
