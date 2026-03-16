using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace AlphaPTS.UI.Forms
{
    public partial class MainFormV2
    {
        private void DefinitionsMenu_Opening(object sender, CancelEventArgs e)
        {
            var menu = sender as ContextMenuStrip;
            if (menu == null)
                return;

            // Iconları biraz daha büyük göster
            var iconSize = new Size(32, 32);
            menu.ImageScalingSize = iconSize;

            // 1) Blok Tanımlama
            if (menu.Items.Count > 0 && menu.Items[0] is ToolStripMenuItem blockItem)
            {
                blockItem.Text = "Blok Tanımlama";
                var icon = LoadIcon("blok tanm.png");
                if (icon != null)
                    blockItem.Image = new Bitmap(icon, iconSize);
            }

            // 2) Geçiş Grubu Yönetimi
            if (menu.Items.Count > 1 && menu.Items[1] is ToolStripMenuItem groupItem)
            {
                groupItem.Text = "Geçiş Grubu Yönetimi";
                var icon = LoadIcon("gecis gurp.png");
                if (icon != null)
                    groupItem.Image = new Bitmap(icon, iconSize);
            }

            // 3) Kara Liste Yönetimi
            if (menu.Items.Count > 2 && menu.Items[2] is ToolStripMenuItem blacklistItem)
            {
                blacklistItem.Text = "🚫 Kara Liste Yönetimi";
                var icon = LoadIcon("Unlem.png");
                if (icon != null)
                    blacklistItem.Image = new Bitmap(icon, iconSize);
            }

            // 4) Kapasite Düzeltme
            if (menu.Items.Count > 3 && menu.Items[3] is ToolStripMenuItem capacityItem)
            {
                capacityItem.Text = "🅿️ Kapasite Düzeltme";
                var icon = LoadIcon("kapaste.png");
                if (icon != null)
                    capacityItem.Image = new Bitmap(icon, iconSize);
            }
        }
    }
}
