using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using DNNrocketAPI;
using DNNrocketAPI.Components;
using Dnn.ExportImport.Components.Common;
using Dnn.ExportImport.Components.Controllers;
using Dnn.ExportImport.Components.Dto;
using DotNetNuke.Services.Scheduling;

namespace RocketTools.API
{
    internal sealed class PrebuildImportJob
    {
        public int Id, PortalId, UserId, State, DnnJobId, Acknowledged;
        public string FileName, Error, Culture;
    }

    internal static class PrebuildImportJobs
    {
        private const string Table = "{databaseOwner}[{objectQualifier}DNNrocketTemp]";
        private const string JobType = "ROCKETPREBUILDIMPORT";
        private static readonly DNNrocketController Db = new DNNrocketController();
        private static string Quote(string value) { return "N'" + (value ?? "").Replace("'", "''") + "'"; }
        private static PrebuildImportJob Read(string where)
        {
            var xml = Db.ExecSqlXml("SELECT TOP (1) ItemId AS Id, PortalId, UserId, SortOrder AS State, ISNULL(XrefItemId,0) DnnJobId, ISNULL(ParentItemId,0) Acknowledged, ISNULL(GUIDKey,'') FileName, ISNULL(TextData,'') Error, ISNULL(Lang,'') Culture FROM " + Table + " WHERE TypeCode=" + Quote(JobType) + " AND " + where + " ORDER BY ItemId DESC FOR XML RAW");
            if (String.IsNullOrEmpty(xml)) return null;
            var row = XElement.Parse(xml);
            return new PrebuildImportJob { Id = (int)row.Attribute("Id"), PortalId = (int)row.Attribute("PortalId"), UserId = (int)row.Attribute("UserId"), State = (int)row.Attribute("State"), DnnJobId = (int)row.Attribute("DnnJobId"), Acknowledged = (int)row.Attribute("Acknowledged"), FileName = (string)row.Attribute("FileName"), Error = (string)row.Attribute("Error"), Culture = (string)row.Attribute("Culture") };
        }
        public static PrebuildImportJob Get(int portalId, int id) { return Read("PortalId=" + portalId + " AND ItemId=" + id); }
        public static PrebuildImportJob GetActive(int portalId) { return Read("PortalId=" + portalId + " AND SortOrder IN (-1,0,1,2,3)"); }
        public static PrebuildImportJob GetLatest(int portalId) { return Read("PortalId=" + portalId); }
        public static void Acknowledge(int portalId, int id)
        {
            Db.ExecSql("UPDATE " + Table + " SET ParentItemId=1 WHERE TypeCode=" + Quote(JobType) + " AND PortalId=" + portalId + " AND ItemId=" + id + " AND SortOrder=4; IF @@ROWCOUNT <> 1 THROW 50000, 'Completed prebuild import not found.', 1;");
        }
        public static string FormatStatus(int state, string error)
        {
            if (state == -1 || state == 5) return "false: " + error;
            if (state == 4) return "true";
            if (state == 0) return "queued";
            if (state >= 1 && state <= 3) return "running";
            return "false: Unknown import status.";
        }
        public static PrebuildImportJob Enqueue(int portalId, int userId, string upload)
        {
            var name = "prebuild-import-" + Guid.NewGuid().ToString("N") + ".zip";
            var staged = Path.Combine(PortalUtils.TempDirectoryMapPath(portalId), name);
            File.Move(upload, staged);
            string id;
            try
            {
                id = Db.ExecSql(@"SET XACT_ABORT ON; BEGIN TRANSACTION;
                DECLARE @id int, @lockResult int;
                EXEC @lockResult = sp_getapplock @Resource=" + Quote("RocketPrebuildEnqueue:" + portalId) + @", @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
                IF @lockResult < 0 THROW 50000, 'Could not acquire prebuild queue lock.', 1;
                IF EXISTS (SELECT 1 FROM " + Table + @" WHERE TypeCode IN ('ROCKETPREBUILDJOB','ROCKETPREBUILDIMPORT') AND PortalId=" + portalId + @" AND SortOrder IN (-1,0,1,2,3)) THROW 50000, 'A prebuild import or export is active or blocked for this portal.', 1;
                INSERT INTO " + Table + @" (TypeCode,PortalId,UserId,SortOrder,GUIDKey,Lang,ModifiedDate) VALUES (" + Quote(JobType) + "," + portalId + "," + userId + ",0," + Quote(name) + "," + Quote(DNNrocketUtils.GetCurrentCulture()) + @",GETUTCDATE());
                SET @id=SCOPE_IDENTITY(); COMMIT; SELECT @id;");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Could not confirm the import was queued. Check import status before retrying. Uploaded file retained at " + staged + ". " + ex.Message, ex);
            }
            var job = Get(portalId, Convert.ToInt32(id));
            if (job == null) throw new InvalidOperationException("The queued prebuild import could not be found. Uploaded file: " + staged);
            return job;
        }
        private static void Update(int id, string changes) { Db.ExecSql("UPDATE " + Table + " SET " + changes + ", ModifiedDate=GETUTCDATE() WHERE TypeCode=" + Quote(JobType) + " AND ItemId=" + id + "; IF @@ROWCOUNT <> 1 THROW 50000, 'Prebuild import job not found.', 1;"); }
        public static void Run()
        {
            Db.ExecSql("UPDATE " + Table + " SET SortOrder=-1, TextData=N'Interrupted during import preparation or completion. The portal may be partially restored; inspect the portal and DNN import jobs before resolving this blocked job.', ModifiedDate=GETUTCDATE() WHERE TypeCode=" + Quote(JobType) + " AND SortOrder IN (1,3)");
            var rows = Db.ExecSqlXml("SELECT ItemId AS Id,PortalId FROM " + Table + " WHERE TypeCode=" + Quote(JobType) + " AND SortOrder IN (0,2) ORDER BY ItemId FOR XML RAW");
            if (String.IsNullOrEmpty(rows)) return;
            foreach (var row in XElement.Parse("<root>" + rows + "</root>").Elements().ToList())
            {
                var job = Get((int)row.Attribute("PortalId"), (int)row.Attribute("Id"));
                var destructive = false;
                var settled = false;
                var originalCulture = System.Threading.Thread.CurrentThread.CurrentCulture;
                try
                {
                    System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(job.Culture);
                    if (job.State == 0)
                    {
                        var user = DotNetNuke.Entities.Users.UserController.GetUserById(job.PortalId, job.UserId);
                        if (user == null || (!user.IsAdmin && !user.IsSuperUser)) throw new InvalidOperationException("The initiating user is no longer a portal administrator.");
                        Update(job.Id, "SortOrder=1");
                        var upload = Path.Combine(PortalUtils.TempDirectoryMapPath(job.PortalId), Path.GetFileName(job.FileName));
                        if (!File.Exists(upload)) throw new FileNotFoundException("Uploaded prebuild archive not found.", upload);
                        var package = "RocketPrebuildImport_" + job.Id;
                        var folder = DNNrocketUtils.MapPath("/App_Data/ExportImport/" + package);
                        if (Directory.Exists(folder)) throw new IOException("Import package directory already exists: " + folder);
                        Directory.CreateDirectory(folder);
                        ZipFile.ExtractToDirectory(upload, folder);
                        string error;
                        if (!new ImportController().VerifyImportPackage(package, new ImportExportSummary(), out error)) throw new InvalidOperationException("Invalid import package: " + error);
                        destructive = true;
                        StartConnect.PreparePortalForImport(job.PortalId);
                        var dnnId = new DnnSiteExportImportHelper().ImportWebsite(job.PortalId, job.UserId, package);
                        if (dnnId <= 0) throw new InvalidOperationException("DNN did not return an import job ID.");
                        job.DnnJobId = dnnId;
                        Update(job.Id, "SortOrder=2, XrefItemId=" + dnnId);
                        continue;
                    }
                    var dnn = new DnnSiteExportImportHelper().GetJobStatus(job.DnnJobId);
                    if (dnn == null) throw new InvalidOperationException("DNN import job not found: " + job.DnnJobId);
                    if (dnn.JobStatus == JobStatus.Submitted || dnn.JobStatus == JobStatus.InProgress) continue;
                    settled = dnn.JobStatus == JobStatus.Successful || dnn.JobStatus == JobStatus.Failed || dnn.JobStatus == JobStatus.Cancelled;
                    if (!settled) throw new InvalidOperationException("Unknown DNN import status: " + dnn.JobStatus);
                    if (dnn.JobStatus != JobStatus.Successful) throw new InvalidOperationException("DNN import job " + job.DnnJobId + " ended with status " + dnn.JobStatus + ". The portal may be partially restored.");
                    if (dnn.Directory != "RocketPrebuildImport_" + job.Id) throw new InvalidOperationException("Unexpected DNN import package directory.");
                    Update(job.Id, "SortOrder=3");
                    destructive = true;
                    new StartConnect().CompletePortalImport(job.PortalId, job.UserId, dnn);
                    File.Delete(Path.Combine(PortalUtils.TempDirectoryMapPath(job.PortalId), Path.GetFileName(job.FileName)));
                    Update(job.Id, "SortOrder=4, TextData=NULL");
                }
                catch (Exception ex)
                {
                    LogUtils.LogException(ex);
                    var uncertain = destructive || job.State == 2;
                    var message = uncertain ? "Import failed or its state is uncertain. The portal may be partially restored. Inspect DNN job " + job.DnnJobId + " before resolving this blocked job. " + ex.Message : ex.Message;
                    Update(job.Id, "SortOrder=" + (uncertain ? "-1" : "5") + ", TextData=" + Quote(message));
                }
                finally
                {
                    System.Threading.Thread.CurrentThread.CurrentCulture = originalCulture;
                }
            }
        }
    }

    public class PrebuildImportScheduler : SchedulerClient
    {
        private const string TypeName = "RocketTools.API.PrebuildImportScheduler,RocketTools";
        public PrebuildImportScheduler(ScheduleHistoryItem history) { ScheduleHistoryItem = history; }
        public static string AvailabilityError()
        {
            if (SchedulingProvider.SchedulerMode == SchedulerMode.DISABLED || !SchedulingProvider.Enabled) return "DNN scheduling is disabled. This import remains queued or in progress.";
            var schedule = SchedulingProvider.Instance().GetSchedule(TypeName, "");
            if (schedule == null || !schedule.Enabled) return "Rocket Prebuild Import schedule is missing or disabled. This import remains queued or in progress.";
            return null;
        }
        public static void EnsureInstalled()
        {
            if (SchedulingProvider.SchedulerMode == SchedulerMode.DISABLED || !SchedulingProvider.Enabled) throw new InvalidOperationException("DNN scheduling is disabled. Enable the DNN scheduler before starting an import.");
            if (!SchedulerUtils.WithApplicationLock("RocketPrebuildScheduleInstall", delegate {
                var provider = SchedulingProvider.Instance();
                var schedule = provider.GetSchedule(TypeName, "");
                if (schedule == null)
                {
                    schedule = new ScheduleItem { TypeFullName = TypeName, TimeLapse = 1, TimeLapseMeasurement = "m", RetryTimeLapse = 1, RetryTimeLapseMeasurement = "m", RetainHistoryNum = 10, AttachToEvent = "", CatchUpEnabled = true, Enabled = true, ObjectDependencies = "", FriendlyName = "Rocket Prebuild Import" };
                    provider.AddSchedule(schedule);
                    schedule = provider.GetSchedule(TypeName, "");
                }
                if (schedule == null || !schedule.Enabled) throw new InvalidOperationException("The Rocket prebuild import scheduler is not installed or is disabled.");
            })) throw new InvalidOperationException("Prebuild scheduler setup is in progress. Please retry.");
        }
        public override void DoWork()
        {
            try
            {
                SchedulerUtils.WithApplicationLock("RocketPrebuildWorker", PrebuildImportJobs.Run);
                ScheduleHistoryItem.Succeeded = true;
            }
            catch (Exception ex)
            {
                ScheduleHistoryItem.Succeeded = false;
                ScheduleHistoryItem.AddLogNote(ex.ToString());
                Errored(ref ex);
                LogUtils.LogException(ex);
            }
        }
    }
}
