// [JSImport] module "kit.site" (see Shared/SiteJs.cs).

export function copyText(text) {
  navigator.clipboard?.writeText(text).catch(() => {});
}

// index.html decides the theme before the app loads, so the page doesn't flash.
export function isDark() {
  return document.documentElement.style.colorScheme === "dark";
}

export function saveTheme(dark) {
  const theme = dark ? "dark" : "light";
  document.documentElement.style.colorScheme = theme;
  try {
    localStorage.setItem("theme", theme);
  } catch {
    // Storage can be blocked. The choice then lasts until the page is closed.
  }
}