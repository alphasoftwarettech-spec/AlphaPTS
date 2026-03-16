using System;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        private void NormalizeMenuTexts()
        {
            // Alan olarak tutulan butonlar
            if (btnCameraSettings != null)
                btnCameraSettings.Text = "Kameralar";

            if (btnManagePlates != null)
                btnManagePlates.Text = "Abone İşlemleri";

            if (btnViewLogs != null)
                btnViewLogs.Text = "Sistem Logu";

            if (btnSettings != null)
                btnSettings.Text = "Ayarlar";

            // Metnine göre bulunan diğerleri
            var btnUsers = FindButtonByTextFragment("Kullan");
            if (btnUsers != null)
                btnUsers.Text = "Kullanıcı İşlemleri";

            var btnGuests = FindButtonByTextFragment("Misafir");
            if (btnGuests != null)
                btnGuests.Text = "Misafir Araç";

            var btnDefinitions = FindButtonByTextFragment("Tanı");
            if (btnDefinitions != null)
                btnDefinitions.Text = "Tanımlamalar";

            var btnReports = FindButtonByTextFragment("Rapor");
            if (btnReports != null)
                btnReports.Text = "Raporlar";
        }
    }
}

