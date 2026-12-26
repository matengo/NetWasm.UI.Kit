# Dates

`Calendar` and `DatePicker` use `DateTime` without a time.

## What day is it?

A NetWasm app has no time zone: `DateTime.Now` and `DateTime.Today` are in UTC. Near midnight that is another day than the
user's, so the calendars would mark the wrong day as today. The browser knows the difference. Set `CalendarClock.Today` from
it once, when the app starts:

`dates.interop.mjs`, next to the project file:

```js
export function minutesFromUtc() {
    return -new Date().getTimezoneOffset();
}
```

The project file:

```xml
<ItemGroup>
  <NetWasmJavaScriptModule Include="dates.interop.mjs" Module="app.dates" />
</ItemGroup>
```

`DatesJs.cs`:

```csharp
using System.Runtime.InteropServices.JavaScript;

internal static class DatesJs
{
    [JSImport("minutesFromUtc", "app.dates")]
    public static extern int MinutesFromUtc();
}
```

`Program.cs`, before `BrowserApp.Start`:

```csharp
CalendarClock.Today = () => DateTime.UtcNow.AddMinutes(DatesJs.MinutesFromUtc()).Date;
```

A single calendar can be given another day with its `Today` parameter.

## Language

The names, the first day of the week and the date formats are in `CalendarLanguage`. The default is English, with weeks that
start on Sunday. Set `CalendarLanguage.Default` when the app starts to change it everywhere, or `Language` on one calendar.
The [calendar page](https://matengo.github.io/NetWasm.UI.Kit/calendar) has an example.
