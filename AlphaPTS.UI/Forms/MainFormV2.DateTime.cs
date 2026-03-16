using System;
using System.Globalization;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        #region DateTime - Tarih/Saat Yönetimi

        private void InitDateTimeTimer()
        {
            _dateTimer = new Timer { Interval = 1000 };
            _dateTimer.Tick += (s, e) =>
            {
                UpdateDateTimeLabel();
                UpdateUserInfoLabel();
            };
            _dateTimer.Start();
            UpdateDateTimeLabel();
            UpdateUserInfoLabel();
        }

        private void UpdateDateTimeLabel()
        {
            if (lblDateValue == null || lblTimeValue == null)
                return;

            var now = DateTime.Now;
            var culture = new CultureInfo("tr-TR");
            lblDateValue.Text = now.ToString("dd MMMM yyyy", culture);
            lblTimeValue.Text = now.ToString("HH:mm");
        }

        private void UpdateUserInfoLabel()
        {
            if (lblUserValue == null || lblRoleValue == null)
                return;

            if (_currentUser == null)
            {
                lblUserValue.Text = "(Giriş yok)";
                lblRoleValue.Text = "-";
            }
            else
            {
                var role = string.IsNullOrWhiteSpace(_currentUser.RoleName)
                    ? "-"
                    : _currentUser.RoleName;
                lblUserValue.Text = _currentUser.Username;
                lblRoleValue.Text = role;
            }
        }

        #endregion
    }
}
