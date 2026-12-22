using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Tushonka.Cleaner.External;

namespace Tushonka.Cleaner.Server.External;

/// <summary>
/// BepInEx 설정 파일(.cfg)을 읽고 한 줄만 고친다. 파일 하나 안에 줄바꿈 두 종류가 섞이므로(여러 줄 설명의 안쪽은 \n)
/// 줄 목록이 아니라 글 전체를 다뤄, 고친 줄 말고는 한 글자도 바꾸지 않는다.
/// </summary>
public static partial class BepInExCfg
{
    [GeneratedRegex(@"^From (\S+) to (\S+)$")]
    private static partial Regex Range();

    public static IReadOnlyList<ExternalSetting> Parse(string text)
    {
        var settings = new List<ExternalSetting>();
        string section = "", type = "", standard = "";
        string? choices = null;
        double? min = null, max = null;
        var flags = false;
        var description = new StringBuilder();
        foreach (var (start, end) in Lines(text))
        {
            var line = Clean(text, start, end);
            if (line.StartsWith("##"))
            {
                if (description.Length > 0) description.Append('\n');
                description.Append(line[2..].Trim());
            }
            else if (line.StartsWith('#'))
            {
                var cut = line.IndexOf(':');
                var (name, value) = cut < 0 ? (line[1..].Trim(), "") : (line[1..cut].Trim(), line[(cut + 1)..].Trim());
                if (name == "Setting type") type = value;
                else if (name == "Default value") standard = value;
                else if (name == "Acceptable values") choices = value;
                else if (name == "Acceptable value range" && Range().Match(value) is { Success: true } m) (min, max) = (Number(m.Groups[1].Value), Number(m.Groups[2].Value));
                else if (name.StartsWith("Multiple values can be set")) flags = true;
            }
            else if (IsSection(line))
            {
                section = line[1..^1];
                Reset();
            }
            else if (line.IndexOf('=') is >= 0 and var eq)
            {
                var (key, value) = (line[..eq].Trim(), line[(eq + 1)..].Trim());
                // 쉼표가 든 값은 주석만 보고 나눌 수 없다. 지금 값과 기본값이 나눈 목록에 있을 때만 고르기로 보인다.
                var options = choices is null || flags ? [] : choices.Split(',').Select(c => c.Trim()).ToArray();
                if (!options.Contains(value) || !options.Contains(standard)) options = [];
                settings.Add(new ExternalSetting
                {
                    Section = section, Key = key, Name = key, Description = description.ToString(), Value = value, Default = standard, Options = options,
                    Kind = options.Length > 0 ? "list" : type switch
                    {
                        "Boolean" => "bool",
                        "Int32" or "Int16" or "Byte" => "int",
                        "Single" or "Double" or "Decimal" => "float",
                        _ => "text",
                    },
                    Min = min, Max = max,
                });
                Reset();
            }
            else if (line.Length == 0)
            {
                Reset(); // 파일 머리말처럼 설정에 붙지 않은 설명
            }
        }

        return settings;

        void Reset()
        {
            (type, standard, choices, min, max, flags) = ("", "", null, null, null, false);
            description.Clear();
        }
    }

    /// <summary>한 항목의 값만 바꾼 글. 그 항목이 없으면 KeyNotFoundException.</summary>
    public static string Replace(string text, string section, string key, string value)
    {
        var current = "";
        (int Start, int End)? target = null;
        foreach (var (start, end) in Lines(text))
        {
            var line = Clean(text, start, end);
            if (line.StartsWith('#')) continue;
            if (IsSection(line)) current = line[1..^1];
            else if (current == section && line.IndexOf('=') is >= 0 and var eq && line[..eq].Trim() == key) target = (start, end); // 같은 줄이 둘이면 BepInEx는 마지막 것을 쓴다
        }

        return target is { } t ? text[..t.Start] + key + " = " + value + text[t.End..] : throw new KeyNotFoundException(section + "|" + key);
    }

    private static double? Number(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;

    private static bool IsSection(string line) => line.StartsWith('[') && line.EndsWith(']');

    private static string Clean(string text, int start, int end) => text[start..end].Trim().TrimStart('\uFEFF');

    /// <summary>줄마다 (시작, 줄바꿈 앞 끝).</summary>
    private static IEnumerable<(int Start, int End)> Lines(string text)
    {
        for (var start = 0; start < text.Length;)
        {
            var next = text.IndexOf('\n', start);
            var end = next < 0 ? text.Length : next;
            yield return (start, end > start && text[end - 1] == '\r' ? end - 1 : end);
            start = next < 0 ? text.Length : next + 1;
        }
    }
}
