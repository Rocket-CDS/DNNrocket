# Using Prebuilds for Site Export and Import

The Prebuild feature, found in the Rocket Tools section, is a powerful utility for creating and restoring complete snapshots of your DNN website. It extends the standard DNN Site Export/Import functionality by including critical Rocket-specific data, making it the recommended way to migrate or back up a Rocket-powered site.

---

## What a Prebuild Does

A Prebuild is more than just a standard site export. Here’s what makes it different:

*   **Extends DNN Export:** It uses the core DNN export engine to package all standard site assets like pages, modules, content, and files.
*   **Exports Global Rocket Data:** Crucially, it also exports all global data associated with the Rocket framework. This includes system-wide configurations for RocketDirectory, portal-level AppTheme settings, and other essential data that is not part of the standard DNN export.
*   **Excludes DNN Workflow:** The DNN Workflow feature is not supported by this process and is automatically excluded from the export to ensure a clean import.

---

## How to Export a Prebuild

Exporting your site into a prebuild package is a straightforward process.

1.  Navigate to the Persona Bar and go to **Rocket > Tools** as an administrator.
2.  Find and click on the **Export Prebuild** option, then start the export.
3.  The DNN scheduler packages the site, including Rocket data, in the background. You may close the window and return to **Export Prebuild** later to check progress. The scheduler and application must be running for the export to progress.
4.  When the export is complete, click **Download Pre-Build** to save the `.zip` file.

Only the newest prebuild archive is retained for each portal. Older prebuild archives are deleted after the new archive has been created and verified. Use **Delete Prebuild Exports** to delete the portal's saved archives without starting a new export. This does not delete DNN's export job history or export directories.

**Important:** Export preparation changes live portal workflow and version data: it publishes the latest page versions and removes older versions, including drafts, and associated workflow logs. Back up the portal before exporting if you need to retain these.

---

## How to Import a Prebuild

Importing a prebuild can sometimes be a two-step process, as it may require configuration changes to your DNN environment.

1.  Navigate to the Persona Bar and go to **Rocket > Tools**.
2.  Click on the **Import Prebuild** option.

3.  **Important First Step - Configuration Check:** The import tool will first check if your `web.config` file needs to be updated for compatibility with the prebuild.
    *   If changes are required, the tool will apply them and then **automatically restart the Application Pool**.
    *   You must wait for the site to come back online after the restart.

4.  **Second Step - The Actual Import:** After the site has restarted (or if no configuration changes were needed), you must navigate back to **Rocket > Tools** and click **Import Prebuild** again.

5.  This time, you will be prompted to select the prebuild `.zip` file you wish to import (e.g., `prebuild0_PREBUILD_W3.zip`).

6.  Keep the window open until the upload completes. The import then runs on the DNN scheduler; you may close the window and return to **Import Prebuild** to check an active job. The application and scheduler must be running.

The import deletes existing portal content before restoring it. Back up the destination portal first. If an import is interrupted or fails after changes begin, it is blocked rather than automatically restarted: inspect the portal and DNN import job before taking further action. Import job records are retained in `DNNrocketTemp`. Uploaded archives and extracted packages from failed or blocked imports may remain on disk for diagnosis.
