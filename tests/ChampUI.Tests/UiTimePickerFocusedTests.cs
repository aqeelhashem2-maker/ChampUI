using ChampUI.Components.Forms;
using ChampUI.Tests.Infrastructure;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Xunit;

namespace ChampUI.Tests;

public sealed class UiTimePickerFocusedTests
{
    [Fact]
    public async Task Bound_value_changes_from_0930_to_1015_and_clear_survives_rerender()
    {
        var host = new TestHost();
        var root = await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();

        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        Assert.Equal("09:30:00", root.Elements("input").Single().Attr("value"));

        await host.ChangeAsync(root.Elements("input").Single(), "10:15");

        Assert.Equal(new TimeOnly(10, 15), parent.Value);
        Assert.Equal("10:15:00", host.Snapshot().Elements("input").Single().Attr("value"));

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "");

        Assert.Null(parent.Value);
        Assert.Null(host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Rejected_selection_restores_the_authoritative_parent_value()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();
        parent.RejectNextChange = true;

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "10:15");

        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        Assert.Equal("09:30:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Rejected_clear_restores_the_authoritative_parent_value()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();
        parent.RejectNextChange = true;

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "");

        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        Assert.Equal("09:30:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Midnight_is_distinct_from_an_empty_value()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "00:00");
        Assert.Equal(TimeOnly.MinValue, parent.Value);
        Assert.Equal("00:00:00", host.Snapshot().Elements("input").Single().Attr("value"));

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "");
        Assert.Null(parent.Value);
        Assert.Null(host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Values_with_seconds_are_accepted_without_changing_the_time()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "09:30:00");
        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "12:00:00");

        Assert.Equal(new TimeOnly(12, 0), parent.Value);
        Assert.Equal("12:00:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Minimum_and_maximum_are_inclusive_and_out_of_range_values_are_rejected()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();
        await host.Dispatcher.InvokeAsync(() => parent.Configure(minimum: new TimeOnly(9, 30), maximum: new TimeOnly(10, 30)));

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "09:30");
        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "10:30");
        Assert.Equal(new TimeOnly(10, 30), parent.Value);
        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "10:31");

        Assert.Equal(new TimeOnly(10, 30), parent.Value);
        Assert.Equal("10:30:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Misaligned_step_and_malformed_input_do_not_change_the_bound_value()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();
        await host.Dispatcher.InvokeAsync(() => parent.Configure(stepMinutes: 15));

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "09:37");
        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        Assert.Equal("09:30:00", host.Snapshot().Elements("input").Single().Attr("value"));

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "not-a-time");
        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        Assert.Equal("09:30:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Invalid_step_configuration_is_rejected()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            host.Dispatcher.InvokeAsync(() => parent.Configure(stepMinutes: 0)));

        Assert.Contains(nameof(UiTimePicker.StepMinutes), error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task External_parent_rerender_updates_the_displayed_value()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();

        await host.Dispatcher.InvokeAsync(() => parent.SetExternally(new TimeOnly(12, 0)));

        Assert.Equal(new TimeOnly(12, 0), parent.Value);
        Assert.Equal("12:00:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Older_delayed_callback_completion_does_not_roll_back_newer_selection()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();
        parent.DelayValue = new TimeOnly(10, 15);

        var firstChange = host.ChangeAsync(host.Snapshot().Elements("input").Single(), "10:15");
        await parent.DelayedCallbackEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await host.ChangeAsync(host.Snapshot().Elements("input").Single(), "11:30");
        Assert.Equal(new TimeOnly(11, 30), parent.Value);
        Assert.Equal("11:30:00", host.Snapshot().Elements("input").Single().Attr("value"));

        parent.ReleaseDelayedCallback.TrySetResult();
        await firstChange;

        Assert.Equal(new TimeOnly(11, 30), parent.Value);
        Assert.Equal("11:30:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task External_parent_update_during_pending_callback_is_preserved()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();
        parent.DelayValue = new TimeOnly(10, 15);

        var change = host.ChangeAsync(host.Snapshot().Elements("input").Single(), "10:15");
        await parent.DelayedCallbackEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await host.Dispatcher.InvokeAsync(() => parent.SetExternally(new TimeOnly(12, 0)));
        Assert.Equal("12:00:00", host.Snapshot().Elements("input").Single().Attr("value"));

        parent.ReleaseDelayedCallback.TrySetResult();
        await change;

        Assert.Equal(new TimeOnly(12, 0), parent.Value);
        Assert.Equal("12:00:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }

    [Fact]
    public async Task Callback_failure_restores_observed_parent_value_and_propagates_exception()
    {
        var host = new TestHost();
        await host.RenderAsync<TimePickerBoundParent>();
        var parent = host.GetComponent<TimePickerBoundParent>();
        parent.ThrowNextChange = true;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            host.ChangeAsync(host.Snapshot().Elements("input").Single(), "10:15"));

        Assert.Contains("callback failed", error.ToString(), StringComparison.Ordinal);
        Assert.Equal(new TimeOnly(9, 30), parent.Value);
        Assert.Equal("09:30:00", host.Snapshot().Elements("input").Single().Attr("value"));
    }
}

internal sealed class TimePickerBoundParent : ComponentBase
{
    public TimeOnly? Value { get; private set; } = new(9, 30);
    public TimeOnly? Minimum { get; set; }
    public TimeOnly? Maximum { get; set; }
    public int StepMinutes { get; set; } = 1;
    public TimeOnly? DelayValue { get; set; }
    public TaskCompletionSource DelayedCallbackEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseDelayedCallback { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool RejectNextChange { get; set; }
    public bool ThrowNextChange { get; set; }

    public void Configure(TimeOnly? minimum = null, TimeOnly? maximum = null, int? stepMinutes = null)
    {
        Minimum = minimum;
        Maximum = maximum;
        if (stepMinutes.HasValue) StepMinutes = stepMinutes.Value;
        StateHasChanged();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<UiTimePicker>(0);
        builder.AddAttribute(1, nameof(UiTimePicker.Value), Value);
        builder.AddAttribute(2, nameof(UiTimePicker.ValueChanged), EventCallback.Factory.Create<TimeOnly?>(this, OnValueChangedAsync));
        builder.AddAttribute(3, nameof(UiTimePicker.Min), Minimum);
        builder.AddAttribute(4, nameof(UiTimePicker.Max), Maximum);
        builder.AddAttribute(5, nameof(UiTimePicker.StepMinutes), StepMinutes);
        builder.CloseComponent();
    }

    public void SetExternally(TimeOnly? value)
    {
        Value = value;
        StateHasChanged();
    }

    private async Task OnValueChangedAsync(TimeOnly? value)
    {
        if (ThrowNextChange)
        {
            ThrowNextChange = false;
            throw new InvalidOperationException("callback failed");
        }
        if (RejectNextChange)
        {
            RejectNextChange = false;
            return;
        }
        // A well-behaved async consumer commits the latest selection before slow work.
        Value = value;
        if (DelayValue.HasValue && value == DelayValue)
        {
            DelayedCallbackEntered.TrySetResult();
            await ReleaseDelayedCallback.Task;
        }
    }
}
