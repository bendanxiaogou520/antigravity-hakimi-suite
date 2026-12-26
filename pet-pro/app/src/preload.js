'use strict';

const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('hakimiAPI', {
  // Pet window APIs
  getInitData: () => ipcRenderer.invoke('pet:get-init'),
  reportState: (state) => ipcRenderer.send('pet:report-state', state),
  setIgnoreMouse: (ignore) => ipcRenderer.send('pet:set-ignore-mouse', ignore),
  moveWindow: (x, y) => ipcRenderer.send('pet:move-window', { x, y }),
  openSettings: () => ipcRenderer.send('ui:open-settings'),
  toggleSleep: (petId) => ipcRenderer.send('pet:toggle-sleep', petId),
  triggerToy: (kind) => ipcRenderer.send('toy:trigger', kind),
  sendToyEvent: (evt) => ipcRenderer.send('toy:event', evt),
  spawnPet: (packId) => ipcRenderer.invoke('pets:add', packId),
  removePet: (petId) => ipcRenderer.invoke('pets:remove', petId),
  switchPetPack: (petId, packId) => ipcRenderer.invoke('pets:switch-pack', { petId, packId }),
  summonDuo: () => ipcRenderer.invoke('pets:summon-duo'),
  quitApp: () => ipcRenderer.send('app:quit'),

  // Listeners for pet window
  onCommand: (cb) => ipcRenderer.on('pet:command', (_, data) => cb(data)),
  onConfigUpdate: (cb) => ipcRenderer.on('config:updated', (_, cfg) => cb(cfg)),
  onAudioPeak: (cb) => ipcRenderer.on('audio:peak', (_, peak) => cb(peak)),
  onToyState: (cb) => ipcRenderer.on('toy:state', (_, data) => cb(data)),
  onToyEvent: (cb) => ipcRenderer.on('toy:event', (_, data) => cb(data)),
  onWorkStatus: (cb) => ipcRenderer.on('work:status', (_, data) => cb(data)),

  // Settings window APIs
  getFullState: () => ipcRenderer.invoke('settings:get-state'),
  updateConfig: (patch) => ipcRenderer.invoke('settings:update-config', patch),
  updatePhysics: (patch) => ipcRenderer.invoke('settings:update-physics', patch),
  applyPhysicsPreset: (presetId) => ipcRenderer.invoke('settings:apply-physics-preset', presetId),
  updatePet: (petId, patch) => ipcRenderer.invoke('settings:update-pet', { petId, patch }),
  resetPhysics: () => ipcRenderer.invoke('settings:reset-physics'),
  openPetPackFolder: () => ipcRenderer.send('settings:open-pet-folder'),
  reloadPetPacks: () => ipcRenderer.invoke('settings:reload-packs'),
  closeSettings: () => ipcRenderer.send('settings:close'),

  // Toy overlay & HUD APIs
  reportToyState: (data) => ipcRenderer.send('toy:overlay-update', data),
  onToyCommand: (cb) => ipcRenderer.on('toy:command', (_, data) => cb(data)),
  onToyCursor: (cb) => ipcRenderer.on('toy:cursor', (_, pos) => cb(pos)),
  onHudState: (cb) => ipcRenderer.on('toy:hud-state', (_, data) => cb(data)),
  getHudState: () => ipcRenderer.invoke('toy:get-hud-state'),
});
