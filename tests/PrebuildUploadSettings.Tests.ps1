$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Get-Content -Raw (Join-Path $root 'RocketTools\API\PreBuildConnect.cs')
$start = $source.IndexOf('        public string SaveWebConfig()')
$end = $source.IndexOf('        #endregion', $start)
if ($start -lt 0 -or $end -lt 0) { throw 'Cannot find upload settings handler' }
$method = $source.Substring($start, $end - $start)
$method = $method.Replace('out var uploadSizeMB', 'out uploadSizeMB').Replace('out var uploadMB', 'out uploadMB')
$method = $method.Replace('if (UserUtils.IsSuperUser())', 'int uploadSizeMB, uploadMB; if (UserUtils.IsSuperUser())')
$prefix = @'
using System;
namespace DotNetNuke.Common { public static class Globals { public static string ApplicationMapPath; } }
namespace DNNrocketAPI.Components { public static class UserUtils { public static bool IsSuperUser() { return true; } } }
public static class RetryableAction { public static void Retry5TimesWith2SecondsDelay(Action action, string description) { action(); } }
public class FakePost { public string GetXmlProperty(string path) { return path == "genxml/textbox/maxuploadsizemb" ? "256" : "1"; } }
namespace RocketTools.API {
	using DotNetNuke.Common;
	using DNNrocketAPI.Components;
	public class FakeConnect {
		private FakePost _postInfo = new FakePost();
'@
$suffix = @'
	}
}
'@
Add-Type -TypeDefinition ($prefix + "`n" + $method + "`n" + $suffix) -ReferencedAssemblies @('System.Xml')
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('prebuild-settings-test-' + [Guid]::NewGuid().ToString('N'))
try {
	[IO.Directory]::CreateDirectory($testRoot) | Out-Null
	$config = Join-Path $testRoot 'web.config'
	[IO.File]::WriteAllText($config, '<configuration><system.web><httpRuntime maxRequestLength="100" executionTimeout="321" /></system.web><system.webServer><security><requestFiltering><requestLimits maxAllowedContentLength="100" /></requestFiltering></security></system.webServer></configuration>')
	[DotNetNuke.Common.Globals]::ApplicationMapPath = $testRoot
	[RocketTools.API.FakeConnect]::new().SaveWebConfig() | Out-Null
	[xml]$result = Get-Content -Raw $config
	if ($result.configuration.'system.web'.httpRuntime.maxRequestLength -ne '262144') { throw 'ASP.NET upload limit not saved' }
	if ($result.configuration.'system.web'.httpRuntime.executionTimeout -ne '321') { throw 'Existing execution timeout changed' }
	if ($result.configuration.'system.webServer'.security.requestFiltering.requestLimits.maxAllowedContentLength -ne '268435456') { throw 'IIS upload limit not saved' }
	Write-Output 'PASS: upload limits saved without changing execution timeout'
} finally {
	if (Test-Path -LiteralPath $config) { Remove-Item -LiteralPath $config -Force }
	if (Test-Path -LiteralPath $testRoot) { Remove-Item -LiteralPath $testRoot -Force }
}
