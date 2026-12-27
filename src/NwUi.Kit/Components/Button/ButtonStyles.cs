namespace NwUi.Kit;

/// <summary>
/// The classes of <see cref="Button"/>, for other elements that should look like a button, such as a link:
/// <c>&lt;a href="/docs" class="@(ButtonStyles.Classes("outline"))"&gt;</c>.
/// </summary>
/// <remarks>Every class string is written out in full so Tailwind finds it in this file.</remarks>
public static class ButtonStyles
{
    public const string Base =
        "inline-flex shrink-0 items-center justify-center gap-2 whitespace-nowrap rounded-md text-sm font-medium transition-all outline-none " +
        "focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 " +
        "disabled:pointer-events-none disabled:opacity-50 " +
        "aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4";

    public static string Variant(string? variant) => variant switch
    {
        "destructive" => "bg-destructive text-white shadow-xs hover:bg-destructive/90 focus-visible:ring-destructive/20 dark:bg-destructive/60 dark:focus-visible:ring-destructive/40",
        "outline" => "border bg-background shadow-xs hover:bg-accent hover:text-accent-foreground dark:border-input dark:bg-input/30 dark:hover:bg-input/50",
        "secondary" => "bg-secondary text-secondary-foreground shadow-xs hover:bg-secondary/80",
        "ghost" => "hover:bg-accent hover:text-accent-foreground dark:hover:bg-accent/50",
        // A primary that is dark enough for white text on it is too dark to be text itself in dark mode.
        "link" => "text-primary dark:text-[oklch(from_var(--primary)_max(l,0.65)_c_h)] underline-offset-4 hover:underline",
        _ => "bg-primary text-primary-foreground shadow-xs hover:bg-primary/90",
    };

    public static string Size(string? size) => size switch
    {
        "sm" => "h-8 gap-1.5 rounded-md px-3 has-[>svg]:px-2.5",
        "lg" => "h-10 rounded-md px-6 has-[>svg]:px-4",
        "icon" => "size-9",
        _ => "h-9 px-4 py-2 has-[>svg]:px-3",
    };

    /// <summary>
    /// All classes for a variant and size; unknown values fall back to the defaults. The variant <c>none</c> has no
    /// classes at all, for a trigger that brings its own look.
    /// </summary>
    public static string Classes(string? variant = "default", string? size = "default") =>
        variant == "none" ? "" : Base + " " + Variant(variant) + " " + Size(size);
}
