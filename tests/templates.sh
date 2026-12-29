#!/bin/bash
# Makes an app from each template, builds it for the desktop, iOS and the web, and tries it with no window.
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
new cushtymaui -n DesktopOnly --ios false --web false
new cushty-file -n my-file
test ! -e DesktopOnly/DesktopOnly.iOS; test ! -e DesktopOnly/DesktopOnly.Web
if grep -rnE 'CUSHTY_VERSION|stamped|CushtyMaui.App1|CushtyFile.App1|AppNamespace|AppClass|appbundlename|<!--#' --exclude-dir=docs My-Maui.App DesktopOnly my-file; then echo 'templates: text that should be gone'; exit 1; fi
for app in My-Maui.App DesktopOnly my-file; do
  for file in README.md AGENTS.md CLAUDE.md docs/cushtyui.md docs/calls.txt docs/CUSHTYUI-LICENSE.txt; do test -s "$app/$file"; done
done
if grep -nE 'iOS|browser|\.Web' DesktopOnly/README.md || grep -nE 'DesktopOnly\.(iOS|Web)' DesktopOnly/AGENTS.md; then echo 'templates: text that should be gone'; exit 1; fi
rid="$(dotnet --info | sed -n 's/^ *RID: *//p' | head -1)"

# A published web app: its page, and the app itself among the files .NET loads.
site() { grep -q "$2" "$1/index.html"; test -s "$1/$3"; test -s "$1/_framework/dotnet.js"; ls "$1/_framework/$4".*.wasm; }

desktop_only() { dotnet build DesktopOnly/DesktopOnly.slnx; }

maui() {
  cd My-Maui.App
  dotnet run --project My-Maui.App -- --headless -c 'click "Click me" button; click "Clicked once" button; check' | tee ../maui.log
  grep -q 'no problems' ../maui.log
  dotnet build My-Maui.App.iOS
  test -x My-Maui.App.iOS/bin/Debug/net11.0-ios/iossimulator-arm64/My-Maui.AppiOS.app/My-Maui.AppiOS
  # What the README says about publishing, for this computer and the web.
  dotnet publish My-Maui.App -r "$rid" --self-contained -p:PublishSingleFile=true -o publish/here
  publish/here/My-Maui.App --headless -c 'check' | tee ../maui.log
  grep -q 'no problems' ../maui.log
  dotnet publish My-Maui.App.Web -o publish/web
  site publish/web/wwwroot 'main.mjs' _content/CushtyUI.Web/cushtyui-web.mjs My-Maui.App.Web
  if ls publish/web/wwwroot/_framework/Platform.Maui.Web.*; then echo 'the site has the HTML views it never uses'; exit 1; fi
}

file() {
  cd my-file
  dotnet run --no-cache my-file.cs -- --headless -c 'click "More" button; check' | tee ../file.log
  grep -q 'no problems' ../file.log
  dotnet build --no-cache my-file.cs -p:Ios=true | tee ../ios.log
  test -x "$(sed -n 's/^ *my-file.cs -> \(.*\)\.dll$/\1/p' ../ios.log | tail -1).app/my-file"
  dotnet publish --no-cache my-file.cs -r "$rid" --self-contained -p:PublishSingleFile=true -o publish/here
  publish/here/my-file --headless -c 'check' | tee ../file.log
  grep -q 'no problems' ../file.log
  dotnet publish --no-cache my-file.cs -p:Web=true -o publish/web
  site publish/web/wwwroot 'main.mjs' _content/CushtyUI.Web/cushtyui-web.mjs my-file
}

# The three apps share nothing but the packages, so they go side by side. What each printed comes out as it ends.
apps=(desktop_only maui file); pids=()
for app in "${apps[@]}"; do (set -euo pipefail; "$app") > "$app.out" 2>&1 & pids+=($!); done
failed=""
for i in "${!apps[@]}"; do
  wait "${pids[$i]}" || failed="$failed ${apps[$i]}"
  echo "=== ${apps[$i]}"; cat "${apps[$i]}.out"
done
if [ -n "$failed" ]; then echo "templates: failed:$failed"; exit 1; fi
echo "templates: all good"
