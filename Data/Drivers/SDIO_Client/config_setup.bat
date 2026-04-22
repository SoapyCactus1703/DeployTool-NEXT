@echo off
chcp 65001 >nul
echo ========================================
echo   SDIO 部署配置工具
echo ========================================
echo.

set /p SERVER_IP="请输入服务器IP地址 (例如: 192.168.1.100): "
set /p SHARE_NAME="请输入共享名称 (默认: SDIO): "

if "%SHARE_NAME%"=="" set SHARE_NAME=SDIO

echo.
echo 正在配置客户端...

set CFG_FILE=%~dp0sdio.cfg

(
echo "-drp_dir:\\%SERVER_IP%\%SHARE_NAME%\drivers"
echo "-index_dir:\\%SERVER_IP%\%SHARE_NAME%\indexes\SDIO"
echo "-output_dir:logs"
echo "-data_dir:tools\SDIO"
echo "-log_dir:logs"
echo.
echo "-finish_cmd:"
echo "-finishrb_cmd:"
echo "-finish_upd_cmd:"
echo.
echo "-lang:Chinese (Simplified)"
echo "-theme:(default)"
echo -hintdelay:500
echo -license:1
echo -wndwx:1094
echo -wndwy:780
echo -wndsc:1
echo -scale:256
echo -filters:1186
echo.
echo -port:50171
echo -downlimit:0
echo -uplimit:0
echo -connections:0
) > "%CFG_FILE%"

echo 配置完成！
echo.
echo 服务器: \\%SERVER_IP%\%SHARE_NAME%
echo.

set BAT_FILE=%~dp0run_sdio.bat
(
echo @echo off
echo chcp 65001 ^>nul
echo title SDIO 驱动安装工具 - 网络版
echo.
echo set SERVER_IP=%SERVER_IP%
echo set SHARE_NAME=%SHARE_NAME%
echo.
echo echo ========================================
echo echo   SDIO 驱动安装工具 - 网络版
echo echo ========================================
echo echo.
echo.
echo echo [1/3] 检查网络连接...
echo ping -n 1 %SERVER_IP% ^>nul 2^>^&1
echo if errorlevel 1 ^(
echo     echo [错误] 无法连接到驱动服务器 %SERVER_IP%
echo     pause
echo     exit /b 1
echo ^)
echo echo       服务器连接正常
echo.
echo echo.
echo echo [2/3] 映射网络驱动器...
echo net use Z: "\\%SERVER_IP%\%SHARE_NAME%" /persistent:no 2^>nul
echo if errorlevel 1 ^(
echo     echo [错误] 无法映射网络驱动器
echo     pause
echo     exit /b 1
echo ^)
echo echo       网络驱动器映射成功
echo.
echo echo.
echo echo [3/3] 启动 SDIO...
echo.
echo if exist "%%~dp0SDIO_x64_R829.exe" ^(
echo     start "" "%%~dp0SDIO_x64_R829.exe"
echo ^) else if exist "%%~dp0SDIO_R829.exe" ^(
echo     start "" "%%~dp0SDIO_R829.exe"
echo ^) else if exist "Z:\SDIO_x64_R829.exe" ^(
echo     start "" "Z:\SDIO_x64_R829.exe"
echo ^)
echo.
echo timeout /t 3 ^>nul
echo c:
echo net use Z: /delete 2^>nul
) > "%BAT_FILE%"

echo 启动脚本已更新！
echo.
pause
