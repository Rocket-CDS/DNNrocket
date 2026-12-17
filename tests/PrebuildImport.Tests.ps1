$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw (Join-Path $root 'RocketTools\API\PrebuildImportJobs.cs')
$stubs = @'
using System;
using System.IO;
using System.IO.Compression;
using System.Data.SqlClient;
using System.Text;
using System.Linq;
using System.Xml.Linq;
using DNNrocketAPI;
using DNNrocketAPI.Components;
using Dnn.ExportImport.Components.Common;
using Dnn.ExportImport.Components.Controllers;
using Dnn.ExportImport.Components.Dto;
using DotNetNuke.Services.Scheduling;
namespace DNNrocketAPI {
	public class DNNrocketController {
		public static string Table;
		static string Sql(string text) { return text.Replace("{databaseOwner}[{objectQualifier}DNNrocketTemp]", Table); }
		public string ExecSql(string text) { using (var c = new SqlConnection(@"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Initial Catalog=master")) { c.Open(); using (var cmd = new SqlCommand(Sql(text), c)) return Convert.ToString(cmd.ExecuteScalar()); } }
		public string ExecSqlXml(string text) { using (var c = new SqlConnection(@"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Initial Catalog=master")) { c.Open(); using (var cmd = new SqlCommand(Sql(text), c)) using (var r = cmd.ExecuteXmlReader()) { var sb = new StringBuilder(); r.MoveToContent(); while (!r.EOF) { var s = r.ReadOuterXml(); if (s.Length == 0) break; sb.Append(s); } return sb.ToString(); } } }
	}
}
namespace DNNrocketAPI.Components {
	public static class PortalUtils { public static string Root; public static string TempDirectoryMapPath(int id) { var p = Path.Combine(Root, "portal" + id); Directory.CreateDirectory(p); return p; } }
	public static class DNNrocketUtils { public static string MapPath(string p) { return Path.Combine(PortalUtils.Root, Path.GetFileName(p)); } public static string GetCurrentCulture() { return "en-US"; } }
	public static class LogUtils { public static void LogException(Exception e) {} }
	public static class SchedulerUtils { public static bool WithApplicationLock(string name, Action action) { action(); return true; } }
}
namespace DotNetNuke.Entities.Users {
	public class UserInfo { public bool IsAdmin = true, IsSuperUser = false; }
	public static class UserController { public static UserInfo GetUserById(int portal, int user) { return new UserInfo(); } }
}
namespace DotNetNuke.Services.Scheduling {
	public enum SchedulerMode { DISABLED, ENABLED }
	public class ScheduleHistoryItem { public bool Succeeded; public void AddLogNote(string s) {} }
	public class SchedulerClient { public ScheduleHistoryItem ScheduleHistoryItem; public virtual void DoWork() {} public void Errored(ref Exception e) {} }
	public class ScheduleItem { public string TypeFullName, TimeLapseMeasurement, RetryTimeLapseMeasurement, AttachToEvent, ObjectDependencies, FriendlyName; public int TimeLapse, RetryTimeLapse, RetainHistoryNum; public bool CatchUpEnabled, Enabled; }
	public class SchedulingProvider { public static SchedulerMode SchedulerMode = SchedulerMode.ENABLED; public static bool Enabled = true; public static SchedulingProvider Instance() { return new SchedulingProvider(); } public ScheduleItem GetSchedule(string a, string b) { return new ScheduleItem { Enabled = true }; } public void AddSchedule(ScheduleItem item) {} }
}
namespace Dnn.ExportImport.Components.Common { public enum JobStatus { Submitted, InProgress, Successful, Failed, Cancelled } }
namespace Dnn.ExportImport.Components.Dto { public class ImportExportSummary {} }
namespace Dnn.ExportImport.Components.Controllers {
	public class ImportController { public static bool Valid = true; public bool VerifyImportPackage(string p, Dnn.ExportImport.Components.Dto.ImportExportSummary s, out string error) { error = "bad package"; return Valid; } }
}
public class FakeDnnJob { public Dnn.ExportImport.Components.Common.JobStatus JobStatus; public string Directory; }
public class DnnSiteExportImportHelper {
	public static FakeDnnJob Job;
	public static int Starts;
	public int ImportWebsite(int portal, int user, string package) { Starts++; Job = new FakeDnnJob { Directory = package, JobStatus = Dnn.ExportImport.Components.Common.JobStatus.Submitted }; return 777; }
	public FakeDnnJob GetJobStatus(int id) { return Job; }
}
namespace RocketTools.API {
	public class StartConnect {
		public static int Prepared, Completed;
		public static bool ThrowPrepare, ThrowComplete;
		public static void PreparePortalForImport(int portal) { Prepared++; if (ThrowPrepare) throw new Exception("prepare failure"); }
		public void CompletePortalImport(int portal, int user, FakeDnnJob job) { if (System.Threading.Thread.CurrentThread.CurrentCulture.Name != "en-US") throw new Exception("wrong import culture"); Completed++; if (ThrowComplete) throw new Exception("finish failure"); }
	}
	public static class ImportTests {
		static void Check(bool value, string message) { if (!value) throw new Exception(message); }
		static string Upload(int portal) {
			var file = Path.Combine(DNNrocketAPI.Components.PortalUtils.TempDirectoryMapPath(portal), Guid.NewGuid().ToString("N"));
			using (var zip = System.IO.Compression.ZipFile.Open(file, System.IO.Compression.ZipArchiveMode.Create)) zip.CreateEntry("manifest.xml");
			return file;
		}
		public static void Run() {
			var job = PrebuildImportJobs.Enqueue(21, 7, Upload(21));
			Check(job.State == 0 && job.UserId == 7 && job.Culture == "en-US" && PrebuildImportJobs.Get(22, job.Id) == null, "queue, culture or portal isolation failed");
			Check(PrebuildImportJobs.FormatStatus(0, "") == "queued" && PrebuildImportJobs.FormatStatus(4, "") == "true" && PrebuildImportJobs.FormatStatus(-1, "blocked") == "false: blocked", "status failed");
			PrebuildImportJobs.Run();
			job = PrebuildImportJobs.Get(21, job.Id);
			Check(job.State == 2 && job.DnnJobId == 777 && StartConnect.Prepared == 1 && DnnSiteExportImportHelper.Starts == 1, "DNN import was not queued once");
			PrebuildImportJobs.Run();
			Check(PrebuildImportJobs.Get(21, job.Id).State == 2 && DnnSiteExportImportHelper.Starts == 1, "pending job ran twice");
			DnnSiteExportImportHelper.Job.JobStatus = Dnn.ExportImport.Components.Common.JobStatus.Successful;
			PrebuildImportJobs.Run();
			Check(PrebuildImportJobs.Get(21, job.Id).State == 4 && StartConnect.Completed == 1, "completion failed");
			Check(!File.Exists(Path.Combine(DNNrocketAPI.Components.PortalUtils.TempDirectoryMapPath(21), job.FileName)), "uploaded archive was not deleted");
			try { PrebuildImportJobs.Acknowledge(22, job.Id); throw new Exception("cross-portal acknowledgement succeeded"); } catch (SqlException) {}
			PrebuildImportJobs.Acknowledge(21, job.Id);
			Check(PrebuildImportJobs.GetLatest(21).Acknowledged == 1 && PrebuildImportJobs.GetLatest(21).State == 4, "completion acknowledgement not saved");
			Dnn.ExportImport.Components.Controllers.ImportController.Valid = false;
			var invalid = PrebuildImportJobs.Enqueue(22, 7, Upload(22));
			PrebuildImportJobs.Run();
			Check(PrebuildImportJobs.Get(22, invalid.Id).State == 5 && StartConnect.Prepared == 1, "invalid package changed portal");
			Dnn.ExportImport.Components.Controllers.ImportController.Valid = true;
			StartConnect.ThrowPrepare = true;
			var failed = PrebuildImportJobs.Enqueue(23, 7, Upload(23));
			PrebuildImportJobs.Run();
			Check(PrebuildImportJobs.Get(23, failed.Id).State == -1, "destructive failure not blocked");
			StartConnect.ThrowPrepare = false;
			PrebuildImportJobs.Run();
			Check(StartConnect.Prepared == 2 && DnnSiteExportImportHelper.Starts == 1, "blocked job retried");
			try { PrebuildImportJobs.Enqueue(23, 7, Upload(23)); throw new Exception("blocked job permitted another import"); } catch (InvalidOperationException ex) { Check(ex.InnerException is SqlException, "missing queue error"); }
			var dnnFailed = PrebuildImportJobs.Enqueue(24, 7, Upload(24));
			PrebuildImportJobs.Run();
			DnnSiteExportImportHelper.Job.JobStatus = Dnn.ExportImport.Components.Common.JobStatus.Failed;
			PrebuildImportJobs.Run();
			Check(PrebuildImportJobs.Get(24, dnnFailed.Id).State == -1, "DNN failure did not block partial import");
			var interrupted = PrebuildImportJobs.Enqueue(25, 7, Upload(25));
			var db = new DNNrocketAPI.DNNrocketController();
			db.ExecSql("UPDATE {databaseOwner}[{objectQualifier}DNNrocketTemp] SET SortOrder=3 WHERE ItemId=" + interrupted.Id);
			PrebuildImportJobs.Run();
			Check(PrebuildImportJobs.Get(25, interrupted.Id).State == -1, "interrupted completion not blocked");
			db.ExecSql("INSERT INTO {databaseOwner}[{objectQualifier}DNNrocketTemp] (PortalId,UserId,TypeCode,SortOrder) VALUES (26,7,'ROCKETPREBUILDJOB',2)");
			try { PrebuildImportJobs.Enqueue(26, 7, Upload(26)); throw new Exception("active export permitted import"); } catch (InvalidOperationException ex) { Check(ex.InnerException is SqlException, "missing queue error"); }
		}
	}
}
'@
$namespaceStart = $source.IndexOf('namespace RocketTools.API')
if ($namespaceStart -lt 0) { throw 'Cannot find import queue namespace' }
Add-Type -TypeDefinition ($stubs + "`n" + $source.Substring($namespaceStart)) -ReferencedAssemblies @('System.Data', 'System.Xml', 'System.Xml.Linq', 'System.Core', 'System.IO.Compression', 'System.IO.Compression.FileSystem')
$conn = New-Object System.Data.SqlClient.SqlConnection 'Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Initial Catalog=master'
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('prebuild-import-test-' + [Guid]::NewGuid().ToString('N'))
try {
	$conn.Open()
	$table = '##PrebuildImportTest' + [Guid]::NewGuid().ToString('N')
	$cmd = $conn.CreateCommand()
	$cmd.CommandText = "CREATE TABLE $table (ItemId int IDENTITY PRIMARY KEY, PortalId int, UserId int NOT NULL, TypeCode nvarchar(50), SortOrder int, XrefItemId int, ParentItemId int, GUIDKey nvarchar(250), Lang nvarchar(50), TextData nvarchar(max), ModifiedDate datetime)"
	$cmd.ExecuteNonQuery() | Out-Null
	[DNNrocketAPI.DNNrocketController]::Table = $table
	[DNNrocketAPI.Components.PortalUtils]::Root = $testRoot
	[RocketTools.API.ImportTests]::Run()
	Write-Output 'PASS: import queue, DNN staging, completion, invalid package and blocked interruption'
} finally {
	$conn.Dispose()
	if (Test-Path -LiteralPath $testRoot) { Remove-Item -LiteralPath $testRoot -Recurse -Force }
}
