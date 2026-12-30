#!/bin/bash
# Builds the Windows app and installer on Linux.
# Needs: mono-devel (reference assemblies), dotnet-sdk-8.0 (compiler), nsis (installer).
set -e
cd "$(dirname "$0")"
R=/usr/lib/mono/4.7.2-api
mkdir -p out
dotnet /usr/lib/dotnet/sdk/8.0.*/Roslyn/bincore/csc.dll -nologo -noconfig -nostdlib -langversion:5 -target:winexe -platform:anycpu -optimize+ -debug- -deterministic \
  -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll -r:$R/System.Drawing.dll -r:$R/System.Windows.Forms.dll -r:$R/System.Web.Extensions.dll -r:$R/System.Security.dll -r:$R/System.Management.dll \
  -win32icon:assets/app.ico -win32manifest:src/app.manifest -resource:src/phone.html,phone.html -resource:assets/icon.png,icon.png -resource:assets/icons.png,icons.png -resource:assets/icons.txt,icons.txt -resource:assets/app.ico,app.ico \
  "-out:out/PC Control Panel.exe" src/*.cs
makensis -V2 installer/installer.nsi
