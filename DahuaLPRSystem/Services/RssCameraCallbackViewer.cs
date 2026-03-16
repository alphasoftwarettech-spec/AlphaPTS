using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AlphaPTS.Services
{
    /// <summary>
    /// ✅ KÖKLÜ ÇÖZÜM: RssCamera SDK Callback Preview
    /// FFmpeg yerine SDK'nın direkt frame callback'ini kullan
    /// Avantajlar:
    /// - Sıfır gidiş/geliş (native stream)
    /// - Düşük latency
    /// - Stabil bağlantı
    /// </summary>
    public class RssCameraCallbackViewer : IDisposable
    {
        private PictureBox _pictureBox;
        private IntPtr _sessionId = IntPtr.Zero;
        private bool _isRunning;
        
        // SDK Callback delegates
        private delegate int VideoRenderCallback(IntPtr videoData, IntPtr userParam);
        private VideoRenderCallback _videoRenderDelegate;

        public event EventHandler<Exception> OnError;
        public event EventHandler<string> OnLog;

        public bool IsRunning => _isRunning;

        public RssCameraCallbackViewer(PictureBox pictureBox)
        {
            _pictureBox = pictureBox ?? throw new ArgumentNullException(nameof(pictureBox));
            _videoRenderDelegate = new VideoRenderCallback(VideoRenderCallbackHandler);
        }

        /// <summary>
        /// ✅ SDK Callback ile preview başlat
        /// </summary>
        public bool StartPreview(IntPtr deviceId, int channel)
        {
            if (_isRunning)
                StopPreview();

            try
            {
                // Preview parametrelerini hazırla
                var previewParam = new PreviewParam
                {
                    channel = channel,
                    stream_type = 0, // Main stream
                    flags = 0
                };

                // SDK callback'i çağır
                _sessionId = NativeMethods.rs_start_preview(ref previewParam, 
                    _videoRenderDelegate, 
                    IntPtr.Zero);

                if (_sessionId == IntPtr.Zero)
                {
                    LogMessage("Preview başlatılamadı");
                    return false;
                }

                _isRunning = true;
                LogMessage($"Preview başladı - Channel: {channel}");
                return true;
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return false;
            }
        }

        /// <summary>
        /// ✅ Preview durdur
        /// </summary>
        public void StopPreview()
        {
            if (!_isRunning || _sessionId == IntPtr.Zero)
                return;

            try
            {
                NativeMethods.rs_stop_preview(_sessionId);
                _isRunning = false;
                _sessionId = IntPtr.Zero;
                LogMessage("Preview durduruldu");
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        /// <summary>
        /// ✅ SDK Frame Callback Handler
        /// Her frame geldiğinde SDK tarafından çağrılır
        /// </summary>
        private int VideoRenderCallbackHandler(IntPtr videoData, IntPtr userParam)
        {
            try
            {
                if (videoData == IntPtr.Zero || !_isRunning)
                    return 0;

                // Video data'yı struct'a dönüştür
                var videoFrame = (RS_VIDEO_DATA)Marshal.PtrToStructure(videoData, typeof(RS_VIDEO_DATA));

                // Frame'i Bitmap'e dönüştür ve göster
                DisplayFrame(videoFrame);

                return 0; // Success
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
                return -1;
            }
        }

        /// <summary>
        /// ✅ Frame'i PictureBox'da göster
        /// </summary>
        private void DisplayFrame(RS_VIDEO_DATA videoData)
        {
            try
            {
                uint width = videoData.dec_frame_head.uWidth;
                uint height = videoData.dec_frame_head.uHeight;
                uint frameLen = videoData.dec_frame_head.uFrameLen;

                if (width == 0 || height == 0 || frameLen == 0)
                    return;

                // Frame buffer'ından Bitmap oluştur
                if (videoData.buf != IntPtr.Zero && frameLen > 0)
                {
                    byte[] frameData = new byte[frameLen];
                    Marshal.Copy(videoData.buf, frameData, 0, (int)frameLen);

                    using (var ms = new System.IO.MemoryStream(frameData))
                    {
                        using (var img = Image.FromStream(ms))
                        {
                            var bitmap = new Bitmap(img);

                            // UI thread'e post et
                            if (_pictureBox.InvokeRequired)
                            {
                                _pictureBox.BeginInvoke(new Action(() =>
                                {
                                    if (!_pictureBox.IsDisposed)
                                    {
                                        var oldImage = _pictureBox.Image;
                                        _pictureBox.Image = bitmap;
                                        oldImage?.Dispose();
                                    }
                                }));
                            }
                            else if (!_pictureBox.IsDisposed)
                            {
                                var oldImage = _pictureBox.Image;
                                _pictureBox.Image = bitmap;
                                oldImage?.Dispose();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                OnError?.Invoke(this, ex);
            }
        }

        private void LogMessage(string message)
        {
            OnLog?.Invoke(this, $"[RssCamera Callback] {message}");
        }

        public void Dispose()
        {
            StopPreview();
            _pictureBox = null;
        }
    }

    /// <summary>
    /// ✅ Native SDK Methods
    /// </summary>
    public static class NativeMethods
    {
        [DllImport("RSSDKWrapper.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr rs_start_preview(
            ref PreviewParam param,
            Delegate videoRenderCallback,
            IntPtr userParam);

        [DllImport("RSSDKWrapper.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int rs_stop_preview(IntPtr sessionId);
    }

    /// <summary>
    /// ✅ SDK Structures (from SDK_Demo_CSHARP/SDKWrapper.cs)
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PreviewParam
    {
        public int channel;
        public int stream_type;
        public int flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RS_FRAME_HEAD
    {
        public uint FrameNo;
        public uint FrameTag;
        public uint FrameType;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RS_DEC_FRAME_HEAD
    {
        public uint uWidth;
        public uint uHeight;
        public uint uFrameLen;
        public uint uFrameRate;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RS_VIDEO_DATA
    {
        public RS_FRAME_HEAD frame_head;
        public RS_DEC_FRAME_HEAD dec_frame_head;
        public IntPtr buf;
    }
}
