using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using DNNrocketAPI;
using DNNrocketAPI.Components;
using DotNetNuke.Services.Scheduling;
using Dnn.ExportImport.Components.Entities;
using Dnn.ExportImport.Components.Common;
using Simplisity;

namespace RocketTools.API
{
    internal sealed class PrebuildExportJob
    {
        public int Id, PortalId, UserId, State, DnnJobId;
        public string FileName, Error;
    }

    internal static class PrebuildExportJobs
    {
        private const string Table = "{databaseOwner}[{objectQualifier}DNNrocketTemp]";
        private const string JobType = "ROCKETPREBUILDJOB";
        private static readonly DNNrocketController Db = new DNNrocketController();
        private static string Quote(string value) { return "N'" + (value ?? "").Replace("'", "''") + "'"; }
        private static PrebuildExportJob Read(string where)
        {
            var xml = Db.ExecSqlXml("SELECT TOP (1) ItemId AS Id, PortalId, UserId, SortOrder AS State, ISNULL(XrefItemId,0) DnnJobId, ISNULL(GUIDKey,'') FileName, ISNULL(TextData,'') Error FROM " + Table + " WHERE TypeCode=" + Quote(JobType) + " AND " + where + " ORDER BY ItemId DESC FOR XML RAW");
            if (String.IsNullOrEmpty(xml)) return null;
            var row = XElement.Parse(xml);
            return new PrebuildExportJob { Id = (int)row.Attribute("Id"), PortalId = (int)row.Attribute("PortalId"), UserId = (int)row.Attribute("UserId"), State = (int)row.Attribute("State"), DnnJobId = (int)row.Attribute("DnnJobId"), FileName = (string)row.Attribute("FileName"), Error = (string)row.Attribute("Error") };
        }
        public static PrebuildExportJob Get(int portalId, int id) { return Read("PortalId=" + portalId + " AND ItemId=" + id); }
        public static PrebuildExportJob GetActive(int portalId) { return Read("PortalId=" + portalId + " AND SortOrder IN (-1,0,1,2,3)"); }
        public static PrebuildExportJob GetLatest(int portalId) { return Read("PortalId=" + portalId); }
        public static PrebuildExportJob GetLatestCompleted(int portalId) { return Read("PortalId=" + portalId + " AND SortOrder=4"); }
        public static string ArchivePath(PrebuildExportJob job) { return Path.Combine(PortalUtils.TempDirectoryMapPath(job.PortalId), "PreBuilds", Path.GetFileName(job.FileName)); }
        public static PrebuildExportJob Enqueue(int portalId, int userId)
        {
            var id = Db.ExecSql(@"SET XACT_ABORT ON; BEGIN TRANSACTION;
                DECLARE @id int, @lockResult int;
                EXEC @lockResult = sp_getapplock @Resource=" + Quote("RocketPrebuildEnqueue:" + portalId) + @", @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000;
                IF @lockResult < 0 THROW 50000, 'Could not acquire prebuild export queue lock.', 1;
                IF EXISTS (SELECT 1 FROM " + Table + @" WHERE TypeCode='ROCKETPREBUILDIMPORT' AND PortalId=" + portalId + @" AND SortOrder IN (-1,0,1,2,3)) THROW 50000, 'A prebuild import is active or blocked for this portal.', 1;
                SELECT TOP (1) @id=ItemId FROM " + Table + @" WHERE TypeCode=" + Quote(JobType) + " AND PortalId=" + portalId + @" AND SortOrder IN (-1,0,1,2,3) ORDER BY ItemId DESC;
                IF @id IS NULL BEGIN INSERT INTO " + Table + @" (TypeCode,PortalId,UserId,SortOrder,ModifiedDate) VALUES (" + Quote(JobType) + "," + portalId + "," + userId + @",0,GETUTCDATE()); SET @id=SCOPE_IDENTITY(); END
                COMMIT; SELECT @id;");
            var job = Get(portalId, Convert.ToInt32(id));
            if (job == null) throw new InvalidOperationException("The queued prebuild export could not be found.");
            return job;
        }
        public static void Update(int id, string changes) { Db.ExecSql("UPDATE " + Table + " SET " + changes + ", ModifiedDate=GETUTCDATE() WHERE TypeCode=" + Quote(JobType) + " AND ItemId=" + id + "; IF @@ROWCOUNT <> 1 THROW 50000, 'Prebuild export job not found.', 1;"); }
        public static void Fail(int id, string message) { Update(id, "SortOrder=5, TextData=" + Quote(message)); }
        public static void Run()
        {
            // A previous worker lost its SQL session during a non-idempotent step. Never requeue a possibly running DNN job.
            Db.ExecSql("UPDATE " + Table + " SET SortOrder=-1, TextData=N'Interrupted while starting; inspect DNN export jobs before resolving this blocked job.', ModifiedDate=GETUTCDATE() WHERE TypeCode=" + Quote(JobType) + " AND SortOrder=1");
            Db.ExecSql("UPDATE " + Table + " SET SortOrder=5, TextData=N'Interrupted while creating or replacing archives; inspect the prebuild directory.', ModifiedDate=GETUTCDATE() WHERE TypeCode=" + Quote(JobType) + " AND SortOrder=3");
            var rows = Db.ExecSqlXml("SELECT ItemId AS Id,PortalId FROM " + Table + " WHERE TypeCode=" + Quote(JobType) + " AND SortOrder IN (0,2) ORDER BY ItemId FOR XML RAW");
            if (String.IsNullOrEmpty(rows)) return;
            foreach (var row in XElement.Parse("<root>" + rows + "</root>").Elements().ToList())
            {
                var job = Get((int)row.Attribute("PortalId"), (int)row.Attribute("Id"));
                var starting = false;
                var dnnSettled = false;
                try
                {
                    if (job.State == 0)
                    {
                        var user = DotNetNuke.Entities.Users.UserController.GetUserById(job.PortalId, job.UserId);
                        if (user == null || (!user.IsAdmin && !user.IsSuperUser))
                            throw new InvalidOperationException("The initiating user is no longer a portal administrator.");
                        Update(job.Id, "SortOrder=1");
                        StartConnect.RemoveWorkflowFromPortal(job.PortalId);
                        starting = true;
                        var dnnId = new DnnSiteExportImportHelper().ExportWebsite(job.PortalId, job.UserId, "Rocket PreBuild Export", "Full website backup");
                        if (dnnId <= 0) throw new InvalidOperationException("DNN did not return an export job ID.");
                        job.DnnJobId = dnnId;
                        Update(job.Id, "SortOrder=2, XrefItemId=" + dnnId);
                        continue;
                    }
                    var dnn = new DnnSiteExportImportHelper().GetJobStatus(job.DnnJobId);
                    if (dnn == null) throw new InvalidOperationException("DNN export job not found: " + job.DnnJobId);
                    if (dnn.JobStatus == JobStatus.Submitted || dnn.JobStatus == JobStatus.InProgress) continue;
                    dnnSettled = dnn.JobStatus == JobStatus.Successful || dnn.JobStatus == JobStatus.Failed || dnn.JobStatus == JobStatus.Cancelled;
                    if (!dnnSettled) throw new InvalidOperationException("Unknown DNN export status: " + dnn.JobStatus);
                    if (dnn.JobStatus != JobStatus.Successful) throw new InvalidOperationException("DNN export job " + job.DnnJobId + " ended with status " + dnn.JobStatus + ".");
                    var initiatingUser = DotNetNuke.Entities.Users.UserController.GetUserById(job.PortalId, job.UserId);
                    if (initiatingUser == null || (!initiatingUser.IsAdmin && !initiatingUser.IsSuperUser))
                        throw new InvalidOperationException("The initiating user is no longer a portal administrator.");
                    Update(job.Id, "SortOrder=3");
                    if (String.IsNullOrEmpty(dnn.Directory) || Path.GetFileName(dnn.Directory) != dnn.Directory) throw new InvalidOperationException("Invalid DNN export directory.");
                    var source = DNNrocketUtils.MapPath("/App_Data/ExportImport/" + dnn.Directory);
                    StartConnect.ExportExtraData(job.PortalId, job.UserId, dnn.Directory);
                    var portal = DotNetNuke.Entities.Portals.PortalController.Instance.GetPortal(job.PortalId);
                    if (portal == null) throw new InvalidOperationException("Portal no longer exists.");
                    var portalName = GeneralUtils.SanitizeFileName(portal.PortalName.Trim().Replace(".", "_").Replace(" ", "_"));
                    if (portalName.Length > 200) portalName = portalName.Substring(0, 200);
                    job.FileName = "DNN_Prebuild_" + portalName + "_job_" + job.Id;
                    var target = ArchivePath(job);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    var partial = target + ".partial";
                    if (File.Exists(partial)) File.Delete(partial);
                    ZipFile.CreateFromDirectory(source, partial);
                    File.Move(partial, target);
                    try
                    {
                        PrebuildArchiveStore.DeleteArchives(Path.GetDirectoryName(target), job.FileName);
                    }
                    catch (Exception ex)
                    {
                        throw new IOException("New prebuild archive was created, but previous archives could not be removed. New archive: " + target, ex);
                    }
                    Update(job.Id, "SortOrder=4, GUIDKey=" + Quote(job.FileName) + ", TextData=NULL");
                }
                catch (Exception ex)
                {
                    LogUtils.LogException(ex);
                    // Starting may have submitted a DNN job even if its ID could not be persisted.
                    if (starting || (job.State == 2 && !dnnSettled))
                        Update(job.Id, "SortOrder=-1, TextData=" + Quote("DNN export status is uncertain: " + ex.Message + ". Inspect DNN job " + job.DnnJobId + " before resolving this blocked job."));
                    else Fail(job.Id, ex.Message);
                }
            }
        }
    }

    public class PrebuildExportScheduler : SchedulerClient
    {
        private const string TypeName = "RocketTools.API.PrebuildExportScheduler,RocketTools";
        public PrebuildExportScheduler(ScheduleHistoryItem history) { ScheduleHistoryItem = history; }
        public static string AvailabilityError()
        {
            var provider = SchedulingProvider.Instance();
            var globalEnabled = SchedulingProvider.SchedulerMode != SchedulerMode.DISABLED && SchedulingProvider.Enabled;
            if (!globalEnabled) return PrebuildExportStatus.SchedulerError(false, false, false);
            var schedule = provider.GetSchedule(TypeName, "");
            return PrebuildExportStatus.SchedulerError(true, schedule != null, schedule != null && schedule.Enabled);
        }
        public static void EnsureInstalled()
        {
            if (SchedulingProvider.SchedulerMode == SchedulerMode.DISABLED || !SchedulingProvider.Enabled)
                throw new InvalidOperationException("DNN scheduling is disabled. Enable the DNN scheduler before starting an export.");
            if (!SchedulerUtils.WithApplicationLock("RocketPrebuildScheduleInstall", delegate {
                var provider = SchedulingProvider.Instance();
                var schedule = provider.GetSchedule(TypeName, "");
                if (schedule == null)
                {
                    schedule = new ScheduleItem { TypeFullName = TypeName, TimeLapse = 1, TimeLapseMeasurement = "m", RetryTimeLapse = 1, RetryTimeLapseMeasurement = "m", RetainHistoryNum = 10, AttachToEvent = "", CatchUpEnabled = true, Enabled = true, ObjectDependencies = "", FriendlyName = "Rocket Prebuild Export" };
                    provider.AddSchedule(schedule);
                    schedule = provider.GetSchedule(TypeName, "");
                }
                if (schedule == null || !schedule.Enabled) throw new InvalidOperationException("The Rocket prebuild scheduler is not installed or is disabled.");
            })) throw new InvalidOperationException("Prebuild scheduler setup is in progress. Please retry.");
        }
        public override void DoWork()
        {
            try
            {
                SchedulerUtils.WithApplicationLock("RocketPrebuildWorker", PrebuildExportJobs.Run);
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
