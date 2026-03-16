using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AlphaPTS.UI.Services
{
    /// <summary>
    /// Asynchronous image loading service to prevent UI blocking
    /// </summary>
    public static class ImageLoadingService
    {
        /// <summary>
        /// Load image asynchronously into a PictureBox without blocking UI
        /// </summary>
        public static async Task LoadImageAsync(PictureBox pictureBox, string imagePath, Action<Exception> onError = null)
        {
            if (pictureBox == null || string.IsNullOrEmpty(imagePath))
                return;

            try
            {
                // Load image on background thread
                Image loadedImage = await Task.Run(() => LoadImageFromFile(imagePath));

                if (pictureBox.IsDisposed)
                    return;

                // Update UI on main thread
                pictureBox.BeginInvoke(new Action(() =>
                {
                    if (!pictureBox.IsDisposed)
                    {
                        // Dispose old image
                        pictureBox.Image?.Dispose();
                        pictureBox.Image = loadedImage;
                    }
                    else
                    {
                        loadedImage?.Dispose();
                    }
                }));
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
                if (!pictureBox.IsDisposed)
                {
                    pictureBox.BeginInvoke(new Action(() =>
                    {
                        if (!pictureBox.IsDisposed)
                            pictureBox.Image = null;
                    }));
                }
            }
        }

        /// <summary>
        /// Load image from file path (thread-safe)
        /// </summary>
        private static Image LoadImageFromFile(string imagePath)
        {
            if (!File.Exists(imagePath))
                return null;

            // Load image copy to avoid file locking
            using (var originalImage = Image.FromFile(imagePath))
            {
                return new Bitmap(originalImage);
            }
        }

        /// <summary>
        /// Load image bytes asynchronously into a PictureBox
        /// </summary>
        public static async Task LoadImageFromBytesAsync(PictureBox pictureBox, byte[] imageBytes, Action<Exception> onError = null)
        {
            if (pictureBox == null || imageBytes == null || imageBytes.Length == 0)
                return;

            try
            {
                Image loadedImage = await Task.Run(() =>
                {
                    using (var ms = new MemoryStream(imageBytes))
                    {
                        var originalImage = Image.FromStream(ms);
                        return new Bitmap(originalImage);
                    }
                });

                if (pictureBox.IsDisposed)
                    return;

                pictureBox.BeginInvoke(new Action(() =>
                {
                    if (!pictureBox.IsDisposed)
                    {
                        pictureBox.Image?.Dispose();
                        pictureBox.Image = loadedImage;
                    }
                    else
                    {
                        loadedImage?.Dispose();
                    }
                }));
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
                if (!pictureBox.IsDisposed)
                {
                    pictureBox.BeginInvoke(new Action(() =>
                    {
                        if (!pictureBox.IsDisposed)
                            pictureBox.Image = null;
                    }));
                }
            }
        }
    }
}
