# AI Reference: DNNrocket `system.rules` File

## Purpose and terminology

A DNNrocket system is configured by XML rooted at `<genxml>`. Its installed `system.rules` contains
the defaults shipped with the module. The runtime configuration is assembled from the system's active
file, any plugin files in its `Plugins` folder, and, where configured, interfaces inherited from a
base system. It is **not** necessarily the contents of any one physical file.

| Term | Meaning |
|---|---|
| Installed system rules | `<system directory>\system.rules`; shipped defaults, also used to locate the system. |
| Active system rules | `<system directory>\system-active.rules`; the system's local runtime configuration. Created from `system.rules` if missing. |
| Installed plugin rules | A `*.rules` file in an immediate subdirectory of the host system's `Plugins` directory. A directory can contain more than one. |
| Active plugin rules | The installed plugin filename plus `.active`, for example `system.rules.active`. If it exists, the host loads it instead of that installed plugin file. |
| Base system | The system named by `basesystemkey`, from which selected interfaces are appended to the current system's record. This is separate from loading files from `Plugins`. |
| Provider / interface | Different XML records represented by `RocketInterface`: providers describe services; interfaces describe UI and routing. A matching key can exist in both. |

Installing new defaults does not replace an existing active copy. An existing plugin override also
prevents subsequent changes to its installed plugin file from taking effect until the override is
updated or reset. Do not edit shipped defaults when the request is to change a site's live configuration;
conversely, changes intended for future installations belong in the installed defaults.

### Discovery and load sequence

1. `SystemLimpetList` scans immediate directories under `/DesktopModules/DNNrocketModules` and
   `/DesktopModules/DNNrocket` for `system.rules`, uses the lower-case directory name as the lookup key,
   and includes installed DNN extensions that are not marked as system-level plugins. It caches the list.
2. `SystemSingleton.Instance(key)` lowercases the key and caches a `SystemLimpet` per key. `SystemLimpet`
   first looks for `/DesktopModules/DNNrocketModules/<key>/system.rules`; if absent, it uses
   `/DesktopModules/DNNrocket/<key>`. It creates `system-active.rules` from the installed file if absent.
3. The active system XML is read, and its SQL indexes are registered. `SystemLimpet` then appends
   plugin groups, providers and interfaces and registers plugin SQL indexes as described below.
4. `InitSystem` builds `InterfaceList`, settings and provider lists from the resulting record. If the
   system has a base key, `SystemSingleton` then appends eligible base interfaces to the record.
5. Cached objects remain in use until their caches are cleared. The RocketPortal editor clears both
   `SystemSingleton` and framework caches after Save or Reset; manual file edits do not do this automatically.

An installed `system.rules` is required for discovery even when an active file exists. Do not assume the
XML `systemkey`, directory name and requested key can be changed independently without affecting lookup.
All files are system-level, not per-portal overrides: changing them can affect every portal using the system.

---

## Top-Level Structure

```xml
<genxml>
  <systemkey>rocketintra</systemkey>
  <systemname>Rocket Intra</systemname>
  <basesystemkey></basesystemkey>
  <plugin>false</plugin>
  <active>true</active>

  <sqlindex list="true"> ... </sqlindex>
  <groupsdata list="true"> ... </groupsdata>
  <provtypesdata list="true"> ... </provtypesdata>
  <providerdata list="true"> ... </providerdata>
  <interfacedata list="true"> ... </interfacedata>
</genxml>
```

This is illustrative: fields and lists can be absent, and list entries are nested `<genxml>` elements.
Preserve unknown fields and sections when editing existing XML.

| Element | Purpose |
|---|---|
| `systemkey`, `systemname` | Identity and display name stored in this file. `SystemLimpet.SystemKey` itself comes from the requested directory key. |
| `basesystemkey` | Key of a base system whose eligible interfaces are appended to this system's record. |
| `plugin` | System-level Boolean flag exposed as `SystemLimpet.IsPlugin`. It is distinct from a provider's `providertype=plugin`; it does not itself scan or register plugin files. |
| `active` | System-level active flag; if absent, `SystemLimpet.Active` defaults to true. The active-system list is used by the scheduler. |
| `icon`, `databasetable`, `releasenumber`, `logtracking` | Other system settings. An empty `databasetable` is exposed as `DNNrocket` by `SystemLimpet`. |
| `settingsdata` | Host record settings loaded into the `Settings` dictionary from `textbox/name` and `textbox/value`; first duplicate name wins. |
| `sqlindex` | Definitions registered for DNNrocket XML-field indexes. |
| `groupsdata` | Navigation groups, identified by `textbox/groupref` and `textbox/groupicon`. |
| `provtypesdata` | Provider type code/name definitions. |
| `providerdata` | Backend service registrations; see below. |
| `interfacedata` | Interface/navigation registrations; see below. |

System-level `plugin=true` excludes a system from `SystemLimpetList`; scheduler processing is intended
to happen through the parent system's merged scheduler providers. This flag is not an interface checkbox
and is not the same thing as an individual plugin provider.

---

## Plugin Loading

When a base system (e.g. `rocketintra`) loads, `SystemLimpet` scans each immediate subdirectory of its `Plugins` folder for `*.rules` files. It does not scan files directly in `Plugins` or deeper subdirectories. Each installed file is handled separately, including when a directory contains multiple rules files. If `<filename>.rules.active` exists, it is loaded instead of that installed file; otherwise the installed file is loaded. The `.active` and `.active.bak` files are not separately loaded by the `*.rules` scan.

Each effective plugin rules file contributes its `providerdata`, `interfacedata`, and `groupsdata` entries directly into the base system's merged lists, and its `sqlindex` entries are registered. Other sections are not merged by this plugin scan.

### Base-system inheritance is separate

For a non-empty `basesystemkey`, `SystemSingleton` constructs the base `SystemLimpet` (including its
plugin-file contributions). For each base interface, it appends the entry to the current system's
`Record/interfacedata` only if the current record has no matching interface, the base entry is active,
and `textbox/onsystemkey` is empty or exactly equals the lower-cased current system key. `onsystemkey`
is a system key string, not a Boolean. It does not filter interfaces in their own system. Providers,
groups and settings are not inherited by this step.

**Important implementation detail:** this append happens after `InitSystem` constructed
`InterfaceList`; the dictionary is not rebuilt. `GetInterface` and `GetInterfaceList` read the record
and can see inherited entries, whereas `InterfaceList` and `HasInterface` can omit them. Do not assume
all access paths expose the same inherited entries, or assume this operation recursively applies the
base's own `basesystemkey`: the base here is constructed directly as a `SystemLimpet`.

### Duplicate keys

Plugin list entries are appended after host entries, in filesystem enumeration order; no explicit
plugin order is imposed. `InitSystem` keeps the first matching interface key in its dictionary, while
record-based lookups use their own list lookup. `GetGroups` adds group refs to a dictionary and can
throw on duplicate refs. Avoid relying on duplicate keys or filesystem order. The editor warns about
same-section interface, provider and group collisions with other saved host/plugin files; it does not
check inherited base-system files or unsaved changes until after Save.

---

## `<providerdata>` — Backend Service Registration

### Purpose

`providerdata` wires **backend service providers** into the framework.  
Each entry tells the system: *"load this class, of this service type, from this assembly."*

At startup, `SystemLimpet.InitSystem()` iterates `providerdata` and routes each entry into a typed list based on `<providertype>`:

| `providertype` value | Typed list in `SystemLimpet` | Used for |
|---|---|---|
| `plugin` | `PluginList` | Plugin providers; command routing also uses provider-first record lookup, not just this list |
| `eventprovider` | `EventList` | Cross-module event hooks |
| `scheduler` | `SchedulerList` | Providers invoked by the DNNrocket scheduler |
| `handlebars` | `HandleBarsList` | Handlebars template helpers |
| `razor` | `RazorList` | Razor template processors |
| `searchindex` | `ProviderList` | DNN site search index integration |

> Typed provider lists include entries only when `<active>true</active>`, `<assembly>` is non-empty,
> and `<namespaceclass>` is non-empty. Entries are sorted by `genxml/config/sortorder` before processing.
> `ProviderList` includes every qualifying provider with a non-empty type, including those also placed
> in specialized lists. Record-based `GetProvider` and `RocketInterface` lookup are separate from
> these typed lists and do not apply this filtering when choosing a record.

### Schema

```xml
<genxml>
  <textbox>
    <interfacekey>events-rocketintracrm</interfacekey>         <!-- unique key -->
    <namespaceclass>RocketIntraCRM.Components.Events</namespaceclass>
    <assembly>RocketIntraCRM</assembly>
    <interfaceicon></interfaceicon>
    <defaultcommand></defaultcommand>
    <relpath>/DesktopModules/DNNrocketModules/RocketIntraCRM</relpath>
  </textbox>
  <providertype>eventprovider</providertype>                   <!-- REQUIRED: non-empty -->
  <dropdownlist>
    <group></group>
  </dropdownlist>
  <checkbox>
    <onmenu>false</onmenu>
    <active>true</active>
  </checkbox>
  <radio>
    <securityrolesadministrators>1</securityrolesadministrators>
    <securityrolesmanager>0</securityrolesmanager>
    <securityroleseditor>0</securityroleseditor>
    <securityrolescollaborator>0</securityrolescollaborator>
    <securityrolesregisteredusers>0</securityrolesregisteredusers>
    <securityrolessubscribers>0</securityrolessubscribers>
    <securityrolesall>0</securityrolesall>
  </radio>
</genxml>
```

### Key Rule

> The editor requires a non-empty `<providertype>` for provider records. The runtime uses the
> value to select typed lists; an empty type is not added to `ProviderList`. An unknown non-empty type
> can still appear in `ProviderList` even when it has no specialized list. Provider-only records,
> including scheduler and event providers, need not have an interface with the same key.

---

## `<interfacedata>` — UI / Navigation Registration

### Purpose

`interfacedata` defines **navigable views and menu entries** within a system or plugin.  
Each entry tells the framework: *"there is a page/view with this key, rendered by this class, accessible to these roles."*

`SystemLimpet.InitSystem()` builds `InterfaceList`, a dictionary keyed by `interfacekey`, from
the entries then in its record. Record-based consumers can also use `GetInterfaceList` or
`GetInterface`, including for subsequently inherited interfaces. UI, navigation, routing and security
code consume interface information through different paths: `onmenu=true` is a menu flag, not a
standalone guarantee that an entry is visible or accessible. Check the actual consumer for its active,
security and portal-specific filtering.

### Schema

The XML structure is similar to `providerdata`. Most interfaces have an empty `providertype`,
although some legacy payment, shipping and discount interfaces retain their provider type:

```xml
<genxml>
  <textbox>
    <interfacekey>rocketintraclients</interfacekey>
    <namespaceclass>RocketIntraCRM.API.StartConnect</namespaceclass>
    <assembly>RocketIntraCRM</assembly>
    <interfaceicon>account_box</interfaceicon>            <!-- Material icon name -->
    <defaultcommand>rocketintraclients_list</defaultcommand>
    <relpath>/DesktopModules/DNNrocketModules/RocketIntraCRM</relpath>
  </textbox>
  <providertype></providertype>                          <!-- usually empty in interfacedata -->
  <dropdownlist>
    <group></group>                                      <!-- optional navigation group ref -->
  </dropdownlist>
  <checkbox>
    <onmenu>true</onmenu>                                <!-- true = appears in nav menu -->
    <active>true</active>
  </checkbox>
  <radio>
    <securityrolesadministrators>1</securityrolesadministrators>
    <securityrolesmanager>1</securityrolesmanager>
    <securityroleseditor>1</securityroleseditor>
    <securityrolescollaborator>1</securityrolescollaborator>
    <securityrolesregisteredusers>0</securityrolesregisteredusers>
    <securityrolessubscribers>0</securityrolessubscribers>
    <securityrolesall>0</securityrolesall>
  </radio>
</genxml>
```

### Key Rule

> **`<providertype>` is usually empty in `interfacedata`.** Some legacy commerce interfaces
> contain `payment`, `shipping` or `discount`; the editor preserves those values.

`textbox/onsystemkey` restricts inheritance from a base system: when another system loads its
`basesystemkey`, an active base interface is inherited only if this field is empty or exactly matches
the loading system key. It does not filter interfaces defined directly in the current system.

---

## `providerdata` vs `interfacedata` — Side-by-Side Comparison

| Aspect | `providerdata` | `interfacedata` |
|---|---|---|
| **Role** | Backend service wiring | UI navigation and command routing |
| **`providertype`** | Non-empty (`plugin`, `scheduler`, `eventprovider`, etc.) | Usually empty; some legacy commerce entries contain a type |
| **Runtime result** | Populates `PluginList`, `EventList`, `SchedulerList`, etc. | Populates `InterfaceList` dictionary |
| **`onmenu`** | Typically `false` (backend, not visible) | `true` for menu items, `false` for hidden routes |
| **Security roles** | Controls which roles can invoke the provider | Controls which roles can see/access the view |
| **`interfacekey`** | Provider lookup key; aim for uniqueness across the merged provider records | Interface lookup key; aim for uniqueness across merged interfaces |
| **`defaultcommand`** | Provider's default command; may differ from the interface | Default command for the interface |
| **Framework method** | `SystemLimpet.GetProvider(key)` | `SystemLimpet.GetInterface(key)` |
| **Loaded by** | `InitSystem()` → typed provider lists, subject to filtering | `InitSystem()` → `InterfaceList`; inherited interfaces are appended to the record later |
| **Inherited via basesystemkey?** | No | Eligible base interfaces are appended to the record |

---

## Why the Same `interfacekey` Appears in Both Lists

In plugin modules (e.g. `RocketIntraCRM`), it is normal for the same `interfacekey` to appear in both `providerdata` and `interfacedata`:

- The **`providerdata`** entry (often `providertype=plugin`) supplies the provider's handler class,
  assembly, command and access settings, and can be found through the host's merged provider records.
- The **`interfacedata`** entry defines the **navigation and view configuration** for that same key —
  what icon, what default command, and what roles can access it.

These are separate records and may differ in existing files. In the common API path,
`RocketController.Action` takes the part of `cmd` before `_` as the interface key and constructs
`RocketInterface(systemData.SystemInfo, key)`. That constructor checks `providerdata` first and only
falls back to `interfacedata` if no provider matches. Consequently a paired provider's handler and
security fields can matter for command routing; matching UI fields do not guarantee identical runtime
behaviour. Other consumers may use a different lookup path. Also inspect `Installation/SystemDefaults.rules`
and `SecurityLimpet` for command-level permissions; system rules alone are not the complete security model.

---

## `sqlindex` — Search Index Registration

```xml
<sqlindex list="true">
  <genxml>
    <systemkey>rocketintra</systemkey>
    <ref>clientreminderdate</ref>
    <xpath>genxml/textbox/reminderdate</xpath>
    <typecode>RocketIntraCRMCLIENT</typecode>
  </genxml>
</sqlindex>
```

Each entry identifies the system, reference, XML path and record type for a searchable/sortable
index. `SystemLimpet` calls `DNNrocketUtils.UpdateSqlIndex` for host and plugin entries when loading.
Plugin indexes are registered but are not appended to the host record's `sqlindex` list by that scan;
`GetSqlIndexList()` therefore does not necessarily enumerate all indexes registered by plugins.

---

## Security Roles Reference

| Field | Meaning |
|---|---|
| `securityrolesadministrators` | DNN Administrators |
| `securityrolesmanager` | RocketIntra Manager role |
| `securityroleseditor` | RocketIntra Editor role |
| `securityrolescollaborator` | DNN role named Collaborator |
| `securityrolesregisteredusers` | DNN role named Registered Users |
| `securityrolessubscribers` | DNN role named Subscribers |
| `securityrolesall` | Special all-users setting, subject to the actual checks below |

`RocketInterface.SecurityCheckUser` currently evaluates access in this order:

1. Reject a missing, deleted, unapproved or nonpositive-ID user; anonymous access is not granted here.
2. Allow a valid host user, then reject a nonexistent interface for other users.
3. If `securityrolesall=1`, immediately allow the valid user, before checking named roles.
4. For each of the user's DNN roles, look up `securityroles` plus the role name with spaces removed
   and lowercased (for example `Client Editor` becomes `securityrolesclienteditor`). `0` means no
   grant, `1` allow, `2` block, and `3` immediate force block. Custom role fields work through this rule.
5. After checking roles, an allow wins over a normal block; otherwise access is denied. Although the
   UI labels `securityrolesall=2` as host-only, it is checked after named-role allows, so it does
   **not** override an explicit named-role allow. Likewise, `securityrolesall=1` bypasses named-role
   force blocks. Do not rely on the labels alone when reasoning about security.

These are interface checks, not a complete statement about all command or endpoint authorization.

---

## Editing Interfaces in RocketPortal

Host users can open **Portal Detail > Systems > Interface** to edit the selected system's
`system-active.rules` file using `RocketPortal/Themes/config-w3/1.0/default/SystemRules.cshtml`.
If the active file is absent, it is copied from the installed `system.rules` defaults before editing.
The editor reads and edits one physical file, not the merged runtime record. The file selector also lists
individual rules files in immediate plugin subdirectories. Opening one creates `<filename>.rules.active`
from its installed file if absent; subsequent runtime loads use that copy. Switching files discards
unsaved edits after confirmation. The editor does not follow linked plugin folders or rules files;
it reports them as excluded from editing and conflict checks. Entries inherited from a base system
or contributed by another plugin remain in their source files.
Duplicate interface keys, provider keys and group references in the selected saved file and other
host/plugin files are shown as warnings; unsaved form changes are checked after Save. Collisions can
change which entries are used or cause duplicate-group errors.

- Interfaces appear as compact accordion rows showing the interface key and default command.
  Expand a row to edit it; existing rows start collapsed and new entries open for editing.
- Edit routing fields, Material icon, navigation group, active/on-menu flags, and role access.
- Existing custom `securityroles...` fields are included in the access editor. **Add a role reference**
  accepts a DNN role name and adds a choice to every interface and provider-only access editor for the
  selected file. Spaces are removed and the name lowercased as in runtime lookup; for example, `Client Editor`
  becomes `securityrolesclienteditor`. Duplicate or invalid XML field names are rejected. The new choice
  defaults to `None` and is written to the records on Save; paired providers inherit the interface value.
  At least one interface or provider must remain to store it. Removing a role reference removes its XML
  field from every interface and provider in the selected file on Save, potentially changing access; refresh
  discards unsaved removal. Existing files show roles present in their records, rather than automatically
  restoring removed standard roles. These actions do not create, modify or delete any DNN role.
- Copy duplicates an interface's current form values, including role access, into a new expanded entry.
  The key receives a unique `_copy` suffix; edit it and any other values as required. Unexposed source
  interface fields are preserved when the copy is saved, and the original interface remains unchanged.
- **Is provider** links an interface to a provider in the same active file by its exact key. New pairs
  default to type `plugin`. The type dropdown also includes framework types, types used in saved host and
  effective plugin providers, and type definitions from those files; current-file definition edits appear
  immediately. Existing selections remain available even if their definition is removed. Provider-only
  entries use the same dropdown and default. The provider default command can be edited separately and
  initially copies the interface command for new pairs.
- Saving updates the pair together, including renaming their shared key. The provider's shared fields,
  active flag and role access are set from the interface, and provider on-menu is set to false. Existing
  non-plugin providers retain their separate handler and assembly unless changed to type `plugin`.
  Existing provider sort order and other unexposed fields are preserved. These updates can replace
  previous differences in paired records. Provider-only records are not affected.
  Unchecking the flag or deleting a paired interface asks for confirmation and removes its provider on Save.
  Copy duplicates the current provider values and preserves unexposed fields from the source provider.
- Provider-only entries have their own accordion editor for routing fields, type, sort order, flags,
  group and role access. They can be added, copied or deleted without creating an interface; deletion
  requires confirmation. Provider-only keys cannot collide with interface keys or other provider keys.
  Unknown source XML is retained when editing or copying an existing provider.
- Add, Copy and Delete change the form only. Save validates keys, namespace/class, assembly, provider
  type, sort order and access values, then writes both lists. Refresh discards unsaved edits.
- **Navigation groups**, **Provider types**, and **SQL indexes** each have their own section with
  an explanation and row editor. Add or remove entries there; unexposed XML fields are preserved.
  Interface and provider navigation-group dropdowns include the current file's unsaved group edits
  and saved groups from the host and other effective plugin files. An existing unmatched group remains
  selected and is marked as not defined; selecting No group clears it on Save.
  **System settings** shows scalar fields without accordions, in four columns on large screens.
  System-level `active`, `plugin` and `logtracking` use checkboxes grouped together at the bottom
  of the section. An absent or empty `active` displays as checked, matching the runtime default;
  absent `plugin` and `logtracking` are unchecked. Opening the form does not create or change these
  XML fields; changing a checkbox writes `true` or `false` on Save.
  Unrecognized structured sections remain unchanged. Absent standard settings and lists are created only when edited.
- Advanced XML is not shown in the editor. The editor validates list attributes and required fields
  before writing. Changes to the system key can affect system loading; review them carefully.
  Unexposed interface and provider fields remain preserved. Existing interface `providertype` values
  are preserved; providers have a non-empty type.
- Changes affect every portal using that file. A stale form cannot overwrite a file changed since opening.
- Saving uses an atomic file replacement and keeps the previous active file with a `.bak` suffix:
  `system-active.rules.bak` for the system or `<filename>.rules.active.bak` for a plugin.
  The application identity needs write/replace permission in the relevant directory; failures appear in the popup and log.
- System singleton and framework caches are cleared after saving. Reload the page to refresh visible navigation.
- Installed rules defaults are never edited. Updating them leaves existing active configurations intact;
  new defaults must be applied explicitly to the active file when required.
- **Reset to installed** asks for confirmation, then immediately replaces the entire selected active file with
  its corresponding installed file, including providers, groups, indexes and all other settings.
  Unsaved form edits are discarded. The installed XML is validated before replacement; the previous
  active file is backed up with a `.bak` suffix, caches are cleared, and the editor reloads.

The API commands are `portal_systemrules`, `portal_systemrules_add`, `portal_systemrules_copy`, `portal_systemrules_save`, and `portal_systemrules_reset`;
all use RocketPortal's host-only command handler. The selected installed system is supplied as
`rulessystemkey`; a plugin selector is resolved against the host's discovered files on the server.
The client cannot supply an arbitrary file path. The editor intentionally rejects or omits linked
plugin paths, but the runtime plugin loader itself does not apply the editor's link restrictions.
Plugin system settings and provider types can be edited in the physical file, but the host's plugin
scan does not merge them; only plugin interfaces, providers, groups and SQL indexes are used there.

---

## Troubleshooting and change checklist

1. **Find the source:** identify the selected system directory, its active system file, the exact
   plugin directory and filename, and any `basesystemkey`. Do not mistake merged runtime data for a
   single editable file or assume a plugin has only one rules file.
2. **Check the effective file:** an existing `system-active.rules` or `<plugin>.rules.active` wins
   over newly installed defaults. Opening a plugin in the editor creates its active copy if absent,
   so later installed updates will no longer be picked up automatically. Reset replaces the entire
   selected active file, not just one interface; make sure its backup is appropriate first.
3. **Trace the entry:** identify whether the key is in interface, provider or both, and whether it is
   local, plugin-contributed or inherited. Check duplicate keys in the host and all plugin files.
   Distinguish record lookups from the initially built `InterfaceList` and typed provider lists.
4. **Check execution conditions:** for providers, verify type, active flag, assembly, namespace/class
   and sort order. For interface visibility, inspect the actual menu consumer, group, active/on-menu
   flags and role checks. For API commands, inspect provider-first lookup and command-level security.
5. **Apply and verify:** preserve unrelated XML, save the correct active file, check `.bak` and errors,
   clear the relevant caches for manual edits, and reload the UI. Validate the specific behaviour in the
   target DNN installation; rebuilding code alone does not verify installed files, permissions or menus.

## Source of truth for future changes

- `API/Components/SystemLimpet.cs`: file selection, plugin merge, typed lists, settings and lookups.
- `API/Components/SystemSingleton.cs` and `SystemLimpetList.cs`: caching, inheritance and discovery.
- `API/Components/RocketInterface.cs`: record fields, provider-first constructor and role evaluation.
- `API/ApiControllers/RocketController.cs` and `API/Components/SecurityLimpet.cs`: command routing and security.
- `API/Components/Scheduler.cs` and `DNNrocketUtils.cs`: scheduler execution and index registration.
- `RocketPortal/API/SystemRulesConnect.cs`, `RocketPortal/Components/SystemRulesEditor.cs`, and
  `RocketPortal/Themes/config-w3/1.0/default/SystemRules.cshtml`: editor, validation, backup and UI.

Recheck these implementations when answering questions or proposing changes: this document describes
current behaviour, including limitations, rather than a guarantee that every consumer behaves identically.

---

## Quick Reference: Common `providertype` Values

| Value | Purpose |
|---|---|
| `plugin` | General plugin provider, commonly an API handler |
| `eventprovider` | Hooks into the cross-module event system |
| `scheduler` | Provider invoked by the existing DNNrocket scheduler |
| `searchindex` | Integrates with DNN site search indexing |
| `handlebars` | Registers a Handlebars template helper class |
| `razor` | Registers a Razor template processor class |
