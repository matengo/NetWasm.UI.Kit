---
name: netwasm-ui-kit
description: Build the user interface of NetWasm.UI apps with NetWasm.UI Kit, styled and accessible components (buttons, forms, dialogs, tables of data, charts, toasts, menus) that are copied into the app as source, in the manner of shadcn/ui. Use when a project has nwui.json or references NwUi packages and needs a page, a form, a dialog, a dashboard, a chart, a theme or any other user interface, or when asked to create a new NetWasm.UI app.
---

# NetWasm.UI Kit

Components for [NetWasm.UI](https://github.com/matengo/NetWasm.UI), a C# framework compiled to WebAssembly. They are
styled with Tailwind CSS and copied into the app by the `nwui` tool. The app owns the source and may change it.

It is not Blazor and not React. Do not guess parameters from there: read them with `dotnet nwui view <name>`.

## How to work

```sh
dotnet nwui info                  # how the Kit is set up in this app, and which components it has
dotnet nwui search modal          # find components, whole-page examples and themes by what they are for
dotnet nwui view dialog           # examples, and every part and parameter
dotnet nwui add dialog form       # copy them, and what they need, into the app
dotnet nwui-dev                   # build, serve on http://localhost:8765 and reload on save
```

1. Search before you write a component of your own. For a whole page, look at the examples first:
   `dotnet nwui view dashboard`, `login`, `settings`, `tasks`.
2. View every component you use. It is quicker than fixing a guess.
3. Add them, then write the page.
4. Build. The compiler finds misspelt parts and parameters.

`search`, `view` and `info` take `--json`. The same commands are a Model Context Protocol server: `dotnet nwui mcp`.

## A new app

```sh
dnx NwUi.Cli new MyApp button card form --theme ocean
cd MyApp
dotnet nwui-dev
```

In an app that is there already: `dotnet tool install NwUi.Cli`, then `dotnet nwui init`.

## A page

```razor
@using MyApp.Components.UI

<Card class="max-w-sm">
  <CardHeader>
    <CardTitle>Newsletter</CardTitle>
    <CardDescription>One letter a month.</CardDescription>
  </CardHeader>
  <CardContent class="flex flex-col gap-2">
    <Label for="email">Email</Label>
    <Input id="email" type="email" @bind-Value="email" />
  </CardContent>
  <CardFooter>
    <Button disabled="@(email.Value.Length == 0)" @onclick="@Join">Join</Button>
  </CardFooter>
</Card>

@code {
    private readonly Signal<string> email = new("");

    private void Join() => Toasts.Default.Success("Welcome!");
}
```

- Parameters that belong to the Kit start with a capital (`Variant="outline"`). Everything else is an HTML attribute that
  goes to the element: `class`, `id`, `disabled`, `aria-label`, `@onclick`.
- `class` is added to the component's own classes. It does not replace them: `class="p-8"` on
  something that has `p-6` leaves both, and the stylesheet's order decides. Use a parameter such as `Size`, or change the
  component's source.
- State is in `Signal<T>`. `@bind-Value`, `@bind-Open` and `@bind-Checked` keep it in step with a component. Without them
  the component keeps its own state: `DefaultValue`, `DefaultOpen`, `DefaultChecked`.
- `Toasts` need a `<Toaster />` once, last in the app.
- For long lists: `DataTable` has pages and suits up to some hundred rows. `VirtualTable` takes the same columns, scrolls, and
  suits thousands. `Feed` loads more at its end, and `MessageList` is for a chat. They scroll inside a height of 24rem; set
  another with `class="h-full"` or `class="h-[32rem]"`. Give their items padding, not margins. The browser's own search and
  printing find only the rows in view.
- For the text of a button in a trigger, look at how the example does it. Do not put a button in a button.

## Style

- Use the theme's colours: `bg-background`, `bg-card`, `bg-primary text-primary-foreground`, `bg-muted`,
  `text-muted-foreground`, `bg-accent`, `bg-destructive`, `border`, `ring`, and `var(--chart-1)` to `var(--chart-5)`.
  Never `bg-blue-500` or a hex value: themes and dark mode would not reach it. No `dark:` is needed for these.
- Write class names out in full. Tailwind finds them by reading the source, so `"p-" + size` gives no CSS.
- Use `ms-`, `me-`, `ps-`, `pe-`, `start-`, `end-`, `text-start`, not `ml-`, `mr-`, `left-`, `text-left`: pages also work
  from right to left.
- `wwwroot/app.css` is generated. Edit `styles/app.css`. `styles/kit.css` and `styles/theme.css` are the tool's.
- Change the look of the whole app with a theme, `dotnet nwui apply ocean`, not by changing every component.
  `dotnet nwui themes` lists them.

## Accessibility

The components handle focus, keys and roles. What is left to the page:

- A button with only an icon needs an `aria-label`.
- Every form control needs a `Label`, or a `FormItem` with a `FormLabel`.
- A `Dialog`, `Sheet` or `AlertDialog` needs its title part.
- A `Chart` needs its label parameter, saying what it shows.
- One `h1` a page, and headings in order.

## Pitfalls in `.nwui` files

- Markup runs once. Only `@expressions`, `@if`, `@switch` and `@foreach` follow signals.
- A template, a branch and a loop body have exactly one root element. `@if` cannot be the root: put an element around it.
- Do not name a component's namespace the same as the app's: `Button` and `Label` would hide the `Html` methods.
- There is no time zone: `DateTime.Now` and `DateTime.Today` are UTC. An app with a `Calendar` or `DatePicker` sets
  `CalendarClock.Today` when it starts: https://github.com/matengo/NetWasm.UI.Kit/blob/main/docs/dates.md.
- Links inside the app are `<Link href="/path">`, not `<a>`.

Everything in one file: https://matengo.github.io/NetWasm.UI.Kit/llms-full.txt.
The framework's own: https://matengo.github.io/NetWasm.UI/llms-full.txt.
