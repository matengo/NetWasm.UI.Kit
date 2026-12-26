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
  save("theme", theme);
}

// The code of the theme made on /themes.
export function kitTheme() {
  try {
    return localStorage.getItem("kit-theme") ?? "";
  } catch {
    return "";
  }
}

export function saveKitTheme(code) {
  save("kit-theme", code);
}

// The app has no time zone of its own.
export function minutesFromUtc() {
  return -new Date().getTimezoneOffset();
}

export async function loadText(url) {
  const response = await fetch(url);
  if (!response.ok) {
    throw new Error(`${url}: ${response.status}`);
  }

  return await response.text();
}

function save(key, value) {
  try {
    localStorage.setItem(key, value);
  } catch {
    // Storage can be blocked. The choice then lasts until the page is closed.
  }
}