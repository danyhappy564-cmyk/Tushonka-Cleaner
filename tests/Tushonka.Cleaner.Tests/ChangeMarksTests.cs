using Tushonka.Cleaner;
using Xunit;

namespace Tushonka.Cleaner.Tests;

public class ChangeMarksTests
{
    [Fact]
    public void Dragging_a_slider_leaves_one_mark()
    {
        var marks = new ChangeMarks();
        marks.Add("ef", "Ratio", "0.5", "0.6", 10);
        marks.Add("ef", "Ratio", "0.6", "0.7", 11.5);
        marks.Add("ef", "Ratio", "0.7", "0.9", 13);
        Assert.Equal([new ChangeMark("ef", "Ratio", "0.5", "0.9", 13)], marks.Between(0, 100));
    }

    [Fact]
    public void Other_settings_and_later_changes_stay_apart()
    {
        var marks = new ChangeMarks();
        marks.Add("ef", "A", "1", "2", 10);
        marks.Add("ef", "B", "1", "2", 10.5);
        marks.Add("fto", "A", "1", "2", 11);
        marks.Add("ef", "A", "2", "3", 12.5);
        Assert.Equal(["1>2", "1>2", "1>2", "2>3"], marks.Between(0, 100).Select(m => m.From + ">" + m.To));
        Assert.Equal([10.5, 11], marks.Between(10.2, 12).Select(m => m.AtSec));
    }

    [Fact]
    public void Changed_back_at_once_is_not_a_change()
    {
        var marks = new ChangeMarks();
        marks.Add("ef", "A", "on", "off", 10);
        marks.Add("ef", "A", "off", "on", 11);
        Assert.Empty(marks.Between(0, 100));
    }

    [Fact]
    public void Keeps_only_the_latest()
    {
        var marks = new ChangeMarks();
        for (var i = 0; i < ChangeMarks.Max + 50; i++) marks.Add("ef", "A", "x", i.ToString(), i * 10);
        var all = marks.Between(0, double.MaxValue);
        Assert.Equal(ChangeMarks.Max, all.Count);
        Assert.Equal((ChangeMarks.Max + 49).ToString(), all[^1].To);
    }
}
