using Xunit;

namespace Tushonka.Cleaner.Tests;

public class DarkarchonCompatTests
{
    [Fact]
    public void No_original_means_we_own_it()
        => Assert.Equal(FeatureOwner.Tushonka, DarkarchonCompat.Decide(false, false, false, false));

    [Fact]
    public void Original_with_matching_key_owns_it()
        => Assert.Equal(FeatureOwner.Original, DarkarchonCompat.Decide(true, true, true, false));

    [Fact]
    public void Old_original_without_this_feature_leaves_it_to_us()
        => Assert.Equal(FeatureOwner.Tushonka, DarkarchonCompat.Decide(true, false, true, false));

    [Fact]
    public void Original_with_no_known_keys_is_treated_as_renamed_and_owns_everything()
        => Assert.Equal(FeatureOwner.Original, DarkarchonCompat.Decide(true, false, false, false));

    [Fact]
    public void Hollywood_disables_the_feature_when_no_original()
        => Assert.Equal(FeatureOwner.Disabled, DarkarchonCompat.Decide(false, false, false, true));

    [Fact]
    public void Original_still_wins_over_hollywood()
        => Assert.Equal(FeatureOwner.Original, DarkarchonCompat.Decide(true, true, true, true));
}

public class OpticGuardCounterTests
{
    [Fact]
    public void Third_bad_frame_triggers_first()
    {
        var c = new OpticGuardCounter();
        Assert.False(c.Step(false));
        Assert.False(c.Step(false));
        Assert.True(c.Step(false));
    }

    [Fact]
    public void Good_frame_resets_the_count()
    {
        var c = new OpticGuardCounter();
        c.Step(false); c.Step(false);
        Assert.False(c.Step(true));
        Assert.False(c.Step(false));
        Assert.False(c.Step(false));
        Assert.True(c.Step(false));
    }

    [Fact]
    public void Count_restarts_after_a_correction()
    {
        var c = new OpticGuardCounter();
        c.Step(false); c.Step(false); c.Step(false);
        Assert.False(c.Step(false));
        Assert.False(c.Step(false));
        Assert.True(c.Step(false));
    }

    [Fact]
    public void O1_steps_aside_only_while_PiP_Disabler_is_on()
    {
        Assert.False(OpticGuardPolicy.StepAside(false, null));
        Assert.False(OpticGuardPolicy.StepAside(false, true));
        Assert.True(OpticGuardPolicy.StepAside(true, true));
        Assert.False(OpticGuardPolicy.StepAside(true, false));
        Assert.True(OpticGuardPolicy.StepAside(true, null));
    }

    [Fact]
    public void Every_feature_id_is_unique_and_known_ids_exist()
    {
        var ids = DarkarchonCompat.Features.Select(f => f.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        foreach (var id in new[] { "P1", "P2", "P3", "P4", "P5", "L1", "L2", "F1", "F2", "F3", "F4", "F5", "O1" })
            Assert.NotNull(DarkarchonCompat.Find(id));
        Assert.True(DarkarchonCompat.Find("F4").OffWithHollywood);
        Assert.False(DarkarchonCompat.Find("F1").OffWithHollywood);
    }

    [Fact]
    public void TraceSix_blocks_only_the_distant_shadow_fix()
    {
        bool traceSix(string g) => g == DarkarchonCompat.TraceSixGuid;
        Assert.Equal("TraceSix", DarkarchonCompat.BlockedBy(DarkarchonCompat.Find("F3"), traceSix));
        foreach (var f in DarkarchonCompat.Features)
            if (f.Id != "F3") Assert.Null(DarkarchonCompat.BlockedBy(f, traceSix));
        Assert.False(DarkarchonCompat.Find("F3").OffWithHollywood);
    }

    [Fact]
    public void Known_mods_are_unique_and_lock_entries_match_the_blockers()
    {
        var guids = DarkarchonCompat.KnownMods.Select(m => m.Guid).ToList();
        Assert.Equal(guids.Count, guids.Distinct().Count());
        var blockers = DarkarchonCompat.Features.SelectMany(f => f.BlockerGuids)
            .Concat(EngineFixesCompat.AllBlockerGuids()).Append(EngineFixesCompat.SmoothieGuid).Distinct().ToList();
        foreach (var m in DarkarchonCompat.KnownMods.Where(m => m.Effect == KnownModEffect.Lock))
            Assert.Contains(m.Guid, blockers);
        foreach (var g in blockers)
            Assert.Contains(DarkarchonCompat.KnownMods, m => m.Guid == g && m.Effect == KnownModEffect.Lock);
        foreach (var f in DarkarchonCompat.Features)
            Assert.Contains(DarkarchonCompat.KnownMods, m => m.Guid == f.OriginalGuid && m.Effect == KnownModEffect.Handover);
        foreach (var m in DarkarchonCompat.KnownMods.Where(m => m.Effect != KnownModEffect.Handover))
            Assert.False(string.IsNullOrEmpty(m.Ko) || string.IsNullOrEmpty(m.En), m.Name);
    }

    [Fact]
    public void Hollywood_blocks_bloom_and_neutral_effects_by_name()
    {
        bool holly(string g) => g == "com.janky.hollywoodgraphics";
        Assert.Equal("Hollywood Graphics", DarkarchonCompat.BlockedBy(DarkarchonCompat.Find("F4"), holly));
        Assert.Equal("Hollywood Graphics", DarkarchonCompat.BlockedBy(DarkarchonCompat.Find("F5"), holly));
        Assert.Null(DarkarchonCompat.BlockedBy(DarkarchonCompat.Find("F3"), holly));
        Assert.Null(DarkarchonCompat.BlockedBy(DarkarchonCompat.Find("F4"), _ => false));
    }
}
