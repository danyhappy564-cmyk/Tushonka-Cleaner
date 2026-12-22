#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Tushonka.Cleaner.External;

/// <summary>plugins 폴더의 DLL이 어떤 BepInEx 모드인지 파일만 읽어 알아낸다(실행하지 않음).</summary>
public static class PluginScan
{
    // 파일이 그대로면 다시 열지 않는다.
    private static readonly ConcurrentDictionary<(string Path, long Time, long Size), (string Guid, string Version)[]> Cache = new();

    /// <summary>모드 ID(대소문자 무시) → 버전.</summary>
    public static Dictionary<string, string> Installed(string pluginsFolder)
    {
        var found = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(pluginsFolder)) return found;
        foreach (var file in new DirectoryInfo(pluginsFolder).EnumerateFiles("*.dll", SearchOption.AllDirectories))
        {
            foreach (var (guid, version) in Cache.GetOrAdd((file.FullName, file.LastWriteTimeUtc.Ticks, file.Length), key => Read(key.Path)))
            {
                found[guid] = version;
            }
        }

        return found;
    }

    private static (string Guid, string Version)[] Read(string path)
    {
        try
        {
            using var pe = new PEReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            if (!pe.HasMetadata) return [];
            var meta = pe.GetMetadataReader();
            return meta.TypeDefinitions
                .SelectMany(t => meta.GetTypeDefinition(t).GetCustomAttributes())
                .Select(a => meta.GetCustomAttribute(a))
                .Where(a => IsPluginAttribute(meta, a))
                .Select(a => Arguments(meta.GetBlobReader(a.Value)))
                .Where(p => p.Guid.Length > 0)
                .ToArray();
        }
        catch (Exception ex) when (ex is BadImageFormatException or IOException or UnauthorizedAccessException)
        {
            return []; // .NET DLL이 아니거나 읽을 수 없음
        }
    }

    private static bool IsPluginAttribute(MetadataReader meta, CustomAttribute attribute)
    {
        if (attribute.Constructor.Kind != HandleKind.MemberReference) return false;
        var parent = meta.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
        return parent.Kind == HandleKind.TypeReference && meta.StringComparer.Equals(meta.GetTypeReference((TypeReferenceHandle)parent).Name, "BepInPlugin");
    }

    // BepInPlugin(string GUID, string Name, string Version)
    private static (string Guid, string Version) Arguments(BlobReader blob)
    {
        if (blob.ReadUInt16() != 1) return ("", "");
        var guid = blob.ReadSerializedString();
        blob.ReadSerializedString();
        return (guid ?? "", blob.ReadSerializedString() ?? "");
    }
}
