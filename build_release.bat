dotnet publish -c Release -r win-x64 /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:IncludeAllContentForSelfExtract=true /p:PublishTrimmed=false --self-contained true

rem copy /Y hubw_locker\bin\Release\net10.0-windows10.0.19041.0\win-x64\publish\hubw_locker.exe %USERPROFILE%\Desktop\hubw_locker.exe