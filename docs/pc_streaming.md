# PC streaming

Quest typing can be sent to a paired Windows PC. The public tutorial APK leaves streaming off.

## Windows

1. Build `LextingBackgroundService` (`dotnet build LextingBackgroundService/LextingBackgroundService.csproj -c Release`).
2. Run `LextingBackgroundService.exe` in the logged-in Windows session.
3. The tray icon opens a pairing window with a 6-digit code and a QR code.
4. Allow UDP port `17825` on the private network if Windows Firewall asks.
5. Use the tray menu to stop typing, show pairing again, unpair, or exit.

The service types into whichever Windows field is focused. It stores its identity with Windows DPAPI for the current user.

## Quest

Streaming is the `streamTextToPc` flag on `LextingOutputManager` in the scene. Leave it off for `tutorial_demo.apk`.

When the flag is on:

1. Start the Windows service first.
2. Put on the headset. The build uses passthrough, and the output canvas stays hidden.
3. On the one-time pairing screen, type the 6-digit code. If discovery misses the PC, type the PC IP address, then the code.
4. After pairing, type with the widget. Characters, backspace, Enter, caret movement, selection, and the clipboard hotkeys go to the PC as keystrokes. The headset does not read or rewrite the PC document.

The headset stores its identity in the app's private storage.

## Security

Pairing is required. Text packets use X25519, AES-GCM, a sequence number, and a fresh nonce. Unpaired, replayed, or altered packets type nothing.
