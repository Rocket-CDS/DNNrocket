# DNNrocket v1.8.9.0

## Dependencies

##### RocketRazorEngine.dll & System.Drawing.Common.dll
- RocketRazorEngine.dll is referenced from RocketEndInstall\_external by RocketAPI and related projects.
- The RocketCDS install and upgrade manifests remove the legacy `bin\RazorEngine.dll` through DNN's cleanup component. Ensure no DNN component or extension still depends on that assembly before installing. The cleanup runs on a new install or an upgrade from a version earlier than 1.10.0; an existing 1.10.0 installation requires a repair install or a newer package version.
- System.Drawing.Common.dll, required. .Net core does not support drawing yet.  This must be copied local from the reference properties, so the release build can put it in the install zip.


### Create .Net Standard System Project
https://github.com/Rocket-CDS/RocketSystemProjectTemplate
### Create .Net Standard Plugin Project
https://github.com/Rocket-CDS/RocketPluginProjectTemplate
### Create .Net Standard Wrapper Project
https://github.com/Rocket-CDS/RocketSystemWrapTemplate
### Rename Project Templates
https://github.com/Rocket-CDS/RenameProj

## Build Installation Package

Install and use DNNpackager https://github.com/leedavi/DNNpackager

All assemblies are copied to the '$(ProjectDir)..\bin\' folder when a project is compiled.  
When DNNpackager.exe is used to open "..\DNNpackager.dnnpack" in 'release' config, an DNNrocket Insall zip package is created in '\\DNNrocket\\Installation' folder.  

**Right click on the DNNpackager.dnnpack file in VS and select Open With..**

## Razor render safety

The shared Razor processor permits at most 25 simultaneously nested renders per thread. Further nesting returns status `01` with `ERROR: Razor template recursion detected` and the template's content-hash key, and writes the error to the system log. Depth is restored in `finally`, including failed renders and scheduler execution. This bounds cyclic `RenderTemplate` includes; fix the include cycle rather than increasing the limit. Sequential partial renders do not consume additional nesting depth.

## Release Version Control
DNNrocket is made of multiple projects that can be updated independantly.
Each project version can be different to the release version.  
The release version is in "DNNpackages.dnnpack" and "DNNrocketAPI.dnn" files and should be updated for all occurences in these files.  
Finding which assembly versions should be in a release can be found in GitHub, by looking at the version tag.  The tag will be the same as the release version.  

**DNNpackages.dnnpack changes**
```
  <!-- To build install file use "Solution Directory" -->
	<version>1.0.14</version>
```
**DNNrocketAPI.dnn changes**
```
	<package name="RocketSystem" type="Library" version="1.0.14">
		....
	<package name="RocketPortal" type="Library" version="1.0.14">
		....
	<package name="RocketAppTheme" type="Library" version="1.0.14">
```

