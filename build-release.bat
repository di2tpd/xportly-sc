@echo off
echo Building QueryGetter for distribution...
echo.

echo Building Framework-Dependent Release (requires .NET Runtime)...
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=false

echo.
echo Build complete! Files are in: bin\Release\net5.0-windows\win-x64\publish\
echo.
echo Note: Users will need to install .NET 5.0 Desktop Runtime separately.
echo.
pause

