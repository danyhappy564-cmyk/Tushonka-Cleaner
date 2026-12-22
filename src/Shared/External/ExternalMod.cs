#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tushonka.Cleaner.External;

/// <summary>관리 페이지에서 조정할 수 있는 다른 제작자의 모드 하나. 코드는 넣지 않고, 설치돼 있을 때 그 모드의 설정만 다룬다.</summary>
public sealed record ExternalMod
{
    public string Id { get; init; } = "";
    public string[] Guids { get; init; } = [];
    public string Name { get; init; } = "";
    public string Author { get; init; } = "";
    public string Url { get; init; } = "";
    public string ConfigFile { get; init; } = "";
    public int Order { get; init; }

    /// <summary>같이 들어 있는 목록(external-mods.json). 모드를 더하려면 그 파일에 한 줄을 넣는다.</summary>
    public static IReadOnlyList<ExternalMod> All { get; } = ParseList(ExternalJson.Resource("external-mods.json"));

    public static IReadOnlyList<ExternalMod> ParseList(string json)
    {
        var mods = JsonSerializer.Deserialize<ExternalMod[]>(json, ExternalJson.Options) ?? [];
        var twice = mods.Select(m => m.Id).Concat(mods.SelectMany(m => m.Guids)).GroupBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (twice != null) throw new InvalidDataException("external-mods.json: duplicate " + twice.Key);
        return mods.OrderBy(m => m.Order).ToArray();
    }
}

public enum ExternalState
{
    NotInstalled,
    /// <summary>파일은 있는데 게임이 불러오지 않음(버전이 안 맞거나 필요한 모드가 없음).</summary>
    InstalledNotLoaded,
    /// <summary>게임이 켜져 있어 바로 적용됨.</summary>
    Live,
    /// <summary>게임이 꺼져 있어 설정 파일에 쓰고 다음에 켤 때 적용됨.</summary>
    Offline,
}

/// <summary>설정 하나. 값은 BepInEx가 설정 파일에 적는 글 그대로다.</summary>
public sealed record ExternalSetting
{
    public string Section { get; init; } = "";
    /// <summary>화면에 보이는 분류 제목. 비어 있으면 <see cref="Section"/>을 그대로 보인다.</summary>
    public string SectionName { get; init; } = "";
    public string Key { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    /// <summary>bool, int, float, list, text</summary>
    public string Kind { get; init; } = "text";
    public string Value { get; init; } = "";
    public string Default { get; init; } = "";
    public double? Min { get; init; }
    public double? Max { get; init; }
    public string[] Options { get; init; } = [];
    public bool Advanced { get; init; }
    public bool ReadOnly { get; init; }
    /// <summary>원작이 F12에 직접 그리는 항목이라 웹에서는 값만 보여 준다.</summary>
    public bool F12Only { get; init; }

    /// <summary>적을 값으로 다듬는다. 숫자는 범위 안으로 맞추고, 형식이 틀리면 FormatException.</summary>
    public string Normalize(string value)
    {
        value = value.Trim();
        switch (Kind)
        {
            case "bool":
                return bool.TryParse(value, out var b) ? (b ? "true" : "false") : throw new FormatException("expected true/false");
            case "int":
                if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var i)) throw new FormatException("expected a whole number");
                return ((long)Math.Clamp(i, Min ?? int.MinValue, Max ?? int.MaxValue)).ToString(CultureInfo.InvariantCulture);
            case "float":
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) || !double.IsFinite(f)) throw new FormatException("expected a number");
                return Math.Clamp(f, Min ?? double.MinValue, Max ?? double.MaxValue).ToString(CultureInfo.InvariantCulture);
            case "list":
                return Options.Contains(value) ? value : throw new FormatException("not one of the choices");
            default:
                return value.Any(char.IsControl) ? throw new FormatException("one line only") : value;
        }
    }
}

/// <summary>페이지에 보내는 모드 하나의 상태. 게임과 서버가 같은 모양으로 답한다.</summary>
public sealed record ExternalReport(ExternalMod Mod, ExternalState State, string Version, IReadOnlyList<ExternalSetting> Settings)
{
    public static string ToJson(IEnumerable<ExternalReport> reports, bool korean) => JsonSerializer.Serialize(reports.Select(r => new
    {
        r.Mod.Id,
        r.Mod.Name,
        r.Mod.Author,
        r.Mod.Url,
        r.Version,
        r.State,
        Settings = korean ? r.Settings.Select(s => ExternalTexts.Korean.Apply(r.Mod, s)) : r.Settings,
    }), ExternalJson.Options);
}

/// <summary>
/// 게임이 켜졌을 때 저장해 두는 원작 설정 목록(BepInEx/RamCleaner/external/모드.json).
/// 설정 파일에는 고급·숨김 표시와 이름표가 없어서, 게임이 꺼졌을 때 서버가 이것을 함께 본다.
/// </summary>
public sealed record ExternalSnapshot
{
    public string Version { get; init; } = "";
    public ExternalSetting[] Settings { get; init; } = [];

    public string ToJson() => JsonSerializer.Serialize(this, ExternalJson.Options);
    public static ExternalSnapshot? FromJson(string json) => JsonSerializer.Deserialize<ExternalSnapshot>(json, ExternalJson.Options);
}

internal static class ExternalJson
{
    internal static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    internal static string Resource(string name)
    {
        using var stream = typeof(ExternalJson).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded");
        return new StreamReader(stream).ReadToEnd();
    }
}
