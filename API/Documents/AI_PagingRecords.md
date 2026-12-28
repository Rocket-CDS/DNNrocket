# Adding paging to Rocket lists

This guide is for an AI adapting an existing Rocket project. The goal is to fetch and display only one page of a potentially long list, while retaining the project's existing filtering, access rules, sorting, language and UI conventions. Names and templates differ between projects: inspect the target project and adapt the examples rather than assuming it has the Directory API's structure.

## Find the existing list flow first

Trace the complete path from the list UI and its search/filter controls, through the request or command handler, to the list model and the data retrieval call. Identify:

- Where `DNNrocketController.GetList` and `GetListCount` are called, or where the equivalent records are currently fetched.
- How the current portal, module, entity type, table, language, access restrictions, filters and sort order are determined. Preserve these scopes and rules in both count and list retrieval.
- How the project passes and persists page, page size, search and sort values: URL parameters, `SessionParams`, Simplisity session fields, posted form values, or another established mechanism.
- Which template renders the list, which command or URL reloads it, and which part of the page is replaced on a request.
- Whether other callers deliberately retrieve all records or use the same list for exports, background work or dropdowns. Do not silently change those uses.

Do not assume a `ListView.cshtml`, a particular model class, a shared paging partial, or a specific Simplisity command exists. Find the real equivalents. Use the existing UI and localization patterns.

## The paging contract

The controller signatures in this Rocket version are:

```csharp
int GetListCount(int portalId, int moduleId, string typeCode,
	string sqlSearchFilter = "", string lang = "", string tableName = "DNNrocket");

List<SimplisityInfo> GetList(int portalId, int moduleId, string typeCode,
	string sqlSearchFilter = "", string lang = "", string sqlOrderBy = "",
	int returnLimit = 0, int pageNumber = 0, int pageSize = 0,
	int recordCount = 0, string tableName = "DNNrocket");
```

Check the signatures and installed SQL provider in the target project, since Rocket versions may differ. In the implementation examined here:

- `pageNumber` is **one-based**. A positive `pageSize` enables the stored procedure's paging branch; `pageSize` 0 uses the non-paged branch. A zero page number is not an instruction to fetch all pages.
- `recordCount` is the **total matching count**, not the number of records on the current page. Call `GetListCount` with the same portal, module, type, filter, language and table as `GetList`, and pass that result to `GetList`.
- `returnLimit` is a separate SQL `TOP` limit, not the page size. Usually pass 0 for normal paging; a nonzero value can additionally limit a page.
- `sqlSearchFilter` and `sqlOrderBy` are SQL fragments, not user-facing values. Follow the project's safe filter-building conventions, validate inputs, and map user-selected sort keys to trusted SQL expressions. Do not concatenate raw user input into SQL.
- The Directory example uses `-1` for the module scope; use the existing scope for the target list. Do not assume `-1` means the same as a particular module. Likewise, keep the target's actual table and language.
- The SQL code uses `ROW_NUMBER()` to select a page. Supply a valid, deterministic order with a unique tie-breaker, e.g. an appropriate existing sort followed by `R1.ItemId`, provided both expressions are valid for that query. Otherwise equal sort values can move between pages. Test joins and sort choices: the count and paged query must describe the same rows, without duplicates or lost records.

A paging request should follow this sequence:

1. Read and validate a positive page size (use a sensible default and an upper bound or allowed choices) and a one-based page number. Treat malformed, zero and negative values safely.
2. Construct the existing scoped filter once. Get the total count for that same filtered result set.
3. Compute `totalPages = rowCount / pageSize + (rowCount % pageSize == 0 ? 0 : 1)` using integer division. For an empty result, keep page 1 and show an empty state; there are zero pages to navigate.
4. If the requested page is past the end, clamp it to the last page before calling `GetList`. Reflect the effective page in the UI and subsequent requests. Reset to page 1 when the user changes search, filters, sort or page size.
5. Fetch the page with `returnLimit` 0, the effective page, page size and total count. Pass both the results and paging state to the UI.

The examined SQL procedure has a fallback when a requested offset is past the count: it shifts the window to the last `pageSize` rows, which need not be the same as the last numbered page. Do not rely on that fallback to synchronize the displayed page. Clamp before the fetch. Counts and records can still change between queries; handle a page becoming empty after concurrent deletions and avoid promising a snapshot unless the data layer supplies one.

## Adaptable retrieval example

The following is a pattern inside an existing list class, not a complete class. `_objCtrl`, `sessionParams`, the scopes, filter, order and `DataList` must be the target project's actual members/values. Build `searchFilter` with the existing authorized filtering logic; this example deliberately does not invent one. Preserve the target's established page-size policy if it already has one.

```csharp
// Example policy: reject invalid sizes and cap an unusually large request.
if (sessionParams.PageSize <= 0)
{
	sessionParams.PageSize = 16;
}
if (sessionParams.PageSize > 128)
{
	sessionParams.PageSize = 128;
}
if (sessionParams.Page <= 0)
{
	sessionParams.Page = 1;
}

// These arguments and the filter must describe the same result set in both calls.
sessionParams.RowCount = _objCtrl.GetListCount(
	portalId, moduleId, typeCode, searchFilter, lang, tableName);

var totalPages = sessionParams.RowCount / sessionParams.PageSize;
if (sessionParams.RowCount % sessionParams.PageSize != 0)
{
	totalPages++;
}
if (totalPages == 0)
{
	sessionParams.Page = 1;
}
else if (sessionParams.Page > totalPages)
{
	sessionParams.Page = totalPages;
}

DataList = _objCtrl.GetList(
	portalId, moduleId, typeCode, searchFilter, lang, orderBy,
	0, sessionParams.Page, sessionParams.PageSize, sessionParams.RowCount, tableName);
```

`SessionParams` is one convenient state container, not a requirement. Its `Page`, `PageSize` and `RowCount` properties map to `page`, `pagesize` and `rowcount`. Its constructor initializes page 1 and reads values from incoming `SimplisityInfo` nodes, including hidden fields, settings, form, URL parameters, cookies and remote values; later inputs can override earlier ones. Check the target's request pipeline to make sure the changed page actually reaches the list constructor, and that stale cookie/session values do not override the intended URL or submitted page. Assigning `SessionParams.Page` server-side alone does not necessarily persist it to the browser.

## Connect the list UI

Expose the returned records and effective `page`, `pageSize`, `rowCount` and `totalPages` to the actual template/model. Render the records returned by the query; do not apply `Skip`/`Take` to them again. Render a pager only when there is more than one page. Make the current page identifiable, provide previous/next and/or numbered links as appropriate, and avoid rendering thousands of page links for very large counts. Use accessible labels and current/disabled states, keyboard-operable controls and the project's existing styling and resource keys.

Each pager action must send the chosen **page** through the same list request path that produced the current results. Preserve the current search text, all filters, sort, page size, portal/module context, language and other required state. Do not clear filters just because the user changes page. When search, filters, sorting or page size change, set the requested page to 1 **before** the request, without resetting it on ordinary pager clicks. After a clamp, ensure the effective page is displayed and sent on the next action. For an empty result show the project's empty-list message, not `Page 1 of 0`.

Choose the target project's existing approach:

- **Full-page/URL navigation:** generate links using the project's URL helper, changing the page parameter while preserving the other necessary URL and session state. URL page parameters can be appropriate for public/shareable pages; test browser back/forward and refresh.
- **Simplisity/AJAX list:** update the existing page field and invoke the existing search/list command with the required session fields and post data. Replace or refresh both the rows and pager/count, not just one. Keep unrelated list instances isolated if multiple lists can appear on one page. Do not invent command names, field IDs or selectors without tracing the project.

The Directory admin example uses a hidden `genxml/hidden/page` field and an `s-sessionfield` list including search, page size, sort and page. Its paging template sets `#page` and triggers its existing search control. The public Directory pager instead generates `ListUrl` links containing `page`; its search banner stores search/page-size/sort session fields and navigates to page 1. These are examples of two different wiring strategies, not templates to copy verbatim. Check precedence and persistence for the target's own pipeline.

## Important data-path limitations

- Prefer database-level paging for long lists. Fetching every match and using in-memory `Skip`/`Take` limits only the rendered rows, not query, transfer or memory costs.
- The supplied Directory `ArticleLimpetList.Populate` has a special DNN-search branch when its search SQL contains ` in `: it uses `ExecSqlList`, counts the retrieved list and then applies `Skip`/`Take` in memory. Its normal branch calls `GetListCount` followed by paged `GetList`. The fallback exists because that search is not compatible with its stored procedure; do not copy it as the general solution or assume it scales. Verify filtering, deterministic ordering, counts and paging for every alternate retrieval branch. If the target has an incompatible search path, investigate a properly scoped database-paged query or explicitly document the limitation rather than claiming the whole list is database-paged.
- A count followed by a list is not atomic by default. Insertions, deletions or changes to sort/filter fields can cause page boundaries to shift between requests. Consider this in the target's UX and tests.
- The checked-in `01.08.05.SqlDataProvider` converts the count to `nvarchar(5)` when constructing the paging SQL. Verify the actual installed procedure and behavior at six-digit counts and beyond before claiming support for very large lists; address provider limitations separately if necessary. Also verify the actual provider's joins and ordering for the target query.

## Verification checklist

Use the target project's existing test and build setup, and exercise the real request and database path where possible:

- Test 0, 1, exactly `pageSize`, `pageSize + 1`, and several pages of matching records. For example, 37 rows at size 16 should yield page lengths 16, 16 and 5, with 3 pages and total count 37.
- Visit the first, middle and last page, then return to earlier pages. With unchanged data and a unique stable order, verify the expected IDs, no overlap or omissions, correct ordering, total and selected page.
- Verify invalid/missing/negative page and page size, an excessive page size, a page past the end, and deleting the last record on the last page. Confirm the effective page, results and pager agree.
- Search/filter, change sort, and change page size while on a later page. Confirm reset to page 1 and correct filtered count. Navigate again and ensure all filters, access/portal scope, language and sort persist; test clearing filters too.
- Test all list entry points and alternative search/retrieval branches, URL refresh/back navigation or AJAX replacement as applicable, multiple lists if supported, and intended unpaged consumers such as exports.
- Inspect or instrument the data call to confirm a positive page size and correct count are passed and that long-list retrieval is actually paged in the database, rather than merely hiding rows in the UI. Check the deployed stored procedure's behavior at the expected maximum count and for tied sort values.

## Reference implementation inspected

In the source workspace used for this guide:

- `DNNRocketModules\RocketDirectoryAPI\Components\ArticleLimpetList.cs`: page defaults, filter/order construction, count and list calls, and the special in-memory search branch.
- `DNNRocketModules\RocketDirectoryAPI\Themes\config-w3\1.0\default\AdminSearch.cshtml` and `AdminPaging.cshtml`: admin session fields and paging actions.
- `DNNRocketModules\RocketDirectoryAPI\Themes\Default\1.0\default\ArticlePaging.cshtml` and `SearchBanner.cshtml`: URL-based public paging and search reset.
- `DNNrocket\Simplisity\SessionParams.cs`: state properties and input merge order.
- `DNNrocket\API\SqlDataProvider\DNNrocketController.cs`, `SqlDataProvider.cs`, and `DNNrocket\API\Installation\01.08.05.SqlDataProvider`: controller/provider signatures and the examined SQL paging implementation. Check the installed version in the target project.
