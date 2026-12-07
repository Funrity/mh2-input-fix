// Manhunt 2 PC - key rebinding fix installer (inputfix v5)
//
// A small window with Install and Uninstall buttons.
//
// Written for C# 5, so the csc.exe from .NET Framework 4 can build it.

using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;

internal sealed class MainForm : Form
{
    private readonly TextBox folderBox = new TextBox();
    private readonly TextBox logBox = new TextBox();

    private MainForm(string startFolder)
    {
        Text = "Manhunt 2 Input Fix";
        ClientSize = new Size(460, 290);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        var label = new Label { Text = "Game folder (the one with Manhunt2.exe):", AutoSize = true, Location = new Point(12, 12) };

        folderBox.SetBounds(12, 34, 346, 23);
        folderBox.Text = startFolder;

        var browse = new Button { Text = "Browse..." };
        browse.SetBounds(366, 33, 82, 25);
        browse.Click += delegate { Browse(); };

        var install = new Button { Text = "Install" };
        install.SetBounds(12, 68, 214, 32);
        install.Click += delegate { Run(Installer.Install); };

        var uninstall = new Button { Text = "Uninstall" };
        uninstall.SetBounds(234, 68, 214, 32);
        uninstall.Click += delegate { Run(Installer.Uninstall); };

        logBox.Multiline = true;
        logBox.ReadOnly = true;
        logBox.ScrollBars = ScrollBars.Vertical;
        logBox.SetBounds(12, 110, 436, 168);

        Controls.AddRange(new Control[] { label, folderBox, browse, install, uninstall, logBox });
    }

    [STAThread]
    private static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // A folder dropped onto the exe wins; otherwise use the exe's own folder if the game is there.
        string folder = args.Length > 0 ? args[0] : "";
        if (folder.Length == 0 && File.Exists(Path.Combine(Application.StartupPath, Installer.ExeName)))
            folder = Application.StartupPath;

        Application.Run(new MainForm(folder));
    }

    private void Browse()
    {
        using (var dialog = new FolderBrowserDialog())
        {
            dialog.Description = "Select the Manhunt 2 game folder (the one with Manhunt2.exe)";
            dialog.ShowNewFolderButton = false;
            if (dialog.ShowDialog(this) == DialogResult.OK)
                folderBox.Text = dialog.SelectedPath;
        }
    }

    private void Run(Func<string, Action<string>, bool> action)
    {
        logBox.Clear();
        Action<string> log = line => logBox.AppendText(line + Environment.NewLine);
        try
        {
            string game = folderBox.Text.Trim().Trim('"');
            if (game.Length == 0 || !Directory.Exists(game))
            {
                log("Select an existing game folder first.");
                return;
            }
            bool ok = action(Path.GetFullPath(game), log);
            log("");
            log(ok ? "DONE." : "FAILED.");
        }
        catch (UnauthorizedAccessException)
        {
            log("ERROR: access denied. Close the game and run as administrator.");
        }
        catch (Exception e)
        {
            log("ERROR: " + e.Message);
        }
    }
}

internal static class Installer
{
    private const string OrigSha = "f90f02454240d09058d0cc8e975d741652bfbea6e1de9e5e61c0fdbafb685441";
    private const string V5Sha = "bbb083879c0588ac2859225ef556e5d987d3625f8be27252b65d1fa0e5615e63";
    public const string ExeName = "Manhunt2.exe";
    private const string BackupDirName = "_mh2_inputfix_backup";

    private sealed class Patch
    {
        public readonly int Offset;
        public readonly byte[] Old;
        public readonly byte[] New;

        // oldHex == null means the target area must be all zeros.
        public Patch(int offset, string oldHex, string newHex)
        {
            Offset = offset;
            New = FromHex(newHex);
            Old = oldHex == null ? new byte[New.Length] : FromHex(oldHex);
        }
    }

    public static bool Install(string game, Action<string> log)
    {
        string exePath = Path.Combine(game, ExeName);
        if (!File.Exists(exePath))
        {
            log("ERROR: " + ExeName + " not found in this folder.");
            return false;
        }

        byte[] exe = File.ReadAllBytes(exePath);
        string hash = Sha(exe);
        string backupDir = Path.Combine(game, BackupDirName);

        if (hash == V5Sha)
        {
            log("Already patched, nothing to do.");
            if (!File.Exists(Path.Combine(backupDir, ExeName)))
                log("WARNING: there is no backup of the original EXE.");
            return true;
        }
        if (hash != OrigSha)
        {
            log("ERROR: unsupported Manhunt2.exe version. Nothing was changed.");
            return false;
        }

        byte[] patched = BuildPatched(exe);
        if (Sha(patched) != V5Sha)
        {
            log("ERROR: patch result is wrong. Nothing was changed.");
            return false;
        }
        BackupOnce(exePath, backupDir, log);
        WriteReplace(exePath, patched);
        if (Sha(File.ReadAllBytes(exePath)) != V5Sha)
        {
            log("ERROR: verification failed. Restore the EXE from " + backupDir);
            return false;
        }
        log("Manhunt2.exe patched.");
        return true;
    }

    public static bool Uninstall(string game, Action<string> log)
    {
        string exePath = Path.Combine(game, ExeName);
        string backupDir = Path.Combine(game, BackupDirName);
        string backup = Path.Combine(backupDir, ExeName);
        string current = File.Exists(exePath) ? Sha(File.ReadAllBytes(exePath)) : null;

        // Never overwrite a build this installer does not know about.
        if (current != null && current != OrigSha && current != V5Sha)
        {
            log("ERROR: unsupported Manhunt2.exe version. Nothing was changed.");
            return false;
        }
        if (!File.Exists(backup))
        {
            if (current == OrigSha)
            {
                log("Manhunt2.exe is already original.");
                return true;
            }
            log("ERROR: no backup found: " + backup);
            return false;
        }
        if (Sha(File.ReadAllBytes(backup)) != OrigSha)
        {
            log("ERROR: the backup is not the original EXE. Nothing was changed.");
            return false;
        }

        // Copy the backup file itself, so the original modification date comes back too.
        string temp = TempPath(exePath);
        try
        {
            File.Copy(backup, temp);
            Swap(temp, exePath);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
        if (Sha(File.ReadAllBytes(exePath)) != OrigSha)
        {
            log("ERROR: verification failed. The backup was kept: " + backup);
            return false;
        }
        log("Original Manhunt2.exe restored.");

        // The backup is only removed after the restored file has been verified.
        File.SetAttributes(backup, FileAttributes.Normal);
        File.Delete(backup);
        File.Delete(Path.Combine(backupDir, "install.log")); // left by older versions
        if (!Directory.EnumerateFileSystemEntries(backupDir).Any())
            Directory.Delete(backupDir);
        log("Backup removed.");
        return true;
    }

    private static byte[] BuildPatched(byte[] original)
    {
        var patches = new[]
        {
            new Patch(0x15D34D, "885e70", "909090"),
            new Patch(0x164E1E, "7443", "9090"),
            new Patch(0x2374A0, null, HandlerHex),
            new Patch(0x265124, "50114e0050114e", "a0746300697563"),
        };

        var result = (byte[])original.Clone();
        foreach (var p in patches)
        {
            if (!result.Skip(p.Offset).Take(p.Old.Length).SequenceEqual(p.Old))
                throw new InvalidDataException(
                    "Unexpected bytes at offset 0x" + p.Offset.ToString("X") + " - patch not applied.");
            Buffer.BlockCopy(p.New, 0, result, p.Offset, p.New.Length);
        }
        return result;
    }

    private static void BackupOnce(string source, string backupDir, Action<string> log)
    {
        Directory.CreateDirectory(backupDir);
        string target = Path.Combine(backupDir, ExeName);
        if (File.Exists(target))
        {
            log("Backup already exists, keeping it.");
            return;
        }
        File.Copy(source, target);
        log("Backup saved: " + target);
    }

    // Write to a temporary file next to the target, then swap it in.
    private static void WriteReplace(string path, byte[] data)
    {
        string temp = TempPath(path);
        try
        {
            File.WriteAllBytes(temp, data);
            Swap(temp, path);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static string TempPath(string path)
    {
        return Path.Combine(Path.GetDirectoryName(path), ".mh2tmp_" + Guid.NewGuid().ToString("N"));
    }

    private static void Swap(string temp, string path)
    {
        if (File.Exists(path))
        {
            File.SetAttributes(path, FileAttributes.Normal);
            File.Replace(temp, path, null);
        }
        else
        {
            File.Move(temp, path);
        }
    }

    private static string Sha(byte[] data)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }

    private static byte[] FromHex(string hex)
    {
        var bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    private const string HandlerHex =
            "5689ce8b868000000083f8000f8cb500000083f8360f8dac00000080be840000" +
            "00007526b830795400ffd085c075128b0d6cbe7600f7c1000400000f84860000" +
            "00c6868400000001eb7db8a0be76008b0881f9ff000000746e83780400745e83" +
            "f900745983f901745483f91c744f81f99c000000744781f9c8000000743f81f9" +
            "d0000000743781f9cb000000742f81f9cd000000742781f9de000000731f8b15" +
            "e00576006bd236039680000000890c95c8e17600c6868400000000eb0a83c00c" +
            "3d18bf76007c885ec3c6818400000000c3";
}
