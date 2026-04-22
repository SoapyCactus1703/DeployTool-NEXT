@echo off
chcp 65001 >nul
title SDIO 驱动安装工具 - 网络版

set SERVER_IP=172.16.10.85
set SHARE_NAME=G

echo ========================================
echo   SDIO 驱动安装工具 - 网络版
echo ========================================
echo.

echo [1/3] 检查网络连接...
ping -n 1 %SERVER_IP% >nul 2>&1
if errorlevel 1 (
    echo [错误] 无法连接到驱动服务器 %SERVER_IP%
    echo 请检查网络连接或服务器状态
    pause
    exit /b 1
)
echo       服务器连接正常

echo.
echo [2/3] 映射网络驱动器...
net use Z: "\\%SERVER_IP%\%SHARE_NAME%" /persistent:no 2>nul
if errorlevel 1 (
    echo [错误] 无法映射网络驱动器
    echo 请检查共享权限设置
    pause
    exit /b 1
)
echo       网络驱动器映射成功

echo.
echo [3/3] 启动 SDIO...
echo.

if exist "%~dp0SDIO_x64_R829.exe" (
    start "" "%~dp0SDIO_x64_R829.exe"
) else if exist "%~dp0SDIO_R829.exe" (
    start "" "%~dp0SDIO_R829.exe"
) else if exist "Z:\SDIO\SDIO_x64_R829.exe" (
    start "" "Z:\SDIO\SDIO_x64_R829.exe"
) else (
    echo [错误] 找不到 SDIO 主程序
    pause
    exit /b 1
)

timeout /t 3 >nul
c:
net use Z: /delete 2>nul
exit
