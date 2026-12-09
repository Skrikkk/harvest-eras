"use strict";
const { contextBridge, ipcRenderer } = require("electron");
contextBridge.exposeInMainWorld("farmDesktop", {
  idleSeconds: () => ipcRenderer.invoke("farm:idle"),
  togglePin: () => ipcRenderer.invoke("farm:pin")
});
