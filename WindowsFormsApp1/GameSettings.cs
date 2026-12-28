using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public static class GameSettings
    {
        public static bool Fullscreen = false;
        public static bool Sound = true;
        public static bool ScreenShake = true;

        private static string FilePath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiniMario_settings.txt");

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                string[] s = File.ReadAllLines(FilePath);
                if (s.Length < 3) return;
                Fullscreen = s[0] == "1";
                Sound = s[1] == "1";
                ScreenShake = s[2] == "1";
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static void Save()
        {
            try
            {
                File.WriteAllLines(FilePath, new[]
                {
                    Fullscreen ? "1" : "0",
                    Sound ? "1" : "0",
                    ScreenShake ? "1" : "0"
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static void ApplyWindow(Form form)
        {
            if (form == null || form.IsDisposed) return;
            form.MinimumSize = Size.Empty;
            form.MaximumSize = Size.Empty;
            Screen screen = Screen.FromControl(form);
            form.WindowState = FormWindowState.Normal;

            if (Fullscreen)
            {
                form.FormBorderStyle = FormBorderStyle.None;
                form.Bounds = screen.Bounds;
            }
            else
            {
                form.FormBorderStyle = FormBorderStyle.Sizable;
                form.ClientSize = new Size(1067, 600);
                Rectangle a = screen.WorkingArea;
                form.Location = new Point(a.X + (a.Width - form.Width) / 2, a.Y + (a.Height - form.Height) / 2);
            }
            form.Invalidate();
        }
    }
}
