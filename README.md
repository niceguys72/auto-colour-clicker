# Auto Colour Clicker

A standalone Windows desktop utility that watches a rectangle of visible screen pixels and acts on a matching colour.

## Run

Launch **AutoColourClicker.exe**. The app starts stopped.

1. Choose **Pick colour**. Move the magnifier over the pixel and left-click.
2. Choose **Select area** and drag around the part of the desktop to watch. Esc or right-click cancels either tool.
3. Choose **Left click**, **Right click**, **Double click**, **Move pointer**, or **Detect only**. Try Detect only first to check the reported coordinates.
4. Click the **F8** button to record another key or combination, such as Ctrl+F9. Esc cancels recording. The shortcut is global while the app is open.
5. Press the shortcut to start. Press it again to stop. If the window covers the selected area it minimises on start and returns on stop.

## Matching

The scan runs about every 50 ms after a short startup delay. RGB tolerance is the maximum difference allowed in each channel. Zero requires an exact match. When several pixels match, the app chooses the matching pixel closest to the centre of the rectangle.

By default the app acts once and waits until a scan finds no matching pixels before it can trigger again. Enable **Repeat while visible** for repeated actions. Cooldown is the minimum time between actions in milliseconds, including after a colour reappears.

Clicks move the real pointer. Keep the target visible and avoid placing unrelated windows in the scan area. A matching pixel in any visible window there can trigger an action. Windows may block input to elevated apps or capture of protected content.

Settings are stored in `%LOCALAPPDATA%\AutoColourClicker\settings.xml` on start or exit. Screen captures stay in memory.

## Build and test

On 64-bit Windows with .NET Framework 4.8, run `build.cmd` from the repository. It uses the Windows .NET Framework compiler, runs the matching, trigger and input layout tests, and builds `bin\AutoColourClicker.exe`. No external packages are required.
