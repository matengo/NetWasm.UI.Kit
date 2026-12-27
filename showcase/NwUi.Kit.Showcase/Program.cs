using System;
using System.Runtime.InteropServices.JavaScript;
using NetWasm.UI.Browser;
using NwUi.Kit.Showcase.Shared;

namespace NwUi.Kit.Showcase;

public static partial class Program
{
    /// <summary>Called from wwwroot/app.mjs once the module is loaded.</summary>
    [JSExport("start")]
    public static void Start()
    {
        CalendarClock.Today = () => DateTime.UtcNow.AddMinutes(SiteJs.MinutesFromUtc()).Date;
        BrowserApp.Start(new App(), "#app");
    }
}
