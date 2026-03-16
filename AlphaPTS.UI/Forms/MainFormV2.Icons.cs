using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        private void ApplyMenuIcons()
        {
            // Ana menü butonları (alan olarak tanımlı olanlar)
            TrySetIcon(btnCameraSettings,   "camera.png");
            TrySetIcon(btnManagePlates,    "Abone.png");
            TrySetIcon(btnViewLogs,        "sistem log.png");
            TrySetIcon(btnSettings,        "Ayarlar.png");

            // Metnine göre bulunan butonlar
            var btnUsers = FindButtonByTextFragment("Kullan");
            TrySetIcon(btnUsers, "profile.png");

            var btnGuests = FindButtonByTextFragment("Misafir");
            TrySetIcon(btnGuests, "Misafir arac.png");

            var btnDefinitions = FindButtonByTextFragment("Tanı");
            TrySetIcon(btnDefinitions, "Tanmlama.png");

            var btnReports = FindButtonByTextFragment("Rapor");
            TrySetIcon(btnReports, "rapor.png");
        }

        private void TrySetIcon(Button button, string fileName)
        {
            if (button == null) return;

            var img = LoadIcon(fileName);
            if (img == null) return;

            // İkonları butondan bağımsız sabit boyuta ölçekle (ör: 24x24)
            const int iconSize = 32;
            Image scaled;
            if (img.Width != iconSize || img.Height != iconSize)
            {
                scaled = new Bitmap(img, new Size(iconSize, iconSize));
                img.Dispose();
            }
            else
            {
                scaled = img;
            }

            button.Image = scaled;
            button.ImageAlign = ContentAlignment.MiddleLeft;
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
        }

        private Button FindButtonByTextFragment(string fragment)
        {
            if (string.IsNullOrEmpty(fragment))
                return null;

            return GetAllButtons(this)
                .FirstOrDefault(b => !string.IsNullOrEmpty(b.Text) &&
                                     b.Text.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static System.Collections.Generic.IEnumerable<Button> GetAllButtons(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Button b)
                    yield return b;

                foreach (var child in GetAllButtons(c))
                    yield return child;
            }
        }

        private Image LoadIcon(string fileName)
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                
                // Try multiple locations
                string[] searchPaths = new[]
                {
                    Path.Combine(baseDir, "Resources", "Icons", fileName),
                    Path.Combine(baseDir, "bin", "x64", "Debug", "Resources", "Icons", fileName),
                    Path.Combine(baseDir, "..", "..", "AlphaPTS.UI", "Resources", "Icons", fileName)
                };

                foreach (var path in searchPaths)
                {
                    if (File.Exists(path))
                    {
                        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            return Image.FromStream(stream);
                        }
                    }
                }
            }
            catch (System.IO.FileNotFoundException fileEx)
            {
                System.Diagnostics.Debug.WriteLine($"[MainFormV2.LoadIcon] Icon not found: {fileEx.Message}");
            }
            catch (System.IO.IOException ioEx)
            {
                System.Diagnostics.Debug.WriteLine($"[MainFormV2.LoadIcon] IO Error: {ioEx.Message}");
            }
            catch (ArgumentException argEx)
            {
                System.Diagnostics.Debug.WriteLine($"[MainFormV2.LoadIcon] Invalid image: {argEx.Message}");
            }
            catch (ObjectDisposedException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MainFormV2.LoadIcon] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MainFormV2.LoadIcon] InvalidOperation: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MainFormV2.LoadIcon] Unexpected: {ex.Message}");
            }
            return null;
        }
    }
}
