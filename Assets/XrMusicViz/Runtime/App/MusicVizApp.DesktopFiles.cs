#if !UNITY_EDITOR && (UNITY_STANDALONE_LINUX || UNITY_STANDALONE_WIN)
using System;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace XrMusicViz.App
{
    public sealed partial class MusicVizApp
    {
#if UNITY_STANDALONE_LINUX
        static string LinuxPicker => System.IO.File.Exists("/usr/bin/zenity") ? "/usr/bin/zenity" :
            System.IO.File.Exists("/usr/bin/kdialog") ? "/usr/bin/kdialog" : null;

        static System.Collections.IEnumerator PickLinuxTrack(Action<string> done)
        {
            Process dialog = null;
            string picker = LinuxPicker;
            try
            {
                if (picker != null)
                    dialog = Process.Start(new ProcessStartInfo
                    {
                        FileName = picker,
                        Arguments = picker.EndsWith("zenity", StringComparison.Ordinal)
                            ? "--file-selection --title=\"Open a track\" --file-filter=\"Audio | *.mp3 *.wav *.ogg *.MP3 *.WAV *.OGG\""
                            : "--getopenfilename . \"*.mp3 *.wav *.ogg *.MP3 *.WAV *.OGG\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = true
                    });
            }
            catch (Exception) { /* Show the common retry action below. */ }
            if (dialog == null) { done(""); yield break; }
            using (dialog)
            {
                while (!dialog.HasExited) yield return null;
                done(dialog.ExitCode == 0 ? dialog.StandardOutput.ReadToEnd().TrimEnd('\r', '\n') :
                    dialog.ExitCode == 1 ? null : "");
            }
        }
#elif UNITY_STANDALONE_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        sealed class OpenFileName
        {
            public int size;
            public IntPtr owner, instance;
            public IntPtr filter;
            public IntPtr customFilter;
            public int maxCustomFilter, filterIndex = 1;
            public IntPtr file;
            public int maxFile = 32768;
            public IntPtr fileTitle;
            public int maxFileTitle;
            public IntPtr initialDirectory;
            public string title = "Open a track";
            public int flags = 0x80000 | 0x1000 | 0x800 | 0x8; // Explorer, file/path must exist, keep cwd.
            public ushort fileOffset, extensionOffset;
            public IntPtr defaultExtension, data, hook, templateName, reserved;
            public int reservedValue, flagsEx;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern bool GetOpenFileNameW([In, Out] OpenFileName options);

        [DllImport("comdlg32.dll")]
        static extern uint CommDlgExtendedError();

        static string PickWindowsTrack()
        {
            var dialog = new OpenFileName();
            try
            {
                dialog.size = Marshal.SizeOf(typeof(OpenFileName));
                dialog.filter = Marshal.StringToHGlobalUni("Audio files\0*.mp3;*.wav;*.ogg\0\0");
                dialog.file = Marshal.AllocHGlobal(dialog.maxFile * sizeof(char));
                Marshal.WriteInt16(dialog.file, 0);
                if (GetOpenFileNameW(dialog)) return Marshal.PtrToStringUni(dialog.file);
                return CommDlgExtendedError() == 0 ? null : "";
            }
            catch (Exception) { return ""; }
            finally
            {
                Marshal.FreeHGlobal(dialog.file);
                Marshal.FreeHGlobal(dialog.filter);
            }
        }
#endif
    }
}
#endif
