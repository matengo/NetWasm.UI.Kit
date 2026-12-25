using NetWasm.UI;
using NetWasm.UI.Dom;
using NetWasm.UI.Reactive;
using NetWasm.UI.Testing;
using NwUi.Kit;

namespace NwUi.Kit.Tests;

public class ChartTests
{
    private static readonly string[] Months = ["Jan", "Feb", "Mar"];

    private static readonly ChartSeries[] Two =
    [
        new("Desktop", new double[] { 10, 20, 30 }),
        new("Mobile", new double[] { 5, double.NaN, 15 }),
    ];

    private static readonly ChartSlice[] Slices = [new("Chrome", 60), new("Safari", 40)];

    [Theory]
    [InlineData(new double[] { 0, 414 }, "0,100,200,300,400,500")]
    [InlineData(new double[] { -45, 210 }, "-50,0,50,100,150,200,250")]
    [InlineData(new double[] { 0.2, 0.9 }, "0,0.2,0.4,0.6,0.8,1")]
    public void Axis_has_round_numbers_around_the_values(double[] values, string expected)
    {
        using var r = TestRenderer.Render(new Chart { Labels = new[] { "A", "B" }, Series = new ChartSeries[] { new("S", values) } });

        Assert.Equal(expected, string.Join(",", r.FindAll("text").Select(t => t.Text).Where(t => t is not ("A" or "B"))));
    }

    [Fact]
    public void Numbers_are_also_a_table_with_a_caption_and_gaps()
    {
        using var r = TestRenderer.Render(new Chart { Label = "Visitors", Labels = Months, Series = Two });

        Assert.Equal("Visitors", r.Find("caption").Text);
        Assert.Equal(["Desktop", "Mobile"], r.FindAll("thead th").Select(c => c.Text));
        Assert.Equal(["10", "5", "20", "–", "30", "15"], r.FindAll("tbody td").Select(c => c.Text));
    }

    [Fact]
    public void Arrow_keys_show_a_tooltip_and_tell_screen_readers()
    {
        using var r = TestRenderer.Render(new Chart { Label = "Visitors", Labels = Months, Series = Two, Format = v => v.ToString() + " kr" });
        var plot = r.Find("[data-slot=chart-plot]");

        r.KeyDown(plot, "ArrowRight");
        Assert.Equal("Jan. Desktop 10 kr. Mobile 5 kr", r.Find("[role=status]").Text);
        Assert.Contains("Jan", r.Find("[data-slot=chart-tooltip]").Text);

        r.KeyDown(plot, "ArrowRight");
        Assert.Equal("Feb. Desktop 20 kr", r.Find("[role=status]").Text);

        r.KeyDown(plot, "End");
        r.KeyDown(plot, "ArrowRight");
        Assert.StartsWith("Mar", r.Find("[role=status]").Text);

        r.KeyDown(plot, "Escape");
        Assert.Empty(r.FindAll("[data-slot=chart-tooltip]"));
    }

    [Fact]
    public void Right_to_left_starts_at_the_right()
    {
        using var r = TestRenderer.Render(new Chart { Labels = Months, Series = Two, Dir = "rtl" });

        r.KeyDown(r.Find("[data-slot=chart-plot]"), "ArrowLeft");
        r.KeyDown(r.Find("[data-slot=chart-plot]"), "ArrowLeft");

        Assert.StartsWith("Feb", r.Find("[role=status]").Text);
    }

    [Fact]
    public void Legend_hides_a_series_but_never_the_last_one()
    {
        using var r = TestRenderer.Render(new Chart { Labels = Months, Series = Two });
        string? Line(int series) => r.FindAll("[data-slot=chart-series]")[series].Children.Skip(3).First().GetAttribute("d");

        r.Click(r.FindAll("[data-slot=chart-legend] button")[0]);
        Assert.Equal("false", r.FindAll("[data-slot=chart-legend] button")[0].GetAttribute("aria-pressed"));
        Assert.True(string.IsNullOrEmpty(Line(0)));
        Assert.False(string.IsNullOrEmpty(Line(1)));

        r.Click(r.FindAll("[data-slot=chart-legend] button")[1]);
        Assert.Equal("true", r.FindAll("[data-slot=chart-legend] button")[1].GetAttribute("aria-pressed"));
    }

    [Fact]
    public void New_values_redraw_and_fewer_items_drop_the_tooltip()
    {
        var labels = new Signal<string[]>(Months);
        var series = new Signal<ChartSeries[]>(Two);
        using var r = TestRenderer.Render(new Chart { Labels = labels, Series = series, Type = ChartType.Bar });
        r.KeyDown(r.Find("[data-slot=chart-plot]"), "End");

        series.Value = [new("Desktop", new double[] { 7 })];
        labels.Value = ["Apr"];

        Assert.Empty(r.FindAll("[data-slot=chart-tooltip]"));
        Assert.Equal(["7"], r.FindAll("tbody td").Select(c => c.Text));
        Assert.Empty(r.FindAll("[data-slot=chart-legend]"));
    }

    [Fact]
    public void Charts_without_data_render()
    {
        foreach (var chart in new Component[]
        {
            new Chart(), new Chart { Horizontal = true }, new PieChart(), new RadialChart(), new RadarChart(), new ScatterChart(), new Sparkline(),
            new PieChart { Slices = new ChartSlice[] { new("Nothing", 0) } },
            new Chart { Labels = new[] { "One" }, Series = new ChartSeries[] { new("Short", new double[0]) } },
            new Sparkline { Values = new double[] { 5 } },
        })
        {
            using var r = TestRenderer.Render(chart);
            Assert.DoesNotContain("NaN", r.Html);
            Assert.DoesNotContain("Infinity", r.Html);
        }
    }

    [Fact]
    public void Pie_shares_are_read_out_and_one_slice_makes_a_whole_circle()
    {
        using (var r = TestRenderer.Render(new PieChart { Label = "Browsers", Slices = Slices }))
        {
            r.KeyDown(r.Find("[data-slot=chart-plot]"), "ArrowRight");
            Assert.Contains("Chrome", r.Find("[role=status]").Text);
            Assert.Contains("60", r.Find("[role=status]").Text);
        }

        using var whole = TestRenderer.Render(new PieChart { Slices = new ChartSlice[] { new("All", 3) } });
        Assert.Contains(whole.FindAll("path"), p => p.GetAttribute("d")?.Contains('A') == true);
    }

    [Fact]
    public void Attributes_go_to_the_root_and_the_plot_has_the_label()
    {
        using var r = TestRenderer.Render(new RadarChart
        {
            Label = "Skills",
            Labels = Months,
            Series = Two,
            Attributes = [Html.Attr("data-testid", "radar"), Html.Class("mine")],
        });

        Assert.Contains("mine", r.Find("[data-testid=radar]").GetAttribute("class"));
        Assert.Equal("Skills", r.Find("[data-slot=chart-plot]").GetAttribute("aria-label"));
    }

    [Fact]
    public void Sparkline_is_an_image_with_a_label_and_hidden_without()
    {
        using (var r = TestRenderer.Render(new Sparkline { Label = "Rising", Values = new double[] { 1, 2 } }))
        {
            Assert.Equal("Rising", r.Find("[role=img]").GetAttribute("aria-label"));
        }

        using var plain = TestRenderer.Render(new Sparkline { Values = new double[] { 1, 2 } });
        Assert.Equal("true", plain.Find("svg").GetAttribute("aria-hidden"));
    }
}
