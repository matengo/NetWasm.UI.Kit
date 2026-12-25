using NetWasm.UI;
using NetWasm.UI.Forms;
using NetWasm.UI.Reactive;
using static NetWasm.UI.Html;

namespace NwUi.Kit;

/// <summary>
/// One field of a form: a <see cref="FormLabel"/>, the control, a <see cref="FormDescription"/> and a
/// <see cref="FormMessage"/>, tied together for assistive technology.
/// </summary>
/// <remarks>
/// The value and the validation are in a <c>Field</c> of a NetWasm.UI <c>Form</c>. Give it to this and to the control.
/// </remarks>
public sealed class FormItem : Component
{
    internal static readonly Context<FormItemState?> Context = new("NwUi.Kit.FormItem", null);

    /// <summary>The field, made with <c>form.Field(…)</c>.</summary>
    public FormField? For { get; set; }

    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = new FormItemState(For, UseId("form-description"));
        Provide(Context, state);
        return Div(
            Attr("data-slot", "form-item"),
            // The control's own aria-describedby is the error's, so the description belongs to a group around it.
            Attr("role", () => state.HasDescription.Value ? "group" : null),
            Attr("aria-describedby", () => state.HasDescription.Value ? state.DescriptionId : null),
            Splat(Attributes, "grid gap-2"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The field's label. It turns red while the field shows an error.</summary>
public sealed class FormLabel : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var field = Use(FormItem.Context)?.Field;
        return new Label
        {
            ChildContent = ChildContent,
            Attributes =
            [
                Attr("data-slot", "form-label"),
                field is null ? Spread() : Attr("for", field.Id),
                field is null ? Spread() : Attr("data-invalid", () => field.ShowError ? "" : null),
                Class("data-[invalid]:text-destructive"),
                .. Attributes,
            ],
        }.Render();
    }
}

/// <summary>A hint about what to fill in.</summary>
public sealed class FormDescription : Component
{
    public Slot? ChildContent { get; set; }

    protected override Node Build()
    {
        var state = Use(FormItem.Context);
        if (state is not null)
        {
            state.HasDescription.Value = true;
            OnCleanup(() => state.HasDescription.Value = false);
        }

        return P(
            Attr("data-slot", "form-description"),
            state is null ? Spread() : Id(state.DescriptionId),
            Splat(Attributes, "text-sm text-muted-foreground"),
            ChildContent is null ? Spread() : ChildContent);
    }
}

/// <summary>The field's error, once the user has left the field or tried to submit. It is announced when it appears.</summary>
public sealed class FormMessage : Component
{
    protected override Node Build()
    {
        var field = Use(FormItem.Context)?.Field;
        return P(
            Attr("data-slot", "form-message"),
            Attr("aria-live", "polite"),
            field is null ? Spread() : Id(field.ErrorId),
            // Always there, so that a change is announced, but out of the flow while empty, so it takes no gap.
            Class(() => field?.ShownError is null ? "absolute" : null),
            Splat(Attributes, "text-sm text-destructive"),
            field is null ? Spread() : Text(() => field.ShownError ?? ""));
    }
}

internal sealed class FormItemState(FormField? formField, string descriptionId)
{
    public FormField? Field => formField;

    public string DescriptionId => descriptionId;

    public Signal<bool> HasDescription { get; } = new(false);
}
