# Auto Colour Clicker

A standalone Windows desktop utility that watches a rectangle of visible screen pixels and acts on a matching colour.

**[Download the Windows app](https://github.com/niceguys72/auto-colour-clicker/releases/latest/download/AutoColourClicker.exe)** · [Release notes](https://github.com/niceguys72/auto-colour-clicker/releases)

No installer is needed. To upgrade, close the previous app and run the new executable. Saved preferences carry over.

![Auto Colour Clicker v1.3.0 with Repeat while visible enabled, a 0 ms cooldown, Smart teleport and a 200 ms hover time](preview.png)

## Quick start

Launch **AutoColourClicker.exe**. The app starts stopped.

1. Choose **Pick colour**. Move the magnifier over the pixel and left-click.
2. Choose **Select area** and drag around the part of the desktop to watch. Esc or right-click cancels either tool.
3. Choose **Left click**, **Right click**, **Double click**, **Move pointer**, or **Detect only**. Try Detect only first to check the reported coordinates.
4. For an instant jump with a small nudge, clear **Smooth movement** and check **Smart teleport**. Start with **200 ms** of hover time.
5. Click the **F8** button to record another key or combination, such as Ctrl+F9. Esc cancels recording. The shortcut is global while the app is open.
6. Press the shortcut to start. Press it again to stop. If the window covers the selected area it minimises on start and returns on stop.

## Pointer movement

| Setting | Behaviour |
| --- | --- |
| Smooth movement (default) | The pointer accelerates and slows down over the selected travel time, then waits at the target before clicking. |
| Send mouse events (default) | Sends relative Windows mouse movement events during travel, with an absolute correction if needed. Turn this off for the original cursor positioning method. |
| Hover time | Wait 0-3000 ms after arrival before clicking (default 200 ms). Moving away during this wait cancels the click and stops scanning. |
| Travel time | Choose 100–3000 ms. The default is 300 ms. |
| Smart teleport (optional) | With Smooth movement off, this checkbox replaces Send mouse events. Jump to the match, nudge sideways, return to the matched pixel and wait for Hover time before clicking. The nudge varies with Windows pointer speed. |
| Both movement options off | Jump to the match and act immediately without waiting. |
| Cooldown | Choose 0 to 60,000 ms in 1 ms steps. At 0 ms the next scan can trigger immediately after an action finishes. Scan, movement and hover timing still apply. |

Press the global shortcut during movement to cancel the pending click. The pointer stays where it stopped. **Detect only** never moves the pointer.

The destination is fixed when the scan finds a match. If the target moves or disappears during travel, the click can land on whatever occupies that spot. Use shorter travel times for changing screens. Apps that block synthetic input may still ignore clicks.

### If a target only responds after hovering

Choose **Move pointer** first, clear **Smooth movement** and enable **Smart teleport**. Focus the target window and use the global shortcut to start scanning. Check whether the target highlights. Stop scanning before changing settings.

If the highlight appears, choose **Left click** and try 200-400 ms of hover time. Keep the window focused and the pointer unlocked. If the target never highlights, adding a longer delay alone may not help. The application may ignore simulated mouse events.

## Matching

The scan runs about every 50 ms after a short startup delay. RGB tolerance is the maximum difference allowed in each channel. Zero requires an exact match. Each connected patch of matching pixels is a target. The clicker aims at a matching pixel nearest the centre of that patch. Hollow shapes therefore get a click on the coloured ring.

**Preview** freezes the screen, outlines the selected rectangle in mint and marks the detected aim points with yellow rings (up to 1,000). Press Esc or click to close. If a circle has no marker, check the rectangle and try increasing RGB tolerance slightly. If unrelated objects get markers, narrow the selection or lower the tolerance.

For several circles at once, enable **Repeat while visible**. The scanner visits separate patches in the order their first pixels appear from top to bottom and left to right, then wraps around. It rescans before choosing the next target, so disappearing circles drop out. Touching patches of the same colour count as one target.

By default the app acts once and waits until a scan finds no matching pixels before it can trigger again. Enable **Repeat while visible** for repeated actions. Cooldown is the minimum time between actions in milliseconds, including after a colour reappears.

Clicks move the real pointer. Keep the target visible and avoid placing unrelated windows in the scan area. A matching pixel in any visible window there can trigger an action. Windows may block input to elevated apps or capture of protected content.

Settings are stored in `%LOCALAPPDATA%\AutoColourClicker\settings.xml` on start or exit. Screen captures stay in memory.

## Build and test

On 64-bit Windows with .NET Framework 4.8, run `build.cmd` from the repository. It uses the Windows .NET Framework compiler, runs the matching, trigger and input layout tests, and builds `bin\AutoColourClicker.exe`. No external packages are required.
