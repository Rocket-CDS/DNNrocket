$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$code = Get-Content -Raw (Join-Path $root 'RocketTools\API\DirectoryPrebuildExport.cs')
$stubs = @'
namespace DNNrocketAPI {
    public class FakeRecord { public int ItemID; public int ParentItemId; }
    public class RocketInterface {
        public string ProviderType, Assembly, NameSpaceClass;
        public bool Exists;
        public bool IsProvider(string type) { return ProviderType == type; }
    }
    public class DNNrocketController {
        public System.Collections.Generic.List<FakeRecord> GetList(int portal, int module, string type, string filter = "", string lang = "", string order = "", int limit = 0, int page = 0, int size = 0, int count = 0, string table = "DNNrocket") { throw new System.Exception("Database access forbidden"); }
    }
}
namespace DNNrocketAPI.Components {
	public static class PortalUtils {
		public static string HomeDNNrocketDirectoryMapPath(int id) { throw new System.Exception("Ambient access is forbidden"); }
		public static string TempDirectoryMapPath(int id) { throw new System.Exception("Ambient access is forbidden"); }
	}
}
public static class FakeDirectoryExport {
	public static int Portal;
	public static string SystemKey;
	public static bool Fail;
	public static System.Collections.Generic.List<string> GetAllRecordTypes(int portal, string key) {
		Portal = portal; SystemKey = key;
		return new System.Collections.Generic.List<string> { "article" };
	}
	public static void Verify(int portal, string key, string dir, System.Collections.Generic.List<string> types) {
		if (!System.IO.File.Exists(System.IO.Path.Combine(dir, "record.xml"))) throw new System.Exception("missing data");
	}
	public static void DoXmlExport(int portal, string key, string dir, System.Collections.Generic.List<string> types) {
		if (Fail) throw new System.InvalidOperationException("serialization failure");
		if (portal != Portal || key != SystemKey || types.Count != 1) throw new System.Exception("wrong context");
		System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "record.xml"), portal + ":" + key);
	}
	public static void TestProviders() {
		var providers = new System.Collections.Generic.List<DNNrocketAPI.RocketInterface> { new DNNrocketAPI.RocketInterface { ProviderType = "scheduler" } };
		if (RocketTools.API.DirectoryPrebuildExport.HasSupportedProvider(providers, "rocketuserficheapi")) throw new System.Exception("Wrapper without provider was not skipped");
		var provider = new DNNrocketAPI.RocketInterface { ProviderType = "exportmodule", Exists = true, Assembly = "RocketDirectoryAPI", NameSpaceClass = "RocketDirectoryAPI.API.StartConnect" };
		providers.Add(provider);
		if (!RocketTools.API.DirectoryPrebuildExport.HasSupportedProvider(providers, "rocketdirectoryapi")) throw new System.Exception("Supported provider not detected");
		provider.Assembly = "UnsupportedDirectory";
		try { RocketTools.API.DirectoryPrebuildExport.HasSupportedProvider(providers, "catalog"); throw new System.Exception("Unsupported provider accepted"); } catch (System.InvalidOperationException) { }
		provider.Assembly = "RocketDirectoryAPI"; provider.Exists = false;
		try { RocketTools.API.DirectoryPrebuildExport.HasSupportedProvider(providers, "catalog"); throw new System.Exception("Unavailable provider accepted"); } catch (System.InvalidOperationException) { }
	}
}
'@
$compiled = Add-Type -PassThru -TypeDefinition ($code + "`n" + $stubs) -ReferencedAssemblies @('System.IO.Compression', 'System.IO.Compression.FileSystem')
$testRoot = Join-Path $PSScriptRoot ('directory-export-test-' + [Guid]::NewGuid().ToString('N'))
try {
	$portal = Join-Path $testRoot 'portal'
	$scratch = Join-Path $testRoot 'scratch'
	$destination = Join-Path $testRoot 'destination'
	foreach ($path in @($scratch, $destination, (Join-Path $portal 'catalog\images'), (Join-Path $portal 'catalog\docs'))) { [IO.Directory]::CreateDirectory($path) | Out-Null }
	[IO.File]::WriteAllText((Join-Path $portal 'catalog\images\img.txt'), 'image')
	[IO.File]::WriteAllText((Join-Path $portal 'catalog\docs\doc.txt'), 'document')
	$type = $compiled | Where-Object { $_.FullName -eq 'RocketTools.API.DirectoryPrebuildExport' }
	[FakeDirectoryExport]::TestProviders()
	$method = $type.GetMethod('ExportCore', [Reflection.BindingFlags]'Static,NonPublic')
	$verify = [Delegate]::CreateDelegate([Action[int,string,string,System.Collections.Generic.List[string]]], [FakeDirectoryExport].GetMethod("Verify"))
	$method.Invoke($null, @([int]17, 'catalog', [string]$destination, [string]$portal, [string]$scratch, [FakeDirectoryExport], $verify)) | Out-Null
	if ([FakeDirectoryExport]::Portal -ne 17 -or [FakeDirectoryExport]::SystemKey -ne 'catalog') { throw 'Incorrect explicit portal/system context' }
	foreach ($entry in @(@('exportdata_catalog.zip','record.xml','17:catalog'), @('exportimg_catalog.zip','img.txt','image'), @('exportdoc_catalog.zip','doc.txt','document'))) {
		$zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $destination $entry[0]))
		try {
			$item = $zip.GetEntry($entry[1]); if ($null -eq $item) { throw "Missing $($entry[1])" }
			$reader = New-Object IO.StreamReader($item.Open()); try { $actual = $reader.ReadToEnd() } finally { $reader.Dispose() }
			if ($actual -cne $entry[2]) { throw "Wrong archive content: $actual" }
		} finally { $zip.Dispose() }
	}
	if (@(Get-ChildItem $scratch).Count -ne 0) { throw 'Scratch directory not cleaned' }
	try { $method.Invoke($null, @([int]17, '..\escape', [string]$destination, [string]$portal, [string]$scratch, [FakeDirectoryExport], $verify)); throw 'Unsafe system key accepted' } catch { if ($_.Exception.ToString() -notlike '*Invalid directory system key*') { throw } }
	[FakeDirectoryExport]::Fail = $true
	try { $method.Invoke($null, @([int]17, 'other', [string]$destination, [string]$portal, [string]$scratch, [FakeDirectoryExport], $verify)); throw 'Provider failure swallowed' } catch { if ($_.Exception.ToString() -notlike '*serialization failure*') { throw } }
	if (@(Get-ChildItem $scratch).Count -ne 0) { throw 'Scratch directory not cleaned after failure' }
	Write-Output 'PASS: explicit portal directory export, archive contents, path validation, failure and cleanup'
} finally { if (Test-Path $testRoot) { Remove-Item -Recurse -Force $testRoot } }
