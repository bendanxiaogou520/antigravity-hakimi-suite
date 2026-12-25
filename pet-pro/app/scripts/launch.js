'use strict';

const fs = require('fs');
const path = require('path');
const os = require('os');
const { spawn } = require('child_process');

const appDir = path.resolve(__dirname, '..');
const candidates = [
  path.join(appDir, 'electron', 'electron.exe'),
  path.join(os.homedir(), '.dsh', 'electron', 'electron.exe'),
  path.join(appDir, 'node_modules', 'electron', 'dist', 'electron.exe'),
];

const electronExe = candidates.find((p) => fs.existsSync(p));
if (!electronExe) {
  console.error('Electron runtime not found. Checked:', candidates.join(', '));
  process.exit(1);
}

const child = spawn(electronExe, [appDir], {
  detached: true,
  stdio: 'ignore',
  windowsHide: false,
});
child.unref();
console.log('Launched HakimiPet Pro via:', electronExe);
