using PanelKit.Text;

namespace PanelKit.Tests;

public class TextFlowTests
{
    // Every character is 10 units wide, so widths are easy to reason about.
    private static float Mono(string s) => s.Length * 10;

    [Fact]
    public void Wraps_on_spaces()
    {
        var lines = TextFlow.Wrap("the quick brown fox", 100, Mono);
        Assert.Equal(["the quick", "brown fox"], lines);
        Assert.All(lines, l => Assert.True(Mono(l) <= 100));
    }

    [Fact]
    public void Keeps_newlines_and_empty_paragraphs()
    {
        Assert.Equal(["one", "", "two"], TextFlow.Wrap("one\n\ntwo", 100, Mono));
        Assert.Equal(["a", "b"], TextFlow.Wrap("a\r\nb", 100, Mono));
    }

    [Fact]
    public void Collapses_runs_of_spaces()
    {
        Assert.Equal(["a b"], TextFlow.Wrap("  a    b  ", 100, Mono));
    }

    [Fact]
    public void Breaks_a_word_too_long_for_a_line()
    {
        var lines = TextFlow.Wrap("go supercalifragilistic now", 60, Mono);
        Assert.Equal(["go", "superc", "alifra", "gilist", "ic now"], lines);
    }

    [Fact]
    public void A_single_character_wider_than_the_line_still_appears()
    {
        Assert.Equal(["a", "b"], TextFlow.Wrap("ab", 5, Mono));
    }

    [Fact]
    public void Empty_or_zero_width_gives_no_lines()
    {
        Assert.Empty(TextFlow.Wrap("", 100, Mono));
        Assert.Empty(TextFlow.Wrap("   ", 100, Mono));
        Assert.Empty(TextFlow.Wrap(null, 100, Mono));
        Assert.Empty(TextFlow.Wrap("text", 0, Mono));
    }

    [Fact]
    public void Fit_leaves_short_text_alone()
    {
        Assert.Equal("hello", TextFlow.Fit("hello", 50, Mono));
    }

    [Fact]
    public void Fit_cuts_to_the_longest_prefix_that_fits_with_the_marker()
    {
        string fitted = TextFlow.Fit("hello world", 70, Mono);
        Assert.Equal("hello..", fitted);
        Assert.True(Mono(fitted) <= 70);
    }

    [Fact]
    public void Fit_with_room_only_for_the_marker()
    {
        Assert.Equal("..", TextFlow.Fit("hello", 25, Mono));
        Assert.Equal("", TextFlow.Fit("hello", 5, Mono));
    }

    [Fact]
    public void Fit_takes_few_measurements_on_long_text()
    {
        int calls = 0;
        float Counted(string s) { calls++; return Mono(s); }
        TextFlow.Fit(new string('x', 10_000), 500, Counted);
        Assert.True(calls < 30, $"{calls} measurements");
    }

    [Fact]
    public void Limit_marks_dropped_lines_on_the_last_kept_line()
    {
        var lines = TextFlow.Limit(["first", "second", "third"], 2, 100, Mono);
        Assert.Equal(["first", "second ..."], lines);
    }

    [Fact]
    public void Limit_fits_the_marker_inside_the_width()
    {
        var lines = TextFlow.Limit(["first", "secondline", "third"], 2, 100, Mono);
        Assert.Equal("secondli..", lines[1]);
        Assert.True(Mono(lines[1]) <= 100);
    }

    [Fact]
    public void Limit_without_dropping_changes_nothing()
    {
        Assert.Equal(["a", "b"], TextFlow.Limit(["a", "b"], 5, 100, Mono));
        Assert.Empty(TextFlow.Limit(["a"], 0, 100, Mono));
    }

    [Fact]
    public void WrapLimited_combines_both()
    {
        var lines = TextFlow.WrapLimited("aaa bbb ccc ddd", 30, 2, Mono);
        Assert.Equal(2, lines.Count);
        Assert.EndsWith("..", lines[1]);
    }
}
