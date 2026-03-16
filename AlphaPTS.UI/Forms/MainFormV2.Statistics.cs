using System;
using System.Data;
using System.Data.SqlClient;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region Statistics - İstatistikler

        private void LoadTodayStatistics()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(LoadTodayStatistics));
                return;
            }

            var now = DateTime.Now;
            if ((now - _lastStatisticsUpdate).TotalSeconds < STATISTICS_CACHE_SECONDS)
            {
                if (!_statisticsUpdatePending)
                {
                    _statisticsUpdatePending = true;
                    System.Threading.Tasks.Task.Delay(STATISTICS_CACHE_SECONDS * 1000).ContinueWith(_ =>
                    {
                        if (!this.IsDisposed)
                        {
                            this.BeginInvoke(new Action(() =>
                            {
                                _statisticsUpdatePending = false;
                                LoadTodayStatisticsInternal();
                            }));
                        }
                    });
                }
                return;
            }

            LoadTodayStatisticsInternal();
        }

        private void LoadTodayStatisticsInternal()
        {
            _lastStatisticsUpdate = DateTime.Now;

            try
            {
                string query = @"
                    SELECT
                        COUNT(DISTINCT tg.Plaka) AS ToplamArac,
                        COUNT(DISTINCT CASE WHEN a.ID IS NOT NULL THEN tg.Plaka END) AS AboneGecis,
                        COUNT(DISTINCT CASE WHEN a.ID IS NULL THEN tg.Plaka END) AS TanimsizArac
                    FROM TabloGecis tg
                    LEFT JOIN TabloAbone a ON UPPER(tg.Plaka) = UPPER(a.Plaka) AND a.Aktif = 1
                    WHERE tg.Tarihsaat >= @Today AND tg.Tarihsaat < @Tomorrow";

                var parameters = new[]
                {
                    new SqlParameter("@Today", DateTime.Today),
                    new SqlParameter("@Tomorrow", DateTime.Today.AddDays(1))
                };

                var dt = _db.ExecuteQuery(query, parameters);

                if (dt != null && dt.Rows.Count > 0)
                {
                    var row = dt.Rows[0];
                    int total = row["ToplamArac"] == DBNull.Value ? 0 : Convert.ToInt32(row["ToplamArac"]);
                    int subscriberCount = row["AboneGecis"] == DBNull.Value ? 0 : Convert.ToInt32(row["AboneGecis"]);
                    int unknownCount = row["TanimsizArac"] == DBNull.Value ? 0 : Convert.ToInt32(row["TanimsizArac"]);

                    if (lblTotalToday != null) lblTotalToday.Text = $"🚗 Toplam Araç: {total}";
                    if (lblAuthorizedToday != null) lblAuthorizedToday.Text = $"✅ Abone Geçiş: {subscriberCount}";
                    if (lblUnknownVehiclesToday != null) lblUnknownVehiclesToday.Text = $"🚨 Tanımsız Araçlar: {unknownCount}";
                    if (lblRejectedToday != null) lblRejectedToday.Text = $"❌ Kara Liste: 0";
                    if (lblNoPermissionToday != null) lblNoPermissionToday.Text = $"🚫 Geçiş Yetkisi yok: 0";
                    if (lblExcessPassesToday != null) lblExcessPassesToday.Text = $"⚠️ Fazla Geçiş Alarm: 0";

                    _logger?.Debug($"[STATISTICS] Total={total}, Subscriber={subscriberCount}, Unknown={unknownCount}");
                }
            }
            catch (SqlException ex)
            {
                _logger?.Error($"[STATISTICS_ERROR] SQL: {ex.Message}");
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException ex)
            {
                _logger?.Error($"[STATISTICS_ERROR] {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger?.Error($"[STATISTICS_ERROR] {ex.Message}");
            }
        }

        #endregion
    }
}
