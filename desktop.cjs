"use strict";
// 261213 AMD#2 · v0.3.1
const { app, BrowserWindow, ipcMain, powerMonitor, screen } = require("electron");
const path = require("node:path");

let window;
let pinned = false;
ipcMain.handle("farm:idle", () => powerMonitor.getSystemIdleTime());
ipcMain.handle("farm:pin", () => {
  if (!window || window.isDestroyed()) return false;
  pinned = !pinned;
  window.setAlwaysOnTop(pinned);
  return pinned;
});

function openFarm() {
  const area = screen.getPrimaryDisplay().workArea;
  const width = Math.min(1060, area.width);
  const height = Math.min(790, area.height);
  window = new BrowserWindow({
    width, height, x: area.x + Math.floor((area.width - width) / 2),
    y: area.y + area.height - height,
    minWidth: 540, minHeight: 340, backgroundColor: "#e9ead8",
    autoHideMenuBar: true, title: "拾穗纪",
    webPreferences: {
      preload: path.join(__dirname, "preload.cjs"),
      contextIsolation: true, sandbox: true, nodeIntegration: false, backgroundThrottling: false
    }
  });
  window.webContents.setWindowOpenHandler(() => ({ action: "deny" }));
  window.webContents.on("will-navigate", event => event.preventDefault());
  const smoke = process.env.HARVEST_SMOKE === "1";
  if (smoke) {
    const watchdog = setTimeout(() => app.exit(1), 15000);
    window.webContents.once("did-finish-load", async () => {
      try {
        const ready = await window.webContents.executeJavaScript(
          '(() => { document.querySelector("#planOpen").click(); const ok = document.querySelector("#plan").open && document.querySelectorAll(".plotChoice").length === 4; document.querySelector("#planClose").click(); return Boolean(ok && window.farmDesktop && document.querySelector("#task h2") && document.querySelector("#desktop-tools")?.hidden === false); })()'
        );
        clearTimeout(watchdog);
        app.exit(ready ? 0 : 1);
      } catch { app.exit(1); }
    });
  }
  window.loadFile("index.html");
}
if (!app.requestSingleInstanceLock()) app.quit();
else {
  app.on("second-instance", () => {
    if (window?.isMinimized()) window.restore();
    window?.focus();
  });
  app.whenReady().then(openFarm);
  app.on("window-all-closed", () => app.quit());
}
