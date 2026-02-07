@echo off
echo Building QueryGetter as Standalone Executable...
echo.

echo Building Self-Contained Release (no runtime required)...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

echo.
echo Build complete! Files are in: bin\Release\net5.0-windows\win-x64\publish\
echo.
echo Note: This creates a larger executable but includes everything needed.
echo.
pause

