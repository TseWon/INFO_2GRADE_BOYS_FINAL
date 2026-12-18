@echo off
cd /d "%~dp0"
if not exist node_modules\ws call npm.cmd ci --ignore-scripts
node start.js
pause