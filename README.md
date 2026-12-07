mh2-input-fix
=============

Fixes key rebinding in the PC version of Manhunt 2 (Options -> Controls).
Select an action, press Enter, then press a new key. The new binding works in
game and is still there after a restart (see Known limitations).

The game is not included. The installer patches your own copy.

Supported version
-----------------

Only this build of Manhunt2.exe can be patched:

    Size:    3,231,744 bytes
    SHA256:  f90f02454240d09058d0cc8e975d741652bfbea6e1de9e5e61c0fdbafb685441

To check your file, run this in the game folder:

    certutil -hashfile Manhunt2.exe SHA256

If the hash is different, the installer leaves the file untouched.

Install
-------

1. Download Mh2InputFix.exe (requires .NET Framework 4).
2. Close the game and run it.
3. Select the game folder (the one with Manhunt2.exe) and click Install.

To uninstall, click Uninstall in the same window.

Build from source
-----------------

    %WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe /target:winexe /out:Mh2InputFix.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll Mh2InputFix.cs

Good to know
------------

- Only Manhunt2.exe is changed. A backup is saved to
  <game>\_mh2_inputfix_backup, and uninstalling moves it back.
- If the game is in a protected folder such as Program Files, run the installer
  as administrator.

Known limitations
-----------------

- Bindings for the second control layout (arrows and numpad) are not saved
  between launches.
- Mouse buttons cannot be bound.
- Enter, ESC and the arrow keys cannot be bound.
- Duplicate bindings are not handled.

Disclaimer
----------

Use at your own risk and keep a backup of your game.
