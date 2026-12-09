[Setup]
AppId=CourseProjectSokolov.SouvenirShop
AppName=Souvenir Shop
AppVersion=1.0
DefaultDirName={localappdata}\Programs\SouvenirShop
DefaultGroupName=Souvenir Shop
PrivilegesRequired=lowest
OutputDir=..\bin
OutputBaseFilename=SouvenirShop_Setup
SetupIconFile=CourseProject_Sokolov\Resources\app.ico
UninstallDisplayIcon={app}\CourseProject_Sokolov.exe

[Files]
Source: "..\bin\CourseProject_Sokolov.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\CourseProject_Sokolov.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\*.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\db\souvenir_shop.sql"; DestDir: "{app}\db"; Flags: ignoreversion
Source: "..\db\Set-DemoUserPassword.ps1"; DestDir: "{app}\db"; Flags: ignoreversion
Source: "..\doc\Пароли.md"; DestDir: "{app}\doc"; Flags: ignoreversion

[Icons]
Name: "{group}\Souvenir Shop"; Filename: "{app}\CourseProject_Sokolov.exe"
