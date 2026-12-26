@echo off
chcp 65001 >nul
title ngrok - HAKUDA (đừng đóng cửa sổ này)

where ngrok >nul 2>nul
if errorlevel 1 (
    echo Máy này chưa cài ngrok. Cài bằng lệnh: winget install ngrok -s msstore
    goto end
)

tasklist /fi "imagename eq ngrok.exe" | find /i "ngrok.exe" >nul
if not errorlevel 1 (
    echo ngrok đang chạy sẵn trên máy này rồi, không cần mở thêm.
    goto end
)

netstat -ano -p tcp | findstr /r /c:":64381 .*LISTENING" >nul
if errorlevel 1 (
    echo Web chưa chạy ở cổng 64381. Hãy chạy web trong Visual Studio bằng cấu hình "Hakuda (ngrok)".
    echo Bấm phím bất kỳ để vẫn mở ngrok, web chạy sau cũng được.
    pause >nul
)

ngrok http https://localhost:64381
echo.
echo ngrok đã dừng. Nếu báo "already online" thì ngrok đang mở ở máy khác, hãy tắt nó đi rồi chạy lại.

:end
echo.
echo Bấm phím bất kỳ để đóng cửa sổ.
pause >nul