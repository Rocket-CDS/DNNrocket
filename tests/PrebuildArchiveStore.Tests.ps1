$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$code = Get-Content -Raw (Join-Path $root 'RocketTools\API\PrebuildArchiveStore.cs')
$tests = @'
public static class PrebuildArchiveStoreTests
{
	static void Check(bool condition, string message) { if (!condition) throw new System.Exception(message); }
	static void Write(string dir, string name) { System.IO.File.WriteAllText(System.IO.Path.Combine(dir, name), "test"); }
	static bool Exists(string dir, string name) { return System.IO.File.Exists(System.IO.Path.Combine(dir, name)); }
	static void Throws<T>(System.Action action) where T : System.Exception
	{
		try { action(); } catch (T) { return; }
		throw new System.Exception("Expected " + typeof(T).Name);
	}
	public static void Run(string root)
	{
		string portal = System.IO.Path.Combine(root, "portal");
		string other = System.IO.Path.Combine(root, "other-portal");
		string nested = System.IO.Path.Combine(portal, "nested");
		System.IO.Directory.CreateDirectory(nested);
		System.IO.Directory.CreateDirectory(other);
		Write(portal, "DNN_Prebuild_old");
		Write(portal, "dnn_prebuild_old.zip");
		Write(portal, "DNN_Prebuild_partial.partial");
		Write(portal, "DNN_Prebuild_notes.txt");
		Write(portal, "unrelated.zip");
		Write(other, "DNN_Prebuild_other");
		Write(nested, "DNN_Prebuild_nested");
		Write(portal, "DNN_Prebuild_corrupt");
		Throws<System.IO.InvalidDataException>(() => RocketTools.API.PrebuildArchiveStore.DeleteArchives(portal, "DNN_Prebuild_corrupt"));
		Throws<System.IO.FileNotFoundException>(() => RocketTools.API.PrebuildArchiveStore.DeleteArchives(portal, "DNN_Prebuild_missing"));
		Throws<System.ArgumentException>(() => RocketTools.API.PrebuildArchiveStore.DeleteArchives(portal, "..\\DNN_Prebuild_escape"));
		Throws<System.IO.DirectoryNotFoundException>(() => RocketTools.API.PrebuildArchiveStore.DeleteArchives(System.IO.Path.Combine(root, "missing"), "DNN_Prebuild_new"));
		Check(Exists(portal, "DNN_Prebuild_old") && Exists(portal, "dnn_prebuild_old.zip"), "Old archives lost after invalid replacement");
		string current = System.IO.Path.Combine(portal, "DNN_Prebuild_new_job_123");
		using (var zip = System.IO.Compression.ZipFile.Open(current, System.IO.Compression.ZipArchiveMode.Create))
		{
			var entry = zip.CreateEntry("export.xml");
			using (var writer = new System.IO.StreamWriter(entry.Open())) writer.Write("export");
		}
		RocketTools.API.PrebuildArchiveStore.DeleteArchives(portal, "DNN_Prebuild_new_job_123");
		Check(System.IO.File.Exists(current), "New archive removed");
		Check(!Exists(portal, "DNN_Prebuild_old") && !Exists(portal, "dnn_prebuild_old.zip") && !Exists(portal, "DNN_Prebuild_corrupt"), "Previous archives retained");
		Check(Exists(portal, "DNN_Prebuild_partial.partial") && Exists(portal, "DNN_Prebuild_notes.txt") && Exists(portal, "unrelated.zip"), "Unrelated files removed");
		Check(Exists(other, "DNN_Prebuild_other") && Exists(nested, "DNN_Prebuild_nested"), "Files outside portal archive directory removed");
		Write(portal, "DNN_Prebuild_locked.zip");
		using (var held = new System.IO.FileStream(System.IO.Path.Combine(portal, "DNN_Prebuild_locked.zip"), System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.None))
		{
			Throws<System.IO.IOException>(() => RocketTools.API.PrebuildArchiveStore.DeleteArchives(portal, "DNN_Prebuild_new_job_123"));
			Check(System.IO.File.Exists(current), "New archive removed after cleanup failure");
		}
		RocketTools.API.PrebuildArchiveStore.DeleteArchives(portal);
		Check(!System.IO.File.Exists(current) && !Exists(portal, "DNN_Prebuild_locked.zip"), "Manual deletion failed");
		Check(Exists(portal, "unrelated.zip") && Exists(portal, "DNN_Prebuild_partial.partial") && Exists(other, "DNN_Prebuild_other"), "Manual deletion removed unrelated files");
		RocketTools.API.PrebuildArchiveStore.DeleteArchives(System.IO.Path.Combine(root, "missing"));
	}
}
'@
Add-Type -TypeDefinition ($code + "`n" + $tests) -ReferencedAssemblies @('System.IO.Compression', 'System.IO.Compression.FileSystem')
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('prebuild-archive-test-' + [Guid]::NewGuid().ToString('N'))
try {
	[PrebuildArchiveStoreTests]::Run($testRoot)
	Write-Output 'PASS: portal archive retention, validation, cleanup errors, and manual deletion'
} finally {
	if (Test-Path -LiteralPath $testRoot) {
		Get-ChildItem -LiteralPath $testRoot -Recurse -File | Remove-Item -Force
		Get-ChildItem -LiteralPath $testRoot -Recurse -Directory | Sort-Object { $_.FullName.Length } -Descending | Remove-Item -Force
		Remove-Item -LiteralPath $testRoot -Force
	}
}
