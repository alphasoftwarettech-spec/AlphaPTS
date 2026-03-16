using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2 : Form
    {
        private void LoadParkingCapacity()
        {
            try
            {
                string connStr = System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
                if (string.IsNullOrEmpty(connStr)) return;

                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT TOP 1 ParkingCapacity FROM Settings", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            _parkingCapacity = Convert.ToInt32(result);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                _logger?.Error($"[CAPACITY] SQL hatası: {ex.Message}");
                _parkingCapacity = 300; // Varsayılan
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[CAPACITY] Invalid operation: {ex.Message}");
                _parkingCapacity = 300; // Varsayılan
            }
            catch (Exception ex)
            {
                _logger?.Error($"[CAPACITY] Kapasite yükleme hatası: {ex.Message}");
                _parkingCapacity = 300; // Varsayılan
            }
        }

        private void CapacityUpdateTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                UpdateCapacityDisplay();
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[CAPACITY TIMER] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[CAPACITY TIMER] Invalid operation: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[CAPACITY TIMER] Hata: {ex.Message}");
            }
        }

        private void UpdateCapacityDisplay()
        {
            try
            {
                if (capacityPanel == null)
                {
                    _logger?.Debug($"[CAPACITY] capacityPanel hala null");
                    return;
                }

                // Kapasite kontrolü aktif mi kontrol et
                bool isEnabled = IsAnyCapacityGroupEnabled();
                _logger?.Debug($"[CAPACITY] isEnabled={isEnabled}, capacityPanel visible={capacityPanel.Visible}");
                
                if (!isEnabled)
                {
                    // Kapasite kontrolleri pasif, paneli gizle
                    _logger?.Debug($"[CAPACITY] Paneli gizliyorum");
                    if (this.InvokeRequired)
                    {
                        this.Invoke(new Action(() => capacityPanel.Visible = false));
                    }
                    else
                    {
                        capacityPanel.Visible = false;
                    }
                    return;
                }

                // İçerdeki araç sayısını hesapla
                _currentVehicleCount = GetCurrentVehicleCount();
                int availableSpaces = _parkingCapacity - _currentVehicleCount;

                // UI güncelle
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => 
                    {
                        capacityPanel.Visible = true;
                        UpdateCapacityUI(availableSpaces);
                    }));
                }
                else
                {
                    capacityPanel.Visible = true;
                    UpdateCapacityUI(availableSpaces);
                }
            }
            catch (ObjectDisposedException ex)
            {
                _logger?.Error($"[CAPACITY UPDATE] ObjectDisposed: {ex.Message}");
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[CAPACITY UPDATE] Invalid operation: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[CAPACITY UPDATE] Error: {ex.Message}");
            }
        }

        private void UpdateCapacityUI(int availableSpaces)
        {
            lblCapacityNumbers.Text = $"İçerde: {_currentVehicleCount} / {_parkingCapacity}  |  Boş: {availableSpaces}";

            if (availableSpaces <= 0)
            {
                // DOLU
                lblCapacityStatus.Text = "🚫 OTOPARK DOLU";
                lblCapacityStatus.ForeColor = Color.FromArgb(231, 76, 60);
                lblCapacityNumbers.ForeColor = Color.FromArgb(231, 76, 60);
            }
            else if (availableSpaces <= 10)
            {
                // Az yer var
                lblCapacityStatus.Text = "⚠️ AZ YER VAR";
                lblCapacityStatus.ForeColor = Color.FromArgb(241, 196, 15);
                lblCapacityNumbers.ForeColor = Color.FromArgb(241, 196, 15);
            }
            else
            {
                // BOŞ ALAN VAR
                lblCapacityStatus.Text = "✅ BOŞ ALAN VAR";
                lblCapacityStatus.ForeColor = Color.FromArgb(46, 204, 113);
                lblCapacityNumbers.ForeColor = Color.White;
            }
        }

        private int GetCurrentVehicleCount()
        {
            try
            {
                string connStr = System.Configuration.ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString;
                if (string.IsNullOrEmpty(connStr)) return 0;

                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    
                    // Her plaka için son duruma bak - Entry ise içerde, Exit ise dışarda
                    string sql = @"
                        SELECT COUNT(*) FROM (
                            SELECT PlateNumber, 
                                   (SELECT TOP 1 EventType FROM AccessLogs a2 
                                    WHERE a2.PlateNumber = a1.PlateNumber 
                                    ORDER BY EventTime DESC) as LastEvent
                            FROM AccessLogs a1
                            WHERE EventTime >= DATEADD(DAY, -30, GETDATE())
                            GROUP BY PlateNumber
                        ) sub
                        WHERE LastEvent = 'Entry'";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : 0;
                    }
                }
            }
            catch (SqlException ex)
            {
                _logger?.Error($"[VEHICLE COUNT] SQL error: {ex.Message}");
                return 0;
            }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[VEHICLE COUNT] Invalid operation: {ex.Message}");
                return 0;
            }
            catch (Exception ex)
            {
                _logger?.Error($"[VEHICLE COUNT] Error: {ex.Message}");
                return 0;
            }
        }

        public bool IsParkingFull()
        {
            return _currentVehicleCount >= _parkingCapacity;
        }

        public void RefreshCapacity()
        {
            UpdateCapacityDisplay();
        }
    }
}
