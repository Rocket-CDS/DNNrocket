$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$code = Get-Content -Raw (Join-Path $root 'RocketTools\API\DirectoryPrebuildImport.cs')
$stubs = @'
namespace DNNrocketAPI.Components {
	public class RocketInterface { public bool Exists; public string Assembly, NameSpaceClass; }
	public static class DNNrocketUtils { public static string GetCurrentCulture() { return "fr-FR"; } }
}
namespace DNNrocketAPI { public class Placeholder {} }
public static class FakeDirectoryImport {
	public static int Portal;
	public static string Key, Culture, Data, Images, Docs;
	public static bool Fail;
	public static System.Collections.Generic.Dictionary<string,int> ImportData(int portal, string key, string file, string original) {
		if (Fail) throw new System.InvalidOperationException("import failure");
		Portal = portal; Key = key; Data = file;
		if (original != key) throw new System.Exception("wrong original key");
		return new System.Collections.Generic.Dictionary<string,int> { { "old", 2 } };
	}
	public static void ImportImgs(int portal, string culture, string key, string file, System.Collections.Generic.Dictionary<string,int> map) {
		if (portal != Portal || key != Key || map["old"] != 2) throw new System.Exception("wrong image context");
		Culture = culture; Images = file;
	}
	public static void ImportDocs(int portal, string culture, string key, string file) {
		if (portal != Portal || culture != Culture || key != Key) throw new System.Exception("wrong document context");
		Docs = file;
	}
}
'@
$compiled = Add-Type -PassThru -TypeDefinition ($code + "`n" + $stubs)
$type = $compiled | Where-Object { $_.FullName -eq 'RocketTools.API.DirectoryPrebuildImport' }
$core = $type.GetMethod('ImportCore', [Reflection.BindingFlags]'Static,NonPublic')
$core.Invoke($null, @([int]17, 'catalog', 'data.zip', 'images.zip', 'docs.zip', [FakeDirectoryImport])) | Out-Null
if ([FakeDirectoryImport]::Portal -ne 17 -or [FakeDirectoryImport]::Key -ne 'catalog' -or [FakeDirectoryImport]::Culture -ne 'fr-FR' -or [FakeDirectoryImport]::Data -ne 'data.zip' -or [FakeDirectoryImport]::Images -ne 'images.zip' -or [FakeDirectoryImport]::Docs -ne 'docs.zip') { throw 'Incorrect import context or paths' }
[FakeDirectoryImport]::Fail = $true
try { $core.Invoke($null, @([int]17, 'catalog', 'data.zip', 'images.zip', 'docs.zip', [FakeDirectoryImport])); throw 'Import failure swallowed' } catch { if ($_.Exception.ToString() -notlike '*Directory import failed for catalog: import failure*') { throw } }
try { $core.Invoke($null, @([int]17, 'catalog', 'data.zip', 'images.zip', 'docs.zip', $null)); throw 'Missing provider accepted' } catch { if ($_.Exception.ToString() -notlike '*implementation is unavailable*') { throw } }
Write-Output 'PASS: directory import uses explicit portal, culture and archive paths; failures propagate'
