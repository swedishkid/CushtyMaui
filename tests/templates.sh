#!/bin/bash
# Makes an app from each template, and builds it for the desktop and iOS and tries it with no window.
# Usage: tests/templates.sh <folder with the packages> <their version>
set -euo pipefail
packages="$(cd "$1" && pwd)"; version="$2"
# Not the system's temporary folder: on a Mac it is a link, and there .NET makes an iOS app with nothing in it.
work="$(mktemp -d "$HOME/.cushty-templates.XXXXXX")"; trap 'rm -rf "$work"' EXIT
cd "$work"
cat > nuget.config <<X
<configuration>
  <config><add key="globalPackagesFolder" value="$work/packages" /></config>
  <packageSources><clear /><add key="local" value="$packages" /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources>
</configuration>
X
new() { dotnet new "$@" --debug:custom-hive "$work/hive"; }
new install "$packages/CushtyMaui.Templates.$version.nupkg"
new cushtymaui -n My-Maui.App
new cushtymaui -n DesktopOnly --ios false
new cushty-file -n my-file
test ! -e DesktopOnly/DesktopOnly.iOS
if grep -rnE 'CUSHTY_VERSION|stamped|CushtyMaui.App1|CushtyFile.App1|AppNamespace|AppClass|appbundlename|#if|#endif' --exclude-dir=docs My-Maui.App DesktopOnly my-file; then echo 'templates: text that should be gone'; exit 1; fi
for app in My-Maui.App DesktopOnly my-file; do
  for file in README.md AGENTS.md CLAUDE.md docs/cushtyui.md docs/calls.txt docs/CUSHTYUI-LICENSE.txt; do test -s "$app/$file"; done
done
if grep -n 'iOS' DesktopOnly/README.md; then echo 'templates: text that should be gone'; exit 1; fi
dotnet build DesktopOnly/DesktopOnly.slnx
dotnet run --project My-Maui.App/My-Maui.App -- --headless -c 'click "Click me" button; click "Clicked once" button; check' | tee maui.log
grep -q 'no problems' maui.log
dotnet build My-Maui.App/My-Maui.App.iOS
test -x My-Maui.App/My-Maui.App.iOS/bin/Debug/net11.0-ios/iossimulator-arm64/My-Maui.AppiOS.app/My-Maui.AppiOS
(cd my-file && dotnet run --no-cache my-file.cs -- --headless -c 'click "More" button; check') | tee file.log
grep -q 'no problems' file.log
(cd my-file && dotnet build --no-cache my-file.cs -p:Ios=true) | tee ios.log
test -x "$(sed -n 's/^ *my-file.cs -> \(.*\)\.dll$/\1/p' ios.log | tail -1).app/my-file"
# What the READMEs say about publishing, for this computer.
rid="$(dotnet --info | sed -n 's/^ *RID: *//p' | head -1)"
(cd My-Maui.App && dotnet publish My-Maui.App -r "$rid" --self-contained -p:PublishSingleFile=true -o publish/here)
(cd my-file && dotnet publish my-file.cs -r "$rid" --self-contained -p:PublishSingleFile=true -o publish/here)
for app in My-Maui.App my-file; do "$app/publish/here/$app" --headless -c 'check' | tee check.log; grep -q 'no problems' check.log; done
echo "templates: all good"
