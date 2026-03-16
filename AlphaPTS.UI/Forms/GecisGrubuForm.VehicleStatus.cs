using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class GecisGrubuForm
    {
        private void UpdateVehicleStatus(VehicleLocationStatus status)
        {
            try
            {
                if (dgvGroups.Rows.Count == 0)
                {
                    MessageBox.Show("Önce en az bir geçiş grubu oluşturun.", "Uyarı");
                    return;
                }

                bool applyAllGroups = rbAllGroups != null && rbAllGroups.Checked;

                var groupIds = new HashSet<int>();
                if (applyAllGroups)
                {
                    foreach (DataGridViewRow row in dgvGroups.Rows)
                    {
                        // İlk sütun ID / Sıra No
                        if (row.Cells.Count > 0 && row.Cells[0].Value is int id)
                            groupIds.Add(id);
                    }
                }
                else
                {
                    if (_currentGroupId == 0)
                    {
                        MessageBox.Show("Lütfen işlem için bir grup seçin.", "Uyarı");
                        return;
                    }
                    groupIds.Add(_currentGroupId);
                }

                if (groupIds.Count == 0)
                {
                    MessageBox.Show("Güncellenecek grup bulunamadı.", "Bilgi");
                    return;
                }

                string groupIdList = string.Join(",", groupIds);
                string groupFilter = $" AND ptg.GroupId IN ({groupIdList})";

                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    if (status == VehicleLocationStatus.Unknown)
                    {
                        string updateUnknownSql = @"
UPDATE pcv
SET IsActive = 0
FROM PlateCurrentVehicles pcv
JOIN PlateTransitionGroups ptg ON pcv.PlateId = ptg.PlateId
WHERE ptg.IsActive = 1" + groupFilter + ";";

                        using (var cmd = new SqlCommand(updateUnknownSql, conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        int isInside = status == VehicleLocationStatus.Inside ? 1 : 0;

                        string updateSql = @"
UPDATE pcv
SET IsInside = @IsInside,
    IsActive = 1
FROM PlateCurrentVehicles pcv
JOIN PlateTransitionGroups ptg ON pcv.PlateId = ptg.PlateId
WHERE ptg.IsActive = 1" + groupFilter + ";";

                        using (var cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@IsInside", isInside);
                            cmd.ExecuteNonQuery();
                        }

                        // AccessGroupId için geçerli bir değer kullan (örnek: 2 - 24/7 Access)
                        string insertSql = @"
INSERT INTO PlateCurrentVehicles
    (PlateId, AccessGroupId, EntryTime, IsCurrentlyInside, LastEventTime, CameraChannel, Notes, IsInside, IsActive)
SELECT DISTINCT
    ptg.PlateId,
    2                      AS AccessGroupId,
    GETDATE()              AS EntryTime,
    CASE WHEN @IsInside = 1 THEN 1 ELSE 0 END AS IsCurrentlyInside,
    GETDATE()              AS LastEventTime,
    0                      AS CameraChannel,
    NULL                   AS Notes,
    @IsInside              AS IsInside,
    1                      AS IsActive
FROM PlateTransitionGroups ptg
LEFT JOIN PlateCurrentVehicles pcv
    ON pcv.PlateId = ptg.PlateId AND pcv.AccessGroupId = 2
WHERE ptg.IsActive = 1" + groupFilter + @"
  AND pcv.PlateId IS NULL;";

                        using (var cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@IsInside", isInside);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                LoadGroups();
                MessageBox.Show("Araç durumları güncellendi.", "Bilgi");
            }
            catch (System.Data.SqlClient.SqlException sqlEx)
            {
                MessageBox.Show($"Veritabanı hatası: {sqlEx.Message}", "Hata");
                System.Diagnostics.Debug.WriteLine($"[GecisGrubuForm.UpdateVehicleStatus] SQL Error: {sqlEx}");
            }
            catch (InvalidOperationException opEx)
            {
                MessageBox.Show($"İşlem hatası: {opEx.Message}", "Hata");
                System.Diagnostics.Debug.WriteLine($"[GecisGrubuForm.UpdateVehicleStatus] InvalidOp: {opEx}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Araç durumu güncellenirken hata: {ex.Message}", "Hata");
                System.Diagnostics.Debug.WriteLine($"[GecisGrubuForm.UpdateVehicleStatus] Exception: {ex}");
            }
        }
    }
}

