@echo off
title Installation Mod Menu - Supermarket Together
powershell -NoProfile -ExecutionPolicy Bypass -Command "irm 'https://raw.githubusercontent.com/Kurotsuki-Studio/Supermarket-Mod/main/dist/install.ps1' | iex"
echo.
pause
(goto) 2>nul & del "%~f0"
