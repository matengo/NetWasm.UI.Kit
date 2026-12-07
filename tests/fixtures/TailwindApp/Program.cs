using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI;
using NetWasm.UI.Browser;
using static NetWasm.UI.Html;

namespace TailwindApp;

public static partial class Program
{
    [JSExport("start")]
    public static void Start() => BrowserApp.Start(new App(), "#app");
}

public sealed class App : Component
{
    // The text size appears only in C#: Tailwind must find it in .cs files.
    protected override Node Build() => Div(Class("text-[13.5px]"), new Pages.HomePage().Render());
}
