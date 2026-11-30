# UiTimePicker (unreleased development source)

> **Release boundary:** `UiTimePicker` is available only from the current development source. It is **not** included in the published ChampUI 0.3.3 NuGet package. Do not use it in a 0.3.3 consumer project or describe it as a released API.

**Namespace:** `ChampUI.Components.Forms`

**Razor component:** `UiTimePicker`

**Value type:** nullable `TimeOnly` (`TimeOnly?`)
**Source:** [`src/ChampUI/Components/Forms/UiTimePicker.razor`](../../../src/ChampUI/Components/Forms/UiTimePicker.razor)

## Parameters

| Name | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Value` | `TimeOnly?` | `null` | Current accepted time. |
| `ValueChanged` | `EventCallback<TimeOnly?>` | Unset callback | Called after an accepted time or clear action. |
| `Min` | `TimeOnly?` | `null` | Inclusive lower bound; also the step alignment origin when supplied. |
| `Max` | `TimeOnly?` | `null` | Inclusive upper bound. |
| `StepMinutes` | `int` | `1` | Allowed interval in minutes; must be from 1 through 1440. |
| `Label` | `string?` | `null` | Visible label associated with the input. |
| `HelpText` | `string?` | `null` | Supporting text associated with the input. |
| `Error` | `string?` | `null` | Error text; sets `aria-invalid="true"` and is associated with the input. |
| `Disabled` | `bool` | `false` | Disables the native time input. |
| `ReadOnly` | `bool` | `false` | Makes the native time input non-editable while leaving it enabled. |
| `Small` | `bool` | `false` | Uses the compact field size. |
| `Class` | `string?` | `null` | Additional class on the outer field element. |
| `AccessibleLabel` | `string?` | `null` | Accessible name used when `Label` is empty. |

There are no required parameters, generic parameters, child-content slots, or additional callback parameters. `ValueChanged` is the exact callback signature. `@bind-Value` supplies the normal two-way binding pair.

## Basic binding

```razor
<UiTimePicker Label="Appointment time" @bind-Value="appointmentTime" />

<p>Selected: @(appointmentTime?.ToString("HH:mm") ?? "Not set")</p>

@code {
    private TimeOnly? appointmentTime = new(9, 30);
}
```

## Bounds, steps, help, and errors

```razor
<UiTimePicker Label="Opening time"
              Min="@new TimeOnly(9, 0)"
              Max="@new TimeOnly(18, 0)"
              StepMinutes="15"
              HelpText="Choose a 15-minute interval."
              Error="@timeError"
              @bind-Value="openingTime" />

@code {
    private TimeOnly? openingTime;
    private string? timeError;
}
```

## Behavior and limits

- Empty input maps to `null`; midnight (`00:00`) remains `TimeOnly.MinValue` and is not treated as empty.
- Accepted input formats are `HH:mm`, `HH:mm:ss`, and `HH:mm:ss.FFFFFFF`. Browser-native `type="time"` controls may normalize or reject text before the component receives it; malformed-text behavior must be tested separately from browser interaction.
- `Min` and `Max` are inclusive. `Min > Max` is rejected; overnight ranges are not supported.
- A step is aligned to `Min` when present, otherwise to midnight. A time not on that interval is rejected. Invalid `StepMinutes` throws `ArgumentOutOfRangeException` during parameter processing.
- A malformed, out-of-range, or misaligned change does not invoke `ValueChanged`; the displayed value returns to the last locally accepted value. Native browser controls may prevent some invalid inputs from reaching the component.
- The input keeps an optimistic local display while a callback is pending. After the latest callback completes, the parent `Value` is authoritative: accepted values remain displayed and rejected values return to the parent value, including a rejected clear. External parent updates synchronize the display. If approval is asynchronous, the callback must not complete until its intended authoritative decision has been applied to the bound value; otherwise, a later parent update is a separate external update. Older callback completion does not overwrite a newer in-flight selection. If a callback throws, the component restores the last observed parent value and propagates the exception; it does not suppress application failures.
- `Label` provides a visible associated label. When omitted, provide `AccessibleLabel`. `Error` and `HelpText` are referenced by `aria-describedby`; the component does not implement `EditContext` validation or make the application’s business rules.
- Presentation of 12/24-hour controls is chosen by the browser and locale. The component does not localize the native control itself.
- No JavaScript is required.

## Development verification and promotion

Run `python3 docs/ai/validate_development.py` to compare this reference against the local source declarations, compile the Demo Razor usage in Release, and run the focused binding tests. Separately run `python3 docs/ai/validate.py` to validate the **published** 0.3.3 component catalog and examples against public NuGet.org.

When `UiTimePicker` is included in a future published package, update the published version pin and package provenance first, then add it to the Forms inventory and remove the development-only exclusion in `docs/ai/validate.py`. Keep the source-development check as a separate gate. Do not promote this page merely because the local source builds.
