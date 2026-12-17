using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using DNNrocketAPI;
using DNNrocketAPI.Components;

namespace RocketTools.API
{
    internal static class DirectoryPrebuildImport
    {
        internal static void Import(int portalId, string systemKey, string folder, RocketInterface provider)
        {
            if (!Regex.IsMatch(systemKey ?? "", @"^[A-Za-z0-9_-]+$"))
                throw new InvalidOperationException("Invalid directory system key.");
            var data = Path.Combine(folder, "exportdata_" + systemKey + ".zip");
            var images = Path.Combine(folder, "exportimg_" + systemKey + ".zip");
            var docs = Path.Combine(folder, "exportdoc_" + systemKey + ".zip");
            if (!File.Exists(data) && !File.Exists(images) && !File.Exists(docs)) return;
            if (!provider.Exists || !String.Equals(provider.Assembly, "RocketDirectoryAPI", StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(provider.NameSpaceClass, "RocketDirectoryAPI.API.StartConnect", StringComparison.Ordinal))
                throw new InvalidOperationException("Unsupported or unavailable directory import provider for " + systemKey + ".");
            var type = Type.GetType("RocketDirectoryAPI.Components.ImportUtils, RocketDirectoryAPI", false);
            ImportCore(portalId, systemKey, data, images, docs, type);
        }
        internal static void ImportCore(int portalId, string systemKey, string data, string images, string docs, Type type)
        {
            if (type == null) throw new InvalidOperationException("RocketDirectoryAPI import implementation is unavailable.");
            var importData = type.GetMethod("ImportData", new[] { typeof(int), typeof(string), typeof(string), typeof(string) });
            var importImages = type.GetMethod("ImportImgs", new[] { typeof(int), typeof(string), typeof(string), typeof(string), typeof(Dictionary<string, int>) });
            var importDocs = type.GetMethod("ImportDocs", new[] { typeof(int), typeof(string), typeof(string), typeof(string) });
            if (importData == null || importImages == null || importDocs == null)
                throw new InvalidOperationException("Incompatible RocketDirectoryAPI import implementation.");
            try
            {
                var map = (Dictionary<string, int>)importData.Invoke(null, new object[] { portalId, systemKey, data, systemKey });
                var culture = DNNrocketAPI.Components.DNNrocketUtils.GetCurrentCulture();
                importImages.Invoke(null, new object[] { portalId, culture, systemKey, images, map });
                importDocs.Invoke(null, new object[] { portalId, culture, systemKey, docs });
            }
            catch (TargetInvocationException ex)
            {
                throw new InvalidOperationException("Directory import failed for " + systemKey + ": " + (ex.InnerException ?? ex).Message, ex.InnerException ?? ex);
            }
        }
    }
}
