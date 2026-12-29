# Third-party notices

CushtyMaui and CushtyApps are under the MIT licence in `LICENSE`. They use CushtyUI as a package, and parts of their
window hosts (`CushtyScreen.cs`, `CushtyWindow.cs`) follow CushtyUI's own. CushtyApps also holds CushtyUI's browser
host, copied from its version 0.2.0 with touch input, phone keyboards, the app's own fonts
and emoji added (`src/CushtyApps/Web/CushtyUI.Web` and
`src/CushtyApps/Web/page/_content`). All of it is under this licence:

> MIT License
>
> Copyright (c) 2026 Geevo
>
> Permission is hereby granted, free of charge, to any person obtaining a copy
> of this software and associated documentation files (the "Software"), to deal
> in the Software without restriction, including without limitation the rights
> to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
> copies of the Software, and to permit persons to whom the Software is
> furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all
> copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
> IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
> FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
> AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
> LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
> OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
> SOFTWARE.

An app that has MAUI drawn as HTML (`CushtyMauiWeb.RunAsync`) uses [Platform.Maui.Web](https://github.com/shinyorg/mauiplatforms) as a package. It is under
the MIT licence too, Copyright (c) 2026 Allan Ritchie.

## If you give an app to others

An app built on these packages contains CushtyUI, which has code made from other libraries, FreeType and Hunspell (under
the Mozilla Public License 1.1) among them. Include CushtyUI's
[THIRD-PARTY-NOTICES.md](https://github.com/Geevo/CushtyUI/blob/main/THIRD-PARTY-NOTICES.md), also found in its package,
with your app.
