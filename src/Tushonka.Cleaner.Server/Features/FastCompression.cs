using System.IO.Compression;
using System.Reflection;
using System.Reflection.Emit;
using Tushonka.Cleaner.Server.Telemetry;
using HarmonyLib;
using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.Servers.Http;

namespace Tushonka.Cleaner.Server.Features;

/// <summary>
/// S9 — vanilla zlib-compresses every JSON response at <see cref="CompressionLevel.SmallestSize"/>,
/// zlib's slowest setting, over what is almost always a localhost or LAN connection.
/// <see cref="CompressionLevel.Fastest"/> costs several times less CPU for a few percent
/// more bytes that never leave the machine.
///
/// <para>Both <c>SptHttpListener.SendZlibJsonAsync</c> and <c>SendStreamedJsonAsync</c> build a
/// <see cref="ZLibStream"/> with a literal level. The patch rewrites only that constant into a call to
/// <see cref="CurrentLevel"/>, so the rest of the response path stays as it is and the level can change at runtime.</para>
///
/// <para>Both methods are <c>async</c>, so the IL lives in the compiler-generated state
/// machine — the patch targets <c>AccessTools.AsyncMoveNext</c>, not the stub.</para>
/// </summary>
internal static class FastCompression
{
    /// <summary>Kill-switch. While false <see cref="CurrentLevel"/> returns vanilla's level.</summary>
    public static volatile bool IsEnabled;

    private static volatile int _level = (int)CompressionLevel.Fastest;

    public static CompressionLevel Level
    {
        get => (CompressionLevel)_level;
        set => _level = (int)value;
    }

    private static readonly string[] TargetMethods = ["SendZlibJsonAsync", "SendStreamedJsonAsync"];

    public static string Status { get; private set; } = "not installed";

    public static void Apply(Harmony harmony, ISptLogger<CleanerServerMod> logger)
        => Install(harmony, text => logger.Warning(text));

    /// <summary>응답 경로에 겁니다. 돌려주는 값은 실제로 바뀐 경로 수입니다.</summary>
    internal static int Install(Harmony harmony, Action<string> warn)
    {
        var transpiler = new HarmonyMethod(AccessTools.Method(typeof(FastCompression), nameof(Transpiler)));

        foreach (var name in TargetMethods)
        {
            var stub = AccessTools.Method(typeof(SptHttpListener), name);
            if (stub is null)
            {
                warn($"[CompoundingPerf/S9] SptHttpListener.{name} not found — SPT internals moved. That response path stays at vanilla compression.");
                continue;
            }

            var moveNext = AccessTools.AsyncMoveNext(stub);
            if (moveNext is null)
            {
                warn($"[CompoundingPerf/S9] SptHttpListener.{name} is no longer an async state machine — cannot reach its IL. That response path stays at vanilla compression.");
                continue;
            }

            var before = _rewrites;
            harmony.Patch(moveNext, transpiler: transpiler);
            if (_rewrites == before)
            {
                warn($"[CompoundingPerf/S9] no ZLibStream level operand found in {name} — that response path stays at vanilla compression.");
            }
        }

        Status = _rewrites == 0 ? "inactive (no ZLibStream level found)" : $"ok ({_rewrites} of {TargetMethods.Length} response paths)";
        return _rewrites;
    }

    private static int _rewrites;

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var currentLevel = AccessTools.Method(typeof(FastCompression), nameof(CurrentLevel));
        var code = instructions.ToList();
        for (var i = 0; i < code.Count; i++)
        {
            if (code[i].opcode != OpCodes.Newobj || code[i].operand is not ConstructorInfo ctor || ctor.DeclaringType != typeof(ZLibStream))
            {
                continue;
            }

            // (stream, level) or (stream, level, leaveOpen): the level sits as many instructions back as there are
            // arguments from it to the end. Only literals are safe to swap; anything else is not ours to second-guess.
            var arguments = ctor.GetParameters();
            var fromEnd = arguments.Length - Array.FindIndex(arguments, p => p.ParameterType == typeof(CompressionLevel));
            if (fromEnd > arguments.Length || i < fromEnd || !code.Skip(i - fromEnd).Take(fromEnd).All(IsLiteral))
            {
                continue;
            }

            var level = code[i - fromEnd];
            _rewrites++;
            code[i - fromEnd] = new CodeInstruction(OpCodes.Call, currentLevel) { labels = level.labels, blocks = level.blocks };
        }

        return code;
    }

    private static bool IsLiteral(CodeInstruction instruction) => instruction.opcode.Name?.StartsWith("ldc.i4", StringComparison.Ordinal) == true;

    /// <summary>Replaces the literal <c>CompressionLevel</c> operand at each patched call site.</summary>
    public static CompressionLevel CurrentLevel()
    {
        if (!IsEnabled)
        {
            return CompressionLevel.SmallestSize; // vanilla
        }

        TelemetryHub.Increment("s9.compression.responses");
        return Level;
    }

    public static CompressionLevel ParseLevel(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "optimal" => CompressionLevel.Optimal,
        "smallestsize" => CompressionLevel.SmallestSize,
        "nocompression" => CompressionLevel.NoCompression,
        _ => CompressionLevel.Fastest,
    };

    public static void Configure(FastCompressionOptions options, ISptLogger<CleanerServerMod>? logger)
    {
        Level = ParseLevel(options.Level);
        IsEnabled = options.Enabled && _rewrites > 0;
        if (options.Enabled && !IsEnabled)
        {
            logger?.Warning($"[CompoundingPerf/S9] fast response compression is on in settings but NOT working: {Status}");
        }
        else if (IsEnabled)
        {
            logger?.Success($"[CompoundingPerf/S9] fast response compression ACTIVE — zlib level {Level} (vanilla: SmallestSize)");
        }
        else
        {
            logger?.Info("[CompoundingPerf/S9] fast response compression disabled in config");
        }
    }
}
