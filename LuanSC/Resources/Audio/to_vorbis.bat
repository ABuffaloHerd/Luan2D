@echo off
rem Converts audio files to Ogg Vorbis, the only format MusicPlayer reads (NVorbis).
rem Drag one or more files onto this script. Each one becomes <name>_vorbis.ogg in this folder.
rem An Opus .ogg also needs this, it has the same extension but NVorbis can't read it.
rem Needs ffmpeg on the PATH. Quality 6 is about 192 kbps, change QUALITY for smaller or better files (0 to 10).

setlocal
set QUALITY=6
rem saved now, shift also moves %0
set "OUT=%~dp0"

where ffmpeg >nul 2>nul
if errorlevel 1 (
    echo ffmpeg not found. Install it, for example: winget install Gyan.FFmpeg.Essentials
    pause
    exit /b 1
)

if "%~1"=="" (
    echo Drag one or more audio files onto this script.
    pause
    exit /b 1
)

:next
if "%~1"=="" goto done

echo.
echo %~nx1 to %~n1_vorbis.ogg
rem -vn drops cover art, it would otherwise go in as a video stream. -n doesn't overwrite.
ffmpeg -hide_banner -loglevel warning -n -i "%~1" -vn -c:a libvorbis -q:a %QUALITY% "%OUT%%~n1_vorbis.ogg"
if errorlevel 1 echo Failed: %~nx1

shift
goto next

:done
echo.
echo Done.
pause
