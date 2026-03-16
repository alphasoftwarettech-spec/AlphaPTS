using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.UI.Services
{
    /// <summary>
    /// Manages UI state like fullscreen mode, panel visibility, signal indicators
    /// Extracted from MainFormV2 for better separation of concerns
    /// </summary>
    public class UIStateManager
    {
        private readonly ILogger _logger;
        private readonly Form _mainForm;
        
        // Fullscreen state
        private bool _isFullscreen = false;
        private FormWindowState _previousWindowState;
        private FormBorderStyle _previousBorderStyle;
        private Control _fullscreenControl;
        private Control _fullscreenParent;
        private int _fullscreenIndex;
        private DockStyle _fullscreenDock;
        private Point _fullscreenLocation;
        private Size _fullscreenSize;
        
        // Panel visibility state
        private readonly Dictionary<string, bool> _panelVisibility = new Dictionary<string, bool>();
        
        public bool IsFullscreen => _isFullscreen;
        
        public event EventHandler<bool> OnFullscreenChanged;
        
        public UIStateManager(Form mainForm, ILogger logger = null)
        {
            _mainForm = mainForm ?? throw new ArgumentNullException(nameof(mainForm));
            _logger = logger;
        }
        
        #region Fullscreen Management
        
        /// <summary>
        /// Toggle fullscreen for a control (typically PictureBox)
        /// </summary>
        public void ToggleFullscreen(Control control)
        {
            if (_isFullscreen)
            {
                ExitFullscreen();
            }
            else
            {
                EnterFullscreen(control);
            }
        }
        
        /// <summary>
        /// Enter fullscreen mode for a control
        /// </summary>
        public void EnterFullscreen(Control control)
        {
            if (control == null || _isFullscreen) return;
            
            try
            {
                // Save state
                _fullscreenControl = control;
                _fullscreenParent = control.Parent;
                _fullscreenIndex = _fullscreenParent?.Controls.GetChildIndex(control) ?? 0;
                _fullscreenDock = control.Dock;
                _fullscreenLocation = control.Location;
                _fullscreenSize = control.Size;
                _previousWindowState = _mainForm.WindowState;
                _previousBorderStyle = _mainForm.FormBorderStyle;
                
                // Enter fullscreen
                _mainForm.FormBorderStyle = FormBorderStyle.None;
                _mainForm.WindowState = FormWindowState.Maximized;
                
                // Move control to form and fill
                control.Parent = _mainForm;
                control.Dock = DockStyle.Fill;
                control.BringToFront();
                
                _isFullscreen = true;
                
                _logger?.Debug("[UI] Entered fullscreen mode");
                OnFullscreenChanged?.Invoke(this, true);
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error("[UI] Control disposed - cannot enter fullscreen", ex);
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error("[UI] Invalid operation entering fullscreen", ex);
            }
            catch (Exception ex)
            {
                _logger?.Error("[UI] Unexpected error entering fullscreen", ex);
            }
        }
        
        /// <summary>
        /// Exit fullscreen mode
        /// </summary>
        public void ExitFullscreen()
        {
            if (!_isFullscreen || _fullscreenControl == null) return;
            
            try
            {
                // Restore control
                _fullscreenControl.Parent = _fullscreenParent;
                _fullscreenControl.Dock = _fullscreenDock;
                _fullscreenControl.Location = _fullscreenLocation;
                _fullscreenControl.Size = _fullscreenSize;
                
                if (_fullscreenParent != null)
                {
                    _fullscreenParent.Controls.SetChildIndex(_fullscreenControl, _fullscreenIndex);
                }
                
                // Restore form
                _mainForm.FormBorderStyle = _previousBorderStyle;
                _mainForm.WindowState = _previousWindowState;
                
                _fullscreenControl = null;
                _fullscreenParent = null;
                _isFullscreen = false;
                
                _logger?.Debug("[UI] Exited fullscreen mode");
                OnFullscreenChanged?.Invoke(this, false);
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error("[UI] Control disposed - cannot exit fullscreen", ex);
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error("[UI] Invalid operation exiting fullscreen", ex);
            }
            catch (Exception ex)
            {
                _logger?.Error("[UI] Unexpected error exiting fullscreen", ex);
            }
        }
        
        #endregion
        
        #region Panel Visibility
        
        /// <summary>
        /// Set panel visibility
        /// </summary>
        public void SetPanelVisibility(string panelName, bool visible)
        {
            _panelVisibility[panelName] = visible;
            _logger?.Debug($"[UI] Panel '{panelName}' visibility: {visible}");
        }
        
        /// <summary>
        /// Get panel visibility
        /// </summary>
        public bool GetPanelVisibility(string panelName)
        {
            return _panelVisibility.TryGetValue(panelName, out var visible) && visible;
        }
        
        /// <summary>
        /// Toggle panel visibility
        /// </summary>
        public bool TogglePanelVisibility(string panelName)
        {
            bool current = GetPanelVisibility(panelName);
            SetPanelVisibility(panelName, !current);
            return !current;
        }
        
        #endregion
        
        #region Signal Indicators
        
        /// <summary>
        /// Update signal indicator color
        /// </summary>
        public void UpdateSignalIndicator(Panel indicator, string status)
        {
            if (indicator == null) return;
            
            Color color;
            switch (status.ToLower())
            {
                case "connected":
                    color = Color.Lime;
                    break;
                case "error":
                case "failed":
                    color = Color.Red;
                    break;
                case "connecting":
                case "reconnecting":
                    color = Color.Yellow;
                    break;
                default:
                    color = Color.Gray;
                    break;
            }
            
            if (indicator.InvokeRequired)
            {
                indicator.BeginInvoke(new Action(() => 
                {
                    indicator.BackColor = color;
                    indicator.Invalidate();
                }));
            }
            else
            {
                indicator.BackColor = color;
                indicator.Invalidate();
            }
        }
        
        #endregion
        
        #region Status Bar
        
        /// <summary>
        /// Update status bar message
        /// </summary>
        public void UpdateStatus(Label statusLabel, string message)
        {
            if (statusLabel == null) return;
            
            string formattedMessage = $"{DateTime.Now:HH:mm:ss} - {message}";
            
            if (statusLabel.InvokeRequired)
            {
                statusLabel.BeginInvoke(new Action(() => statusLabel.Text = formattedMessage));
            }
            else
            {
                statusLabel.Text = formattedMessage;
            }
            
            _logger?.Debug($"[STATUS] {message}");
        }
        
        #endregion
        
        #region Flash Effects
        
        /// <summary>
        /// Flash a panel with a color briefly
        /// </summary>
        public void FlashPanel(Panel panel, Color flashColor, int durationMs = 500)
        {
            if (panel == null) return;
            
            var originalColor = panel.BackColor;
            
            if (panel.InvokeRequired)
            {
                panel.BeginInvoke(new Action(() => FlashPanelInternal(panel, flashColor, originalColor, durationMs)));
            }
            else
            {
                FlashPanelInternal(panel, flashColor, originalColor, durationMs);
            }
        }
        
        private async void FlashPanelInternal(Panel panel, Color flashColor, Color originalColor, int durationMs)
        {
            try
            {
                panel.BackColor = flashColor;
                await System.Threading.Tasks.Task.Delay(durationMs);
                
                if (!panel.IsDisposed)
                {
                    panel.BackColor = originalColor;
                }
            }
            catch (ObjectDisposedException)
            {
                // Panel disposed edilmiş - beklenen durum
            }
            catch (InvalidOperationException)
            {
                // UI thread erişim sorunu - sessiz devam
            }
        }
        
        #endregion
    }
}
