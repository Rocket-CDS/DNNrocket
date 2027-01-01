# AI Reference: DNNrocket `system.rules` File

## What is `system.rules`?

Every DNNrocket module (and plugin module) contains a `system.rules` file in its root folder.  
It is plain XML wrapped in `<genxml>` and supplies the installed defaults. `SystemLimpet` loads
`system-active.rules` instead, creating it from `system.rules` only when the active file is absent.
The active file is the **single source of truth** for how a module registers itself with the framework —
what backend services it provides, what navigation items it exposes, and what search/sort indexes it needs.

`SystemLimpet` is a singleton-per-system-key (managed by `SystemSingleton`).  
It reads the active file, processes the lists, and builds the typed in-memory objects the rest of the framework queries.
Installing updated `system.rules` defaults does not replace an existing `system-active.rules` file.

---

## Top-Level Structure

```xml
<genxml>
  <systemkey>rocketintra</systemkey>       <!-- host/parent system key -->
  <plugin>true</plugin>                    <!-- marks this as a plugin to the parent system -->

  <sqlindex list="true"> ... </sqlindex>   <!-- DNNrocket SQL index definitions -->
  <groupsdata list="true"> ... </groupsdata>
  <provtypesdata list="true"> ... </provtypesdata>
  <providerdata list="true"> ... </providerdata>
  <interfacedata list="true"> ... </interfacedata>
</genxml>
```

| Element | Purpose |
|---|---|
| `systemkey` | Identifies which host system this module belongs to (its parent). |
| `plugin` | `true` = this module is a plugin; it registers into a parent system. |
| `sqlindex` | Registers XPath fields into the DNNrocket SQL index for searching/sorting without side tables. |
| `groupsdata` | Defines named navigation groups that can be used to bucket `interfacedata` entries. |
| `provtypesdata` | Defines custom provider type codes (rarely used). |
| `providerdata` | **Backend service registration** — see section below. |
| `interfacedata` | **UI/Navigation registration** — see section below. |

---

## Plugin Loading

When a base system (e.g. `rocketintra`) loads, `SystemLimpet` scans each immediate subdirectory of its `Plugins` folder for `*.rules` files. It does not scan files directly in `Plugins` or deeper subdirectories. Each installed file is handled separately, including when a directory contains multiple rules files. If `<filename>.rules.active` exists, it is loaded instead of that installed file; otherwise the installed file is loaded. The `.active` and `.active.bak` files are not separately loaded by the `*.rules` scan.

Each effective plugin rules file contributes its `providerdata`, `interfacedata`, and `groupsdata` entries directly into the base system's merged lists, and its `sqlindex` entries are registered. Other sections are not merged by this plugin scan.

Additionally, when a system declares a `<basesystemkey>`, `SystemSingleton` merges all `interfacedata` entries from the base system into the plugin's own `InterfaceList`, enabling shared navigation.

---

## `<providerdata>` — Backend Service Registration

### Purpose

`providerdata` wires **backend service providers** into the framework.  
Each entry tells the system: *"load this class, of this service type, from this assembly."*

At startup, `SystemLimpet.InitSystem()` iterates `providerdata` and routes each entry into a typed list based on `<providertype>`:

| `providertype` value | Typed list in `SystemLimpet` | Used for |
|---|---|---|
| `plugin` | `PluginList` | API command routing (dispatches HTTP commands to `namespaceclass`) |
| `eventprovider` | `EventList` | Cross-module event hooks |
| `scheduler` | `SchedulerList` | DNN scheduled tasks |
| `handlebars` | `HandleBarsList` | Handlebars template helpers |
| `razor` | `RazorList` | Razor template processors |
| `searchindex` | `ProviderList` | DNN site search index integration |

> Entries are only loaded when `<active>true</active>`, `<assembly>` is non-empty, and `<namespaceclass>` is non-empty.  
> Entries are sorted by `genxml/config/sortorder` before processing.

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

> **`<providertype>` is always non-empty in `providerdata`.**  
> The value determines which typed runtime list the entry lands in.

---

## `<interfacedata>` — UI / Navigation Registration

### Purpose

`interfacedata` defines **navigable views and menu entries** within a system or plugin.  
Each entry tells the framework: *"there is a page/view with this key, rendered by this class, accessible to these roles."*

At startup, `SystemLimpet.InitSystem()` loads all `interfacedata` entries into `InterfaceList` (a `Dictionary<string, RocketInterface>` keyed by `interfacekey`).

This list is used to:
- Build the navigation menu (entries where `<onmenu>true</onmenu>`)
- Resolve which API class handles a given `interfacekey` request
- Enforce role-based security before rendering a view
- Support the `basesystemkey` merge — the base system's `interfacedata` is inherited by plugin systems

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
| **`interfacekey`** | Unique ID for the provider within its typed list | Unique ID for the navigation entry / route |
| **`defaultcommand`** | The API command the plugin handles | The default command to run when the view is loaded |
| **Framework method** | `SystemLimpet.GetProvider(key)` | `SystemLimpet.GetInterface(key)` |
| **Loaded by** | `InitSystem()` → typed provider lists | `InitSystem()` → `InterfaceList` |
| **Inherited via basesystemkey?** | No | Yes — base system `interfacedata` merges into plugin |

---

## Why the Same `interfacekey` Appears in Both Lists

In plugin modules (e.g. `RocketIntraCRM`), it is normal for the same `interfacekey` to appear in both `providerdata` and `interfacedata`:

- The **`providerdata`** entry (with `providertype=plugin`) registers the API handler class with the **host system's plugin dispatcher** so it can route HTTP commands to the correct `namespaceclass`.
- The **`interfacedata`** entry defines the **navigation and view configuration** for that same key within the module's own UI — what icon, what default command, what roles can access it.

These are two separate concerns: one is about *how the framework calls your code*, the other is about *what the user sees and can navigate to*.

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

Each entry tells the DNNrocket SQL index system to maintain a searchable/sortable indexed value for the given `xpath` on records of the given `typecode`. This avoids side tables or custom triggers — the index is managed automatically via `DNNrocketController.GetList()` filter parameters.

---

## Security Roles Reference

| Field | Meaning |
|---|---|
| `securityrolesadministrators` | DNN Administrators |
| `securityrolesmanager` | RocketIntra Manager role |
| `securityroleseditor` | RocketIntra Editor role |
| `securityrolescollaborator` | RocketIntra Client Editor role |
| `securityrolesregisteredusers` | Any registered DNN user |
| `securityrolessubscribers` | DNN Subscribers role |
| `securityrolesall` | All users including anonymous |

For named roles, `0` = no grant, `1` = allow, `2` = block, and `3` = force block.
An allow takes precedence over a normal block; force block takes precedence over both.
`securityrolesall` is special: `1` allows all authenticated users and `2` limits access to host users.
Host users always retain access. The current runtime rejects anonymous users before checking these settings.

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
- Existing custom `securityroles...` fields are included in the access editor.
- Copy duplicates an interface's current form values, including role access, into a new expanded entry.
  The key receives a unique `_copy` suffix; edit it and any other values as required. Unexposed source
  interface fields are preserved when the copy is saved, and the original interface remains unchanged.
- **Is provider** links an interface to a provider in the same active file by its exact key. New pairs
  use type `plugin`; existing non-plugin types remain available in the type dropdown. The provider
  default command can be edited separately and initially copies the interface command for new pairs.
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
  **System settings** provides controls for scalar settings. Unrecognized structured sections remain
  unchanged. Absent standard settings and lists are created only when edited.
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
The client cannot supply an arbitrary file path.

---

## Quick Reference: Common `providertype` Values

| Value | Purpose |
|---|---|
| `plugin` | General API plugin — routes HTTP commands via `StartConnect` |
| `eventprovider` | Hooks into the cross-module event system |
| `scheduler` | Registers a DNN scheduled task |
| `searchindex` | Integrates with DNN site search indexing |
| `handlebars` | Registers a Handlebars template helper class |
| `razor` | Registers a Razor template processor class |
