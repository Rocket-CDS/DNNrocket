using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text.RegularExpressions;
using DNNrocketAPI;
using DNNrocketAPI.Components;

namespace RocketTools.API
{
    // Calls only the directory module's data serialization methods, never its HTTP command dispatcher.
    internal static class DirectoryPrebuildExport
    {
        internal static bool HasSupportedProvider(IEnumerable<RocketInterface> providers, string systemKey)
        {
            var found = false;
            foreach (var provider in providers)
            {
                if (!provider.IsProvider("exportmodule")) continue;
                if (!provider.Exists ||
                    !String.Equals(provider.Assembly, "RocketDirectoryAPI", StringComparison.OrdinalIgnoreCase) ||
                    !String.Equals(provider.NameSpaceClass, "RocketDirectoryAPI.API.StartConnect", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Unsupported or unavailable directory export provider for " + systemKey);
                }
                found = true;
            }
            return found;
        }

        internal static void Export(int portalId, string systemKey, string destination)
        {
            var db = new DNNrocketController();
            var settings = db.GetList(portalId, -1, "PLSETTINGS", " and R1.GUIDKey = 'PLSETTINGS' ");
            if (settings.Count != 1)
                throw new InvalidOperationException("Expected exactly one PLSETTINGS record for portal " + portalId + ".");
            var type = Type.GetType("RocketDirectoryAPI.Components.ExportUtils, RocketDirectoryAPI", false);
            ExportCore(portalId, systemKey, destination, PortalUtils.HomeDNNrocketDirectoryMapPath(portalId),
                PortalUtils.TempDirectoryMapPath(portalId), type, VerifyXmlFiles);
        }
        internal static void ExportCore(int portalId, string systemKey, string destination, string portalRoot, string tempRoot, Type type,
            Action<int, string, string, List<string>> verify)
        {
            if (!Regex.IsMatch(systemKey ?? "", @"^[A-Za-z0-9_-]+$"))
                throw new InvalidOperationException("Invalid directory system key.");
            if (type == null) throw new InvalidOperationException("RocketDirectoryAPI export implementation is unavailable.");
            var getTypes = type.GetMethod("GetAllRecordTypes", new[] { typeof(int), typeof(string) });
            var exportXml = type.GetMethod("DoXmlExport", new[] { typeof(int), typeof(string), typeof(string), typeof(List<string>) });
            if (getTypes == null || exportXml == null) throw new InvalidOperationException("Incompatible RocketDirectoryAPI export implementation.");
            var root = Path.Combine(portalRoot, systemKey);
            var stage = Path.Combine(tempRoot, "prebuild-directory-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(stage);
                var xmlDir = Path.Combine(stage, "xml");
                Directory.CreateDirectory(xmlDir);
                var types = (List<string>)getTypes.Invoke(null, new object[] { portalId, systemKey });
                if (types == null) throw new InvalidOperationException("Directory export returned no record types.");
                foreach (var recordType in types)
                {
                    if (String.IsNullOrEmpty(recordType) || Path.GetFileName(recordType) != recordType ||
                        recordType.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                        throw new InvalidOperationException("Invalid directory record type.");
                }
                exportXml.Invoke(null, new object[] { portalId, systemKey, xmlDir, types });
                verify(portalId, systemKey, xmlDir, types);
                ZipFile.CreateFromDirectory(xmlDir, Path.Combine(destination, "exportdata_" + systemKey + ".zip"));
                ArchiveFolder(Path.Combine(root, "images"), Path.Combine(stage, "empty-images"), Path.Combine(destination, "exportimg_" + systemKey + ".zip"));
                ArchiveFolder(Path.Combine(root, "docs"), Path.Combine(stage, "empty-docs"), Path.Combine(destination, "exportdoc_" + systemKey + ".zip"));
            }
            catch (TargetInvocationException ex)
            {
                throw new InvalidOperationException("Directory export failed for " + systemKey + ": " + (ex.InnerException ?? ex).Message, ex.InnerException ?? ex);
            }
            finally
            {
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
            }
        }
        private static void VerifyXmlFiles(int portalId, string systemKey, string directory, List<string> types)
        {
            var db = new DNNrocketController();
            var parents = new HashSet<int>();
            foreach (var type in types)
            {
                foreach (var record in db.GetList(portalId, -1, type, "", "", "", 0, 0, 0, 0, "RocketDirectoryAPI"))
                {
                    VerifyFile(directory, type + "_" + portalId + "_" + record.ItemID + ".xml");
                    parents.Add(record.ParentItemId);
                }
            }
            foreach (var parent in parents)
            {
                foreach (var type in new[] { "CATXREF", "PROPXREF" })
                {
                    foreach (var record in db.GetList(portalId, -1, type, " and r1.ParentItemId = " + parent + " ", "", "", 0, 0, 0, 0, "RocketDirectoryAPI"))
                        VerifyFile(directory, type + "_" + portalId + "_" + record.ItemID + ".xml");
                }
            }
            VerifyFile(directory, "TABXREF.xml");
            VerifyFile(directory, "PLSETTINGS.xml");
        }
        private static void VerifyFile(string directory, string name)
        {
            var file = new FileInfo(Path.Combine(directory, name));
            if (!file.Exists || file.Length == 0)
                throw new IOException("Directory export failed to write " + name + ".");
        }
        private static void ArchiveFolder(string source, string empty, string destination)
        {
            if (!Directory.Exists(source))
            {
                Directory.CreateDirectory(empty);
                source = empty;
            }
            ZipFile.CreateFromDirectory(source, destination);
        }
    }
}
