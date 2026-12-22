#nullable enable
using System.Collections.Generic;
using System.Text.Json;

namespace Tushonka.Cleaner.External;

/// <summary>원작 설정에 붙이는 한국어 이름과 설명("모드|절|키" → [이름, 설명], "모드|절" → [분류 제목]). 원작이 이름을 바꾸면 그 항목만 원문으로 보인다.</summary>
public sealed class ExternalTexts(Dictionary<string, string[]> texts)
{
    public static ExternalTexts Korean { get; } =
        new(JsonSerializer.Deserialize<Dictionary<string, string[]>>(ExternalJson.Resource("external-texts-ko.json"), ExternalJson.Options) ?? []);

    public IReadOnlyCollection<string> Keys => texts.Keys;

    public ExternalSetting Apply(ExternalMod mod, ExternalSetting setting)
    {
        if (texts.TryGetValue(mod.Id + "|" + setting.Section, out var section)) setting = setting with { SectionName = section[0] };
        return texts.TryGetValue(mod.Id + "|" + setting.Section + "|" + setting.Key, out var text) ? setting with { Name = text[0], Description = text[1] } : setting;
    }
}
