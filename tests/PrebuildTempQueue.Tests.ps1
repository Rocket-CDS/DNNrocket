$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw (Join-Path $root 'RocketTools\API\PrebuildExportJobs.cs')
$start = $source.IndexOf('    internal sealed class PrebuildExportJob')
$end = $source.IndexOf('        public static void Run()', $start)
if ($start -lt 0 -or $end -lt 0) { throw 'Cannot find the prebuild queue implementation' }
$queue = $source.Substring($start, $end - $start)
$prefix = @'
using System;
using System.IO;
using System.Data;
using System.Data.SqlClient;
using System.Xml;
using System.Xml.Linq;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
namespace DNNrocketAPI.Components {
	public static class PortalUtils { public static string TempDirectoryMapPath(int portalId) { return "temp"; } }
}
namespace DNNrocketAPI {
	public class DNNrocketController {
		public static string Table;
		private static string Sql(string command) { return command.Replace("{databaseOwner}[{objectQualifier}DNNrocketTemp]", Table); }
		public string ExecSql(string command) {
			using (var c = new SqlConnection(@"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Initial Catalog=master")) {
				c.Open(); using (var cmd = new SqlCommand(Sql(command), c)) { return Convert.ToString(cmd.ExecuteScalar()); }
			}
		}
		public string ExecSqlXml(string command) {
			using (var c = new SqlConnection(@"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Initial Catalog=master")) {
				c.Open(); using (var cmd = new SqlCommand(Sql(command), c)) using (var r = cmd.ExecuteXmlReader()) {
					var sb = new StringBuilder(); r.MoveToContent(); while (!r.EOF) { var s = r.ReadOuterXml(); if (s.Length == 0) break; sb.Append(s); } return sb.ToString();
				}
			}
		}
	}
}
namespace RocketTools.API {
	using DNNrocketAPI;
	using DNNrocketAPI.Components;
'@
$suffix = @'
	}
	public static class QueueTests {
		public static void Run() {
			const int portal = 1900000000;
			var ids = new int[24];
			Parallel.For(0, ids.Length, i => { ids[i] = PrebuildExportJobs.Enqueue(portal, 10).Id; });
			if (ids.Distinct().Count() != 1) throw new Exception("Concurrent enqueues created duplicate jobs.");
			var id = ids[0];
			var job = PrebuildExportJobs.Get(portal, id);
			if (job == null || job.State != 0 || job.UserId != 10 || job.DnnJobId != 0) throw new Exception("Queued job fields are incorrect.");
			if (PrebuildExportJobs.Get(portal + 1, id) != null) throw new Exception("Cross-portal lookup returned a job.");
			PrebuildExportJobs.Update(id, "SortOrder=2, XrefItemId=456");
			job = PrebuildExportJobs.GetActive(portal);
			if (job.State != 2 || job.DnnJobId != 456) throw new Exception("DNN job state did not persist.");
			PrebuildExportJobs.Update(id, "SortOrder=4, GUIDKey=N'archive', TextData=NULL");
			job = PrebuildExportJobs.GetLatestCompleted(portal);
			if (job == null || job.FileName != "archive") throw new Exception("Completed filename did not persist.");
			var second = PrebuildExportJobs.Enqueue(portal, 11);
			if (second.Id == id) throw new Exception("Completed job prevented a new export.");
			PrebuildExportJobs.Fail(second.Id, "failure with 'quotes' & text");
			job = PrebuildExportJobs.GetLatest(portal);
			if (job.State != 5 || job.Error != "failure with 'quotes' & text") throw new Exception("Failure text did not round-trip.");
			var blocked = PrebuildExportJobs.Enqueue(portal, 12);
			PrebuildExportJobs.Update(blocked.Id, "SortOrder=-1");
			if (PrebuildExportJobs.Enqueue(portal, 13).Id != blocked.Id) throw new Exception("Blocked job allowed another export.");
			try { PrebuildExportJobs.Update(-100, "SortOrder=1"); throw new Exception("Missing job update succeeded."); }
			catch (SqlException) { }
			new DNNrocketController().ExecSql("INSERT INTO {databaseOwner}[{objectQualifier}DNNrocketTemp] (PortalId,UserId,TypeCode,SortOrder) VALUES (" + (portal + 2) + ",10,'ROCKETPREBUILDIMPORT',2)");
			try { PrebuildExportJobs.Enqueue(portal + 2, 10); throw new Exception("Active import allowed an export."); }
			catch (SqlException) { }
		}
	}
}
'@
Add-Type -TypeDefinition ($prefix + "`n" + $queue + "`n" + $suffix) -ReferencedAssemblies @('System.Data', 'System.Xml', 'System.Xml.Linq', 'System.Core')
$conn = New-Object System.Data.SqlClient.SqlConnection 'Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Initial Catalog=master'
try {
	$conn.Open()
	$table = '##PrebuildQueueTest' + [Guid]::NewGuid().ToString('N')
	$cmd = $conn.CreateCommand()
	$cmd.CommandText = "CREATE TABLE $table (ItemId int IDENTITY PRIMARY KEY, PortalId int, UserId int NOT NULL, TypeCode nvarchar(50), SortOrder int, XrefItemId int, GUIDKey nvarchar(250), TextData nvarchar(max), ModifiedDate datetime)"
	$cmd.ExecuteNonQuery() | Out-Null
	[DNNrocketAPI.DNNrocketController]::Table = $table
	[RocketTools.API.QueueTests]::Run()
	$cmd.CommandText = "INSERT INTO $table (PortalId,UserId,TypeCode,SortOrder) VALUES (42,1,'ACTIONRETURN',0),(42,1,NULL,0); SELECT COUNT(*) FROM $table WHERE TypeCode IN ('ROCKETPREBUILDJOB','ROCKETPREBUILDIMPORT')"
	$jobCount = [int]$cmd.ExecuteScalar()
	$utils = Get-Content -Raw (Join-Path $root 'API\Components\DNNrocketUtils.cs')
	$cleanup = [regex]::Match($utils, 'objCtrl\.ExecSql\("(DELETE FROM \{databaseOwner\}\[\{objectQualifier\}DNNrocketTemp\][^"]+)"\);')
	if (-not $cleanup.Success) { throw 'Cannot find temporary-data cleanup SQL' }
	$cmd.CommandText = $cleanup.Groups[1].Value.Replace('{databaseOwner}[{objectQualifier}DNNrocketTemp]', $table)
	$cmd.ExecuteNonQuery() | Out-Null
	$cmd.CommandText = "SELECT COUNT(*) FROM $table"
	if ([int]$cmd.ExecuteScalar() -ne $jobCount) { throw 'Cleanup deleted export jobs or retained unrelated temporary records.' }
	Write-Output 'PASS: DNNrocketTemp queue concurrency, portal isolation, transitions, errors, blocked jobs and cleanup'
} finally { $conn.Dispose() }
