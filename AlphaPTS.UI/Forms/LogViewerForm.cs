using System;
using System.Drawing;
using System.Windows.Forms;
using AlphaPTS.Data;

namespace AlphaPTS.UI.Forms
{
    public partial class LogViewerForm : Form
    {
        private readonly AccessLogRepository _logRepository;

        private ListView logListView;
        private DateTimePicker dtpStartDate;
        private DateTimePicker dtpEndDate;
        private TextBox txtSearchPlate;
        private Button btnSearch;
        private Button btnExport;
        private Label lblTotal;
        private Label lblAuthorized;
        private Label lblRejected;

        public LogViewerForm(AccessLogRepository logRepository)
        {
            _logRepository = logRepository;
            InitializeComponent();
            LoadRecentLogs();
            LoadStatistics();
        }

        private void InitializeComponent()
        {
            this.Text = "Erişim Logları";
            this.Size = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                Padding = new Padding(10)
            };

            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var filterPanel = CreateFilterPanel();
            mainLayout.Controls.Add(filterPanel, 0, 0);

            var statsPanel = CreateStatsPanel();
            mainLayout.Controls.Add(statsPanel, 0, 1);

            var listGroup = new GroupBox { Text = "Erişim Kayıtları", Dock = DockStyle.Fill };
            logListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true
            };

            logListView.Columns.Add("Tarih/Saat", 130);
            logListView.Columns.Add("Plaka", 100);
            logListView.Columns.Add("Tip", 80);
            logListView.Columns.Add("Durum", 80);
            logListView.Columns.Add("Bariyer", 70);
            logListView.Columns.Add("Araç Rengi", 90);
            logListView.Columns.Add("Araç Tipi", 100);
            logListView.Columns.Add("Şerit", 50);
            logListView.Columns.Add("Hız", 60);
            logListView.Columns.Add("İşlem (ms)", 80);
            logListView.Columns.Add("Red Sebebi/Not", 250);

            listGroup.Controls.Add(logListView);
            mainLayout.Controls.Add(listGroup, 0, 2);

            this.Controls.Add(mainLayout);
        }

        private GroupBox CreateFilterPanel()
        {
            var panel = new GroupBox { Text = "Filtreler", Dock = DockStyle.Fill };
            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10)
            };

            layout.Controls.Add(new Label { Text = "Başlangıç:", Margin = new Padding(5, 7, 5, 5) });
            dtpStartDate = new DateTimePicker { Width = 200, Value = DateTime.Today };
            layout.Controls.Add(dtpStartDate);

            layout.Controls.Add(new Label { Text = "Bitiş:", Margin = new Padding(5, 7, 5, 5) });
            dtpEndDate = new DateTimePicker { Width = 200, Value = DateTime.Now };
            layout.Controls.Add(dtpEndDate);

            layout.Controls.Add(new Label { Text = "Plaka:", Margin = new Padding(5, 7, 5, 5) });
            txtSearchPlate = new TextBox { Width = 120, CharacterCasing = CharacterCasing.Upper };
            layout.Controls.Add(txtSearchPlate);

            btnSearch = new Button { Text = "Ara", Width = 100, Height = 30 };
            btnSearch.Click += BtnSearch_Click;
            layout.Controls.Add(btnSearch);

            btnExport = new Button { Text = "Excel'e Aktar", Width = 120, Height = 30 };
            btnExport.Click += BtnExport_Click;
            layout.Controls.Add(btnExport);

            panel.Controls.Add(layout);
            return panel;
        }

        private GroupBox CreateStatsPanel()
        {
            var panel = new GroupBox { Text = "İstatistikler", Dock = DockStyle.Fill };
            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(10)
            };

            lblTotal = new Label { Text = "Toplam: 0", Font = new Font("Arial", 10, FontStyle.Bold), Width = 150 };
            lblAuthorized = new Label { Text = "✅ İzinli: 0", ForeColor = Color.Green, Width = 150 };
            lblRejected = new Label { Text = "❌ Reddedilen: 0", ForeColor = Color.Red, Width = 150 };

            layout.Controls.Add(lblTotal);
            layout.Controls.Add(lblAuthorized);
            layout.Controls.Add(lblRejected);

            panel.Controls.Add(layout);
            return panel;
        }

        private void LoadRecentLogs()
        {
            logListView.Items.Clear();
            var logs = _logRepository.GetRecent(500);

            foreach (var log in logs)
            {
                var item = new ListViewItem(log.EventTime.ToString("yyyy-MM-dd HH:mm:ss"));
                item.SubItems.Add(log.PlateNumber);
                item.SubItems.Add(log.EventType);
                item.SubItems.Add(log.IsAuthorized ? "İzinli" : "Reddedildi");
                item.SubItems.Add(log.BarrierOpened ? "Açıldı" : "-");
                item.SubItems.Add(log.VehicleColor ?? "-");
                item.SubItems.Add(log.VehicleType ?? "-");
                item.SubItems.Add(log.LaneNumber.ToString());
                item.SubItems.Add(log.Speed > 0 ? log.Speed.ToString("0.0") : "-");
                item.SubItems.Add(log.ProcessingTimeMs.ToString());
                item.SubItems.Add(log.RejectionReason ?? log.Notes ?? "-");

                item.BackColor = log.IsAuthorized ? Color.LightGreen : Color.LightCoral;
                logListView.Items.Add(item);
            }
        }

        private void LoadStatistics()
        {
            var stats = _logRepository.GetStatistics(dtpStartDate.Value, dtpEndDate.Value);

            lblTotal.Text = $"Toplam: {(stats.ContainsKey("Total") ? stats["Total"] : 0)}";
            lblAuthorized.Text = $"✅ İzinli: {(stats.ContainsKey("Authorized") ? stats["Authorized"] : 0)}";
            lblRejected.Text = $"❌ Reddedilen: {(stats.ContainsKey("Rejected") ? stats["Rejected"] : 0)}";
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            logListView.Items.Clear();

            if (!string.IsNullOrWhiteSpace(txtSearchPlate.Text))
            {
                var logs = _logRepository.GetByPlateNumber(txtSearchPlate.Text.Trim(), dtpStartDate.Value, dtpEndDate.Value);
                
                foreach (var log in logs)
                {
                    var item = new ListViewItem(log.EventTime.ToString("yyyy-MM-dd HH:mm:ss"));
                    item.SubItems.Add(log.PlateNumber);
                    item.SubItems.Add(log.EventType);
                    item.SubItems.Add(log.IsAuthorized ? "İzinli" : "Reddedildi");
                    item.SubItems.Add(log.BarrierOpened ? "Açıldı" : "-");
                    item.SubItems.Add(log.VehicleColor ?? "-");
                    item.SubItems.Add(log.VehicleType ?? "-");
                    item.SubItems.Add(log.LaneNumber.ToString());
                    item.SubItems.Add(log.Speed > 0 ? log.Speed.ToString("0.0") : "-");
                    item.SubItems.Add(log.ProcessingTimeMs.ToString());
                    item.SubItems.Add(log.RejectionReason ?? log.Notes ?? "-");

                    item.BackColor = log.IsAuthorized ? Color.LightGreen : Color.LightCoral;
                    logListView.Items.Add(item);
                }
            }
            else
            {
                LoadRecentLogs();
            }

            LoadStatistics();
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Excel export özelliği yakında eklenecek!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
