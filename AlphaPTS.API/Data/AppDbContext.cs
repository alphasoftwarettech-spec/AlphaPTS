using Microsoft.EntityFrameworkCore;
using AlphaPTS.API.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Subscriber> Subscribers { get; set; }
    public DbSet<AccessLog> AccessLogs { get; set; }
    public DbSet<Quota> Quotas { get; set; }
    public DbSet<Camera> Cameras { get; set; }
    public DbSet<Setting> Settings { get; set; }

    public DbSet<ParkingSession> ParkingSessions { get; set; }
    public DbSet<ParkingTariff> ParkingTariffs { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<PrepaidCard> PrepaidCards { get; set; }
    public DbSet<Discount> Discounts { get; set; }
    public DbSet<KioskTerminal> KioskTerminals { get; set; }

    public DbSet<UnknownVehicle> UnknownVehicles { get; set; }
    public DbSet<Plate> Plates { get; set; }
    public DbSet<SystemActivityLog> SystemActivityLogs { get; set; }
    public DbSet<Blacklist> Blacklists { get; set; }

    public DbSet<Role> Roles { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<Permission> Permissions { get; set; }
    public DbSet<RolePermission> RolePermissions { get; set; }
    public DbSet<TransitionGroup> TransitionGroups { get; set; }
    public DbSet<PlateTransitionGroup> PlateTransitionGroups { get; set; }
    public DbSet<TransitionGroupCamera> TransitionGroupCameras { get; set; }
    public DbSet<Building> Buildings { get; set; }
    public DbSet<Block> Blocks { get; set; }
    public DbSet<Apartment> Apartments { get; set; }
    public DbSet<ApartmentQuota> ApartmentQuotas { get; set; }
    public DbSet<SystemSetting> SystemSettings { get; set; }
    public DbSet<MailTriggerType> MailTriggerTypes { get; set; }
    public DbSet<MailTriggerDefinition> MailTriggerDefinitions { get; set; }
    public DbSet<UserMailTriggerSetting> UserMailTriggerSettings { get; set; }
    public DbSet<ScenarioType> ScenarioTypes { get; set; }
    public DbSet<BlockDefinition> BlockDefinitions { get; set; }
    public DbSet<AccessGroup> AccessGroups { get; set; }
    public DbSet<CapacityGroup> CapacityGroups { get; set; }
    public DbSet<GuestVehicle> GuestVehicles { get; set; }
    public DbSet<MailServerConfiguration> MailServerConfigurations { get; set; }

    public DbSet<SubscriberPrice> SubscriberPrices { get; set; }
    public DbSet<SubscriberRefund> SubscriberRefunds { get; set; }
    public DbSet<DebtorList> DebtorLists { get; set; }
    public DbSet<HgsTahsilat> HgsTahsilats { get; set; }
    public DbSet<CardTariffMapping> CardTariffMappings { get; set; }
    public DbSet<PaymentType> PaymentTypes { get; set; }
    public DbSet<PrepaidFee> PrepaidFees { get; set; }
    public DbSet<PlateTariffMapping> PlateTariffMappings { get; set; }
    public DbSet<PlateTimeExceed> PlateTimeExceeds { get; set; }
    public DbSet<CentralPaymentExit> CentralPaymentExits { get; set; }
    public DbSet<QueueNumber> QueueNumbers { get; set; }
    public DbSet<ValetParking> ValetParkings { get; set; }
    public DbSet<Memorial> Memorials { get; set; }
    public DbSet<ClientStation> ClientStations { get; set; }
    public DbSet<SystemCode> SystemCodes { get; set; }
    public DbSet<VersionInfo> VersionInfos { get; set; }
    public DbSet<WebApiQueue> WebApiQueues { get; set; }
    public DbSet<SpeedCorridorCamera> SpeedCorridorCameras { get; set; }
    public DbSet<LicenseActivation> LicenseActivations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("TabloKullanici");
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.Id).HasColumnName("ID");
            entity.Property(u => u.Username).HasColumnName("KullaniciAdi");
            entity.Property(u => u.PasswordHash).HasColumnName("Sifre");
            entity.Property(u => u.Role).HasColumnName("Rol");
            entity.Property(u => u.Email).HasColumnName("Email");
            entity.Property(u => u.FullName).HasColumnName("AdSoyad");
            entity.Property(u => u.IsActive).HasColumnName("Aktif");
            entity.Property(u => u.CreatedAt).HasColumnName("OlusturmaTarihi");
            entity.Property(u => u.LastLogin).HasColumnName("SonGiris");
        });

        modelBuilder.Entity<Subscriber>(entity =>
        {
            entity.ToTable("TabloAbone");
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => s.PlateNumber).IsUnique();
            entity.Property(s => s.Id).HasColumnName("ID");
            entity.Property(s => s.PlateNumber).HasColumnName("Plaka");
            entity.Property(s => s.OwnerName).HasColumnName("Adi");
            entity.Property(s => s.OwnerSurname).HasColumnName("Soyadi");
            entity.Property(s => s.PhoneNumber).HasColumnName("Gsm");
            entity.Property(s => s.VehicleBrand).HasColumnName("Marka");
            entity.Property(s => s.VehicleModel).HasColumnName("Model");
            entity.Property(s => s.VehicleColor).HasColumnName("Renk");
            entity.Property(s => s.Block).HasColumnName("Blok");
            entity.Property(s => s.Apartment).HasColumnName("Daire");
            entity.Property(s => s.Gender).HasColumnName("Cinsiyet");
            entity.Property(s => s.Notes).HasColumnName("Bilgi");
            entity.Property(s => s.IsActive).HasColumnName("Aktif");
            entity.Property(s => s.CreatedAt).HasColumnName("Tarihsaat");
            entity.Property(s => s.UpdatedAt).HasColumnName("GuncellemeTarihi");
        });

        modelBuilder.Entity<AccessLog>(entity =>
        {
            entity.ToTable("TabloGecis");
            entity.HasKey(al => al.Id);
            entity.HasIndex(al => al.PlateNumber);
            entity.HasIndex(al => al.EventTime);
            entity.Property(al => al.Id).HasColumnName("ID");
            entity.Property(al => al.PlateNumber).HasColumnName("Plaka");
            entity.Property(al => al.EventTime).HasColumnName("Tarihsaat");
            entity.Property(al => al.CameraId).HasColumnName("Kameraid");
            entity.Property(al => al.Direction).HasColumnName("Yon");
            entity.Property(al => al.IsProcessed).HasColumnName("islemok");
            entity.Property(al => al.Notes).HasColumnName("Aciklama");
            entity.Property(al => al.SubscriberId).HasColumnName("AboneID");
            
            // Foreign Keys
            entity.HasOne(al => al.Subscriber)
                .WithMany(s => s.AccessLogs)
                .HasForeignKey(al => al.SubscriberId)
                .OnDelete(DeleteBehavior.SetNull);
                
            entity.HasOne(al => al.Camera)
                .WithMany(c => c.AccessLogs)
                .HasForeignKey(al => al.CameraId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Quota>(entity =>
        {
            entity.ToTable("TabloKontor");
            entity.HasKey(q => q.Id);
            entity.HasOne<Subscriber>()
                .WithMany()
                .HasForeignKey(q => q.SubscriberId);
            entity.Property(q => q.Id).HasColumnName("ID");
            entity.Property(q => q.SubscriberId).HasColumnName("AboneID");
            entity.Property(q => q.PlateNumber).HasColumnName("Plaka");
            entity.Property(q => q.MonthlyEntries).HasColumnName("AylikGiris");
            entity.Property(q => q.CurrentEntries).HasColumnName("MevcutGiris");
            entity.Property(q => q.IsUnlimited).HasColumnName("Sinirsiz");
            entity.Property(q => q.QuotaResetDate).HasColumnName("KotaSifirlamaTarihi");
            entity.Property(q => q.CreatedAt).HasColumnName("Tarihsaat");
        });

        modelBuilder.Entity<Camera>(entity =>
        {
            entity.ToTable("TabloKamera");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).HasColumnName("ID");
            entity.Property(c => c.Name).HasColumnName("Adi");
            entity.Property(c => c.IpAddress).HasColumnName("IpAdresi");
            entity.Property(c => c.Port).HasColumnName("Port");
            entity.Property(c => c.Username).HasColumnName("KullaniciAdi");
            entity.Property(c => c.Password).HasColumnName("Sifre");
            entity.Property(c => c.Channel).HasColumnName("Channel");
            entity.Property(c => c.Location).HasColumnName("Lokasyon");
            entity.Property(c => c.Type).HasColumnName("Type");
            entity.Property(c => c.Direction).HasColumnName("Yon");
            entity.Property(c => c.HotKey).HasColumnName("HotKey");
            entity.Property(c => c.IsActive).HasColumnName("Aktif");
            entity.Property(c => c.Brand).HasColumnName("Brand");
            entity.Property(c => c.StreamUrl).HasColumnName("StreamUrl");
            entity.Property(c => c.HlsUrl).HasColumnName("HlsUrl");
        });

        modelBuilder.Entity<Setting>(entity =>
        {
            entity.ToTable("TabloAyar");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id).HasColumnName("ID");
            entity.Property(s => s.Key).HasColumnName("Anahtar");
            entity.Property(s => s.Value).HasColumnName("Deger");
            entity.Property(s => s.Description).HasColumnName("Aciklama");
            entity.Property(s => s.Category).HasColumnName("Kategori");
        });

        modelBuilder.Entity<ParkingSession>(entity =>
        {
            entity.ToTable("TabloOtoparkOturumu");
            entity.HasKey(ps => ps.Id);
            entity.HasIndex(ps => ps.PlateNumber);
            entity.HasIndex(ps => ps.EntryTime);
            entity.HasIndex(ps => ps.PaymentStatus);
            entity.Property(ps => ps.Id).HasColumnName("ID");
            entity.Property(ps => ps.PlateNumber).HasColumnName("Plaka");
            entity.Property(ps => ps.EntryTime).HasColumnName("GirisTarihi");
            entity.Property(ps => ps.ExitTime).HasColumnName("CikisTarihi");
            entity.Property(ps => ps.EntryCameraId).HasColumnName("GirisKameraID");
            entity.Property(ps => ps.ExitCameraId).HasColumnName("CikisKameraID");
            entity.Property(ps => ps.DurationMinutes).HasColumnName("SureDakika");
            entity.Property(ps => ps.CalculatedFee).HasColumnName("HesaplananUcret");
            entity.Property(ps => ps.DiscountAmount).HasColumnName("IndirimTutari");
            entity.Property(ps => ps.FinalFee).HasColumnName("ToplamUcret");
            entity.Property(ps => ps.PaymentStatus).HasColumnName("OdemeDurumu");
            entity.Property(ps => ps.TariffId).HasColumnName("TarifeID");
            entity.Property(ps => ps.DiscountId).HasColumnName("IndirimID");
            entity.Property(ps => ps.Notes).HasColumnName("Notlar");
        });

        modelBuilder.Entity<ParkingTariff>(entity =>
        {
            entity.ToTable("TabloTarife");
            entity.HasKey(pt => pt.Id);
            entity.HasIndex(pt => pt.IsActive);
            entity.Property(pt => pt.Id).HasColumnName("ID");
            entity.Property(pt => pt.Name).HasColumnName("Tarifeadi");
            entity.Property(pt => pt.Description).HasColumnName("Aciklama");
            entity.Property(pt => pt.TariffType).HasColumnName("TarifeTipi");
            entity.Property(pt => pt.BasePrice).HasColumnName("TemelFiyat");
            entity.Property(pt => pt.HourlyRate).HasColumnName("SaatlikUcret");
            entity.Property(pt => pt.DailyRate).HasColumnName("GunlukUcret");
            entity.Property(pt => pt.WeeklyRate).HasColumnName("HaftalikUcret");
            entity.Property(pt => pt.MonthlyRate).HasColumnName("AylikUcret");
            entity.Property(pt => pt.FreeMinutes).HasColumnName("UcretsizDakika");
            entity.Property(pt => pt.GracePeriodMinutes).HasColumnName("TolereansDakika");
            entity.Property(pt => pt.MaxDailyCharge).HasColumnName("MaksimumGunlukUcret");
            entity.Property(pt => pt.IsActive).HasColumnName("Aktif");
            entity.Property(pt => pt.ValidFrom).HasColumnName("GecerlilikBaslangic");
            entity.Property(pt => pt.ValidTo).HasColumnName("GecerlilikBitis");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("TabloKasa");
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.SessionId);
            entity.HasIndex(p => p.PaymentStatus);
            entity.Property(p => p.Id).HasColumnName("ID");
            entity.Property(p => p.SessionId).HasColumnName("OturumID");
            entity.Property(p => p.Amount).HasColumnName("Tutar");
            entity.Property(p => p.PaymentMethod).HasColumnName("OdemeTipi");
            entity.Property(p => p.PaymentStatus).HasColumnName("OdemeDurumu");
            entity.Property(p => p.PaymentDate).HasColumnName("OdemeTarihi");
            entity.Property(p => p.TransactionId).HasColumnName("IslemNo");
            entity.Property(p => p.ReceiptNumber).HasColumnName("FisNo");
            entity.Property(p => p.ProcessedBy).HasColumnName("IslemYapan");
            entity.Property(p => p.RefundAmount).HasColumnName("IadeTutari");
            entity.Property(p => p.RefundDate).HasColumnName("IadeTarihi");
            entity.Property(p => p.RefundReason).HasColumnName("IadeNedeni");
            entity.Property(p => p.Notes).HasColumnName("Notlar");
        });

        modelBuilder.Entity<PrepaidCard>(entity =>
        {
            entity.ToTable("TabloOnOdemeKart");
            entity.HasKey(pc => pc.Id);
            entity.HasIndex(pc => pc.CardNumber).IsUnique();
            entity.Property(pc => pc.Id).HasColumnName("ID");
            entity.Property(pc => pc.CardNumber).HasColumnName("KartNo");
            entity.Property(pc => pc.CardType).HasColumnName("KartTipi");
            entity.Property(pc => pc.InitialValue).HasColumnName("BaslangicDegeri");
            entity.Property(pc => pc.RemainingValue).HasColumnName("KalanDeger");
            entity.Property(pc => pc.ActivationDate).HasColumnName("AktivasyonTarihi");
            entity.Property(pc => pc.ExpiryDate).HasColumnName("SonKullanmaTarihi");
            entity.Property(pc => pc.IsActive).HasColumnName("Aktif");
            entity.Property(pc => pc.OwnerName).HasColumnName("SahibiAdi");
            entity.Property(pc => pc.OwnerPhone).HasColumnName("SahibiTelefon");
        });

        modelBuilder.Entity<Discount>(entity =>
        {
            entity.ToTable("TabloIndirim");
            entity.HasKey(d => d.Id);
            entity.HasIndex(d => d.Code).IsUnique();
            entity.Property(d => d.Id).HasColumnName("ID");
            entity.Property(d => d.Code).HasColumnName("IndirimKodu");
            entity.Property(d => d.Description).HasColumnName("Aciklama");
            entity.Property(d => d.DiscountType).HasColumnName("IndirimTipi");
            entity.Property(d => d.DiscountValue).HasColumnName("IndirimDegeri");
            entity.Property(d => d.ValidFrom).HasColumnName("GecerlilikBaslangic");
            entity.Property(d => d.ValidTo).HasColumnName("GecerlilikBitis");
            entity.Property(d => d.MaxUsageCount).HasColumnName("MaksimumKullanimSayisi");
            entity.Property(d => d.CurrentUsageCount).HasColumnName("MevcutKullanimSayisi");
            entity.Property(d => d.IsActive).HasColumnName("Aktif");
        });

        modelBuilder.Entity<KioskTerminal>(entity =>
        {
            entity.ToTable("TabloKioskTerminal");
            entity.HasKey(kt => kt.Id);
            entity.HasIndex(kt => kt.TerminalCode).IsUnique();
            entity.Property(kt => kt.Id).HasColumnName("ID");
            entity.Property(kt => kt.TerminalCode).HasColumnName("TerminalKodu");
            entity.Property(kt => kt.Location).HasColumnName("Lokasyon");
            entity.Property(kt => kt.IpAddress).HasColumnName("IpAdresi");
            entity.Property(kt => kt.PosTerminalId).HasColumnName("PosTerminalID");
            entity.Property(kt => kt.PrinterModel).HasColumnName("YaziciModeli");
            entity.Property(kt => kt.IsOnline).HasColumnName("Cevrimici");
            entity.Property(kt => kt.LastHeartbeat).HasColumnName("SonSinyal");
            entity.Property(kt => kt.InstallationDate).HasColumnName("KurulumTarihi");
        });

        modelBuilder.Entity<UnknownVehicle>(entity =>
        {
            entity.ToTable("TabloTanimsizAraclar");
            entity.HasKey(uv => uv.Id);
            entity.HasIndex(uv => uv.PlateNumber);
            entity.Property(uv => uv.Id).HasColumnName("ID");
            entity.Property(uv => uv.PlateNumber).HasColumnName("Plaka");
            entity.Property(uv => uv.FirstSeenTime).HasColumnName("IlkGorulenZaman");
            entity.Property(uv => uv.LastSeenTime).HasColumnName("SonGorulenZaman");
            entity.Property(uv => uv.SeenCount).HasColumnName("GorulmeSayisi");
            entity.Property(uv => uv.CameraChannel).HasColumnName("KameraKanali");
            entity.Property(uv => uv.PlateImagePath).HasColumnName("PlakaResimYolu");
            entity.Property(uv => uv.VehicleImagePath).HasColumnName("AracResimYolu");
            entity.Property(uv => uv.VehicleColor).HasColumnName("AracRengi");
            entity.Property(uv => uv.VehicleType).HasColumnName("AracTipi");
            entity.Property(uv => uv.IsApproved).HasColumnName("Onaylandi");
            entity.Property(uv => uv.ApprovedBy).HasColumnName("Onaylayan");
            entity.Property(uv => uv.ApprovedTime).HasColumnName("OnayZamani");
            entity.Property(uv => uv.RejectionReason).HasColumnName("RedNedeni");
            entity.Property(uv => uv.Notes).HasColumnName("Notlar");
        });

        modelBuilder.Entity<Plate>(entity =>
        {
            entity.ToTable("TabloPlakalar");
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.PlateNumber).IsUnique();
            entity.Property(p => p.Id).HasColumnName("ID");
            entity.Property(p => p.PlateNumber).HasColumnName("Plaka");
            entity.Property(p => p.PlateColor).HasColumnName("PlakaRengi");
            entity.Property(p => p.PlateType).HasColumnName("PlakaTipi");
            entity.Property(p => p.OwnerName).HasColumnName("SahibiAdi");
            entity.Property(p => p.OwnerPhone).HasColumnName("SahibiTelefon");
            entity.Property(p => p.OwnerEmail).HasColumnName("SahibiEmail");
            entity.Property(p => p.VehicleBrand).HasColumnName("AracMarkasi");
            entity.Property(p => p.VehicleModel).HasColumnName("AracModeli");
            entity.Property(p => p.VehicleBrandYear).HasColumnName("AracYili");
            entity.Property(p => p.VehicleType).HasColumnName("AracTipi");
            entity.Property(p => p.VehicleColor).HasColumnName("AracRengi");
            entity.Property(p => p.VehicleSize).HasColumnName("AracBoyutu");
            entity.Property(p => p.VehicleLength).HasColumnName("AracUzunlugu");
            entity.Property(p => p.IsActive).HasColumnName("Aktif");
            entity.Property(p => p.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(p => p.UpdatedDate).HasColumnName("GuncellemeTarihi");
            entity.Property(p => p.CreatedBy).HasColumnName("Olusturan");
            entity.Property(p => p.Notes).HasColumnName("Notlar");
            entity.Property(p => p.OwnerResidentName).HasColumnName("SakinAdi");
            entity.Property(p => p.BlockId).HasColumnName("BlokID");
            entity.Property(p => p.ApartmentNumber).HasColumnName("DaireNo");
            entity.Property(p => p.Gender).HasColumnName("Cinsiyet");
            entity.Property(p => p.IsBlacklisted).HasColumnName("KaraListede");
            entity.Property(p => p.HasExcessivePassesAlarm).HasColumnName("AsiriGecisAlarmi");
            entity.Property(p => p.IsAccessBlocked).HasColumnName("ErisimEngelliMi");
            entity.Property(p => p.HasDateBasedAccess).HasColumnName("TarihBazliErisim");
            entity.Property(p => p.AccessStartDate).HasColumnName("ErisimBaslangicTarihi");
            entity.Property(p => p.AccessEndDate).HasColumnName("ErisimBitisTarihi");
            entity.Property(p => p.VehicleStatus).HasColumnName("AracDurumu");
        });

        modelBuilder.Entity<SystemActivityLog>(entity =>
        {
            entity.ToTable("TabloSistemAktiviteLog");
            entity.HasKey(sal => sal.Id);
            entity.HasIndex(sal => sal.LogTime);
            entity.HasIndex(sal => sal.Category);
            entity.Property(sal => sal.Id).HasColumnName("ID");
            entity.Property(sal => sal.LogTime).HasColumnName("LogZamani");
            entity.Property(sal => sal.LogLevel).HasColumnName("LogSeviyesi");
            entity.Property(sal => sal.Category).HasColumnName("Kategori");
            entity.Property(sal => sal.Action).HasColumnName("Islem");
            entity.Property(sal => sal.Message).HasColumnName("Mesaj");
            entity.Property(sal => sal.Details).HasColumnName("Detaylar");
            entity.Property(sal => sal.UserName).HasColumnName("KullaniciAdi");
            entity.Property(sal => sal.UserId).HasColumnName("KullaniciID");
            entity.Property(sal => sal.IpAddress).HasColumnName("IpAdresi");
            entity.Property(sal => sal.Url).HasColumnName("Url");
            entity.Property(sal => sal.HttpMethod).HasColumnName("HttpMetodu");
            entity.Property(sal => sal.StatusCode).HasColumnName("DurumKodu");
            entity.Property(sal => sal.Duration).HasColumnName("Sure");
            entity.Property(sal => sal.Exception).HasColumnName("Hata");
            entity.Property(sal => sal.StackTrace).HasColumnName("HataIzleme");
        });

        modelBuilder.Entity<Blacklist>(entity =>
        {
            entity.ToTable("TabloKaraListe");
            entity.HasKey(bl => bl.Id);
            entity.HasIndex(bl => bl.PlateNumber);
            entity.HasIndex(bl => bl.IsActive);
            entity.Property(bl => bl.Id).HasColumnName("ID");
            entity.Property(bl => bl.PlateNumber).HasColumnName("Plaka");
            entity.Property(bl => bl.Reason).HasColumnName("Neden");
            entity.Property(bl => bl.Description).HasColumnName("Aciklama");
            entity.Property(bl => bl.AddedDate).HasColumnName("EklenmeTarihi");
            entity.Property(bl => bl.AddedBy).HasColumnName("Ekleyen");
            entity.Property(bl => bl.AddedByUserId).HasColumnName("EkleyenKullaniciID");
            entity.Property(bl => bl.IsActive).HasColumnName("Aktif");
            entity.Property(bl => bl.StartDate).HasColumnName("BaslangicTarihi");
            entity.Property(bl => bl.EndDate).HasColumnName("BitisTarihi");
            entity.Property(bl => bl.AlertType).HasColumnName("AlarmTipi");
            entity.Property(bl => bl.NotifyOnDetection).HasColumnName("TespitteUyar");
            entity.Property(bl => bl.Notes).HasColumnName("Notlar");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("TabloRoller");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Id).HasColumnName("ID");
            entity.Property(r => r.RoleName).HasColumnName("RolAdi");
            entity.Property(r => r.Description).HasColumnName("Aciklama");
            entity.Property(r => r.IsActive).HasColumnName("Aktif");
            entity.Property(r => r.CreatedDate).HasColumnName("OlusturmaTarihi");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("TabloKullaniciRolleri");
            entity.HasKey(ur => ur.Id);
            entity.Property(ur => ur.Id).HasColumnName("ID");
            entity.Property(ur => ur.UserId).HasColumnName("KullaniciID");
            entity.Property(ur => ur.RoleId).HasColumnName("RolID");
            entity.Property(ur => ur.AssignedDate).HasColumnName("AtanmaTarihi");
            entity.Property(ur => ur.AssignedBy).HasColumnName("AtayanKullaniciID");
            entity.Property(ur => ur.IsActive).HasColumnName("Aktif");
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("TabloYetkiler");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).HasColumnName("ID");
            entity.Property(p => p.PermissionKey).HasColumnName("YetkiAnahtari");
            entity.Property(p => p.Description).HasColumnName("Aciklama");
            entity.Property(p => p.Category).HasColumnName("Kategori");
            entity.Property(p => p.IsActive).HasColumnName("Aktif");
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("TabloRolYetkileri");
            entity.HasKey(rp => rp.Id);
            entity.Property(rp => rp.Id).HasColumnName("ID");
            entity.Property(rp => rp.RoleId).HasColumnName("RolID");
            entity.Property(rp => rp.PermissionId).HasColumnName("YetkiID");
            entity.Property(rp => rp.IsActive).HasColumnName("Aktif");
        });

        modelBuilder.Entity<TransitionGroup>(entity =>
        {
            entity.ToTable("TabloGecisGruplari");
            entity.HasKey(tg => tg.Id);
            entity.Property(tg => tg.Id).HasColumnName("ID");
            entity.Property(tg => tg.Name).HasColumnName("Adi");
            entity.Property(tg => tg.Description).HasColumnName("Aciklama");
            entity.Property(tg => tg.IsActive).HasColumnName("Aktif");
            entity.Property(tg => tg.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(tg => tg.UpdatedDate).HasColumnName("GuncellemeTarihi");
            entity.Property(tg => tg.MaxVehicleCount).HasColumnName("MaksimumAracSayisi");
            entity.Property(tg => tg.SharedGroupId).HasColumnName("PaylasimliGrupID");
            entity.Property(tg => tg.IncludeInCapacity).HasColumnName("KapasiteyeDahil");
            entity.Property(tg => tg.IsHistorical).HasColumnName("TarihselMi");
            entity.Property(tg => tg.HistoricalType).HasColumnName("TarihselTip");
            entity.Property(tg => tg.HistoricalStartDate).HasColumnName("TarihselBaslangic");
            entity.Property(tg => tg.HistoricalEndDate).HasColumnName("TarihselBitis");
            entity.Property(tg => tg.ApplyExitHistoricalBlock).HasColumnName("CikisTarihselEngel");
            entity.Property(tg => tg.ApplyExitDayTimeControl).HasColumnName("CikisGunSaatKontrol");
            entity.Property(tg => tg.Info).HasColumnName("Bilgi");
            entity.Property(tg => tg.ExitHistoricalBlock).HasColumnName("CikisTarihEngeli");
            entity.Property(tg => tg.ExitTimeControl).HasColumnName("CikisSaatKontrolu");
        });

        modelBuilder.Entity<PlateTransitionGroup>(entity =>
        {
            entity.ToTable("TabloplakaGecisGruplari");
            entity.HasKey(ptg => ptg.Id);
            entity.Property(ptg => ptg.Id).HasColumnName("ID");
            entity.Property(ptg => ptg.PlateId).HasColumnName("PlakaID");
            entity.Property(ptg => ptg.GroupId).HasColumnName("GrupID");
            entity.Property(ptg => ptg.IsActive).HasColumnName("Aktif");
            entity.Property(ptg => ptg.AssignedDate).HasColumnName("AtanmaTarihi");
            entity.Property(ptg => ptg.BlockId).HasColumnName("BlokID");
            entity.Property(ptg => ptg.ApartmentId).HasColumnName("DaireID");
        });

        modelBuilder.Entity<TransitionGroupCamera>(entity =>
        {
            entity.ToTable("TabloGecisGrubuKameralari");
            entity.HasKey(tgc => tgc.Id);
            entity.Property(tgc => tgc.Id).HasColumnName("ID");
            entity.Property(tgc => tgc.GroupId).HasColumnName("GrupID");
            entity.Property(tgc => tgc.CameraId).HasColumnName("KameraID");
            entity.Property(tgc => tgc.IsActive).HasColumnName("Aktif");
            entity.Property(tgc => tgc.CreatedDate).HasColumnName("OlusturmaTarihi");
        });

        modelBuilder.Entity<Building>(entity =>
        {
            entity.ToTable("TabloBinalar");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Id).HasColumnName("ID");
            entity.Property(b => b.BuildingCode).HasColumnName("BinaKodu");
            entity.Property(b => b.BuildingName).HasColumnName("BinaAdi");
            entity.Property(b => b.Description).HasColumnName("Aciklama");
            entity.Property(b => b.Address).HasColumnName("Adres");
            entity.Property(b => b.TotalFloors).HasColumnName("ToplamKat");
            entity.Property(b => b.TotalApartments).HasColumnName("ToplamDaire");
            entity.Property(b => b.IsActive).HasColumnName("Aktif");
            entity.Property(b => b.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(b => b.CreatedBy).HasColumnName("OlusturanID");
        });

        modelBuilder.Entity<Block>(entity =>
        {
            entity.ToTable("TabloBloklar");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Id).HasColumnName("ID");
            entity.Property(b => b.BlockName).HasColumnName("BlokAdi");
            entity.Property(b => b.Description).HasColumnName("Aciklama");
            entity.Property(b => b.IsActive).HasColumnName("Aktif");
            entity.Property(b => b.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(b => b.UpdatedDate).HasColumnName("GuncellemeTarihi");
        });

        modelBuilder.Entity<Apartment>(entity =>
        {
            entity.ToTable("TabloDaireler");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Id).HasColumnName("ID");
            entity.Property(a => a.BuildingId).HasColumnName("BinaID");
            entity.Property(a => a.ApartmentNumber).HasColumnName("DaireNo");
            entity.Property(a => a.Floor).HasColumnName("Kat");
            entity.Property(a => a.ApartmentType).HasColumnName("DaireTipi");
            entity.Property(a => a.OwnerName).HasColumnName("SahibiAdi");
            entity.Property(a => a.OwnerPhone).HasColumnName("SahibiTelefon");
            entity.Property(a => a.OwnerEmail).HasColumnName("SahibiEmail");
            entity.Property(a => a.ResidentCount).HasColumnName("SakinSayisi");
            entity.Property(a => a.MaxVehicles).HasColumnName("MaksimumArac");
            entity.Property(a => a.IsActive).HasColumnName("Aktif");
            entity.Property(a => a.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(a => a.CreatedBy).HasColumnName("OlusturanID");
        });

        modelBuilder.Entity<ApartmentQuota>(entity =>
        {
            entity.ToTable("TabloDaireKontorlari");
            entity.HasKey(aq => aq.Id);
            entity.Property(aq => aq.Id).HasColumnName("ID");
            entity.Property(aq => aq.ApartmentId).HasColumnName("DaireID");
            entity.Property(aq => aq.QuotaType).HasColumnName("KotaTipi");
            entity.Property(aq => aq.MaxEntries).HasColumnName("MaksimumGiris");
            entity.Property(aq => aq.CurrentEntries).HasColumnName("MevcutGiris");
            entity.Property(aq => aq.ResetDate).HasColumnName("SifirlamaTarihi");
            entity.Property(aq => aq.IsActive).HasColumnName("Aktif");
            entity.Property(aq => aq.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(aq => aq.CreatedBy).HasColumnName("OlusturanID");
            entity.Property(aq => aq.IsExitDateControlActive).HasColumnName("CikisTarihKontrolAktif");
            entity.Property(aq => aq.IsExitTimeControlActive).HasColumnName("CikisSaatKontrolAktif");
            entity.Property(aq => aq.ChargePerVehicleOverQuota).HasColumnName("KotaAsimiAracBasiUcret").HasPrecision(18, 2);
            entity.Property(aq => aq.IsChargedUsingCommonRate).HasColumnName("OrtakTarifeKullan");
            entity.Property(aq => aq.CommonApartmentId).HasColumnName("OrtakDaireID");
            entity.Property(aq => aq.ExitAccessTimeExceededAlarmActive).HasColumnName("CikisErisimSureAsimiAlarm");
            entity.Property(aq => aq.LanePassTimeExceededAlarmActive).HasColumnName("SeritGecisSureAsimiAlarm");
            entity.Property(aq => aq.CanModifyCapacity).HasColumnName("KapasiteDegistirilebilir");
            entity.Property(aq => aq.Notes).HasColumnName("Notlar");
        });

        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.ToTable("TabloSistemAyarlari");
            entity.HasKey(ss => ss.Id);
            entity.Property(ss => ss.Id).HasColumnName("ID");
            entity.Property(ss => ss.SettingKey).HasColumnName("AyarAnahtari");
            entity.Property(ss => ss.SettingValue).HasColumnName("AyarDegeri");
            entity.Property(ss => ss.Description).HasColumnName("Aciklama");
            entity.Property(ss => ss.Category).HasColumnName("Kategori");
            entity.Property(ss => ss.UpdatedDate).HasColumnName("GuncellemeTarihi");
            entity.Property(ss => ss.UpdatedBy).HasColumnName("GuncelleyenID");
        });

        modelBuilder.Entity<MailTriggerType>(entity =>
        {
            entity.ToTable("TabloMailTetikleyiciTipleri");
            entity.HasKey(mt => mt.Id);
            entity.Property(mt => mt.Id).HasColumnName("ID");
            entity.Property(mt => mt.Code).HasColumnName("Kod");
            entity.Property(mt => mt.Name).HasColumnName("Adi");
            entity.Property(mt => mt.Description).HasColumnName("Aciklama");
            entity.Property(mt => mt.IsActive).HasColumnName("Aktif");
        });

        modelBuilder.Entity<MailTriggerDefinition>(entity =>
        {
            entity.ToTable("TabloMailTetikleyiciTanimlari");
            entity.HasKey(mtd => mtd.Id);
            entity.Property(mtd => mtd.Id).HasColumnName("ID");
            entity.Property(mtd => mtd.TriggerKey).HasColumnName("TetikleyiciAnahtar");
            entity.Property(mtd => mtd.DisplayName).HasColumnName("GorunenAd");
            entity.Property(mtd => mtd.Category).HasColumnName("Kategori");
            entity.Property(mtd => mtd.IsActive).HasColumnName("Aktif");
            entity.Property(mtd => mtd.OrderIndex).HasColumnName("SiraNo");
            entity.Property(mtd => mtd.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(mtd => mtd.UpdatedDate).HasColumnName("GuncellemeTarihi");
        });

        modelBuilder.Entity<UserMailTriggerSetting>(entity =>
        {
            entity.ToTable("TabloKullaniciMailAyarlari");
            entity.HasKey(umts => umts.Id);
            entity.Property(umts => umts.Id).HasColumnName("ID");
            entity.Property(umts => umts.TriggerKey).HasColumnName("TetikleyiciAnahtar");
            entity.Property(umts => umts.IsEnabled).HasColumnName("Aktif");
            entity.Property(umts => umts.RecipientEmail).HasColumnName("AliciEmail");
            entity.Property(umts => umts.WithImages).HasColumnName("ResimliMi");
            entity.Property(umts => umts.IntervalDays).HasColumnName("AralikGun");
            entity.Property(umts => umts.EndTime).HasColumnName("BitisSaati");
            entity.Property(umts => umts.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(umts => umts.UpdatedDate).HasColumnName("GuncellemeTarihi");
        });

        modelBuilder.Entity<ScenarioType>(entity =>
        {
            entity.ToTable("TabloSenaryoTipleri");
            entity.HasKey(st => st.Id);
            entity.Property(st => st.Id).HasColumnName("ID");
            entity.Property(st => st.ScenarioName).HasColumnName("SenaryoAdi");
            entity.Property(st => st.Description).HasColumnName("Aciklama");
            entity.Property(st => st.Priority).HasColumnName("Oncelik");
            entity.Property(st => st.Color).HasColumnName("Renk");
            entity.Property(st => st.DuplicateWindowMinutes).HasColumnName("TekrarPencereDakika");
            entity.Property(st => st.AllowExit).HasColumnName("CikisaIzinVer");
            entity.Property(st => st.RequireQuota).HasColumnName("KotaGerekli");
            entity.Property(st => st.RequireAccessGroup).HasColumnName("ErisimGrubuGerekli");
            entity.Property(st => st.RequireApartment).HasColumnName("DaireGerekli");
            entity.Property(st => st.AutoOpenBarrier).HasColumnName("OtomatikBariyerAc");
            entity.Property(st => st.IsActive).HasColumnName("Aktif");
            entity.Property(st => st.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(st => st.Name).HasColumnName("Adi");
        });

        modelBuilder.Entity<BlockDefinition>(entity =>
        {
            entity.ToTable("TabloBlokTanimlari");
            entity.HasKey(bd => bd.Id);
            entity.Property(bd => bd.Id).HasColumnName("ID");
            entity.Property(bd => bd.BlockName).HasColumnName("BlokAdi");
            entity.Property(bd => bd.Description).HasColumnName("Aciklama");
            entity.Property(bd => bd.IsActive).HasColumnName("Aktif");
            entity.Property(bd => bd.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(bd => bd.UpdatedDate).HasColumnName("GuncellemeTarihi");
        });

        modelBuilder.Entity<AccessGroup>(entity =>
        {
            entity.ToTable("TabloErisimGruplari");
            entity.HasKey(ag => ag.Id);
            entity.Property(ag => ag.Id).HasColumnName("ID");
            entity.Property(ag => ag.GroupName).HasColumnName("GrupAdi");
            entity.Property(ag => ag.Description).HasColumnName("Aciklama");
            entity.Property(ag => ag.StartTime).HasColumnName("BaslangicSaati");
            entity.Property(ag => ag.EndTime).HasColumnName("BitisSaati");
            entity.Property(ag => ag.AllowWeekends).HasColumnName("HaftaSonuIzin");
            entity.Property(ag => ag.AllowMonday).HasColumnName("PazartesiIzin");
            entity.Property(ag => ag.AllowTuesday).HasColumnName("SaliIzin");
            entity.Property(ag => ag.AllowWednesday).HasColumnName("CarsambaIzin");
            entity.Property(ag => ag.AllowThursday).HasColumnName("PersembeIzin");
            entity.Property(ag => ag.AllowFriday).HasColumnName("CumaIzin");
            entity.Property(ag => ag.AllowSaturday).HasColumnName("CumartesiIzin");
            entity.Property(ag => ag.AllowSunday).HasColumnName("PazarIzin");
            entity.Property(ag => ag.IsActive).HasColumnName("Aktif");
            entity.Property(ag => ag.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(ag => ag.CreatedBy).HasColumnName("OlusturanID");
            entity.Property(ag => ag.TimeSlotStart).HasColumnName("ZamanDilimiBaslangic");
            entity.Property(ag => ag.TimeSlotEnd).HasColumnName("ZamanDilimiBitis");
            entity.Property(ag => ag.MaxVehicleCount).HasColumnName("MaksimumAracSayisi");
            entity.Property(ag => ag.BlockId).HasColumnName("BlokID");
            entity.Property(ag => ag.UnitNumber).HasColumnName("BirimNo");
        });

        modelBuilder.Entity<CapacityGroup>(entity =>
        {
            entity.ToTable("TabloKapasiteGruplari");
            entity.HasKey(cg => cg.Id);
            entity.Property(cg => cg.Id).HasColumnName("ID");
            entity.Property(cg => cg.GroupName).HasColumnName("GrupAdi");
            entity.Property(cg => cg.TotalCapacity).HasColumnName("ToplamKapasite");
            entity.Property(cg => cg.IsActive).HasColumnName("Aktif");
            entity.Property(cg => cg.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(cg => cg.UpdatedDate).HasColumnName("GuncellemeTarihi");
            entity.Property(cg => cg.IsCapacityEnabled).HasColumnName("KapasiteAktifMi");
        });

        modelBuilder.Entity<GuestVehicle>(entity =>
        {
            entity.ToTable("TabloMisafirAraclar");
            entity.HasKey(gv => gv.Id);
            entity.Property(gv => gv.Id).HasColumnName("ID");
            entity.Property(gv => gv.PlateNumber).HasColumnName("Plaka");
            entity.Property(gv => gv.GuestName).HasColumnName("MisafirAdi");
            entity.Property(gv => gv.ResidentName).HasColumnName("SakinAdi");
            entity.Property(gv => gv.TransitionGroupId).HasColumnName("GecisGrubuID");
            entity.Property(gv => gv.EntryDateTime).HasColumnName("GirisTarihSaat");
            entity.Property(gv => gv.EstimatedExitDateTime).HasColumnName("TahminiCikisTarihSaat");
            entity.Property(gv => gv.Status).HasColumnName("Durum");
            entity.Property(gv => gv.Notes).HasColumnName("Notlar");
            entity.Property(gv => gv.CreatedBy).HasColumnName("OlusturanID");
            entity.Property(gv => gv.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(gv => gv.UpdatedDate).HasColumnName("GuncellemeTarihi");
            entity.Property(gv => gv.IsActive).HasColumnName("Aktif");
            entity.Property(gv => gv.EntryTime).HasColumnName("GirisSaati");
            entity.Property(gv => gv.ExitTime).HasColumnName("CikisSaati");
            entity.Property(gv => gv.BarrierOpened).HasColumnName("BariyerAcildi");
            entity.Property(gv => gv.CameraId).HasColumnName("KameraID");
            entity.Property(gv => gv.ExitUser).HasColumnName("CikisKullanici");
            entity.Property(gv => gv.ExitCameraId).HasColumnName("CikisKameraID");
            entity.Property(gv => gv.ExitCameraName).HasColumnName("CikisKameraAdi");
            entity.Property(gv => gv.PassagePoints).HasColumnName("GecisNoktalari");
            entity.Property(gv => gv.LastAction).HasColumnName("SonIslem");
            entity.Property(gv => gv.PlateImagePath).HasColumnName("PlakaResimYolu");
            entity.Property(gv => gv.VehicleImagePath).HasColumnName("AracResimYolu");
            entity.Property(gv => gv.VehicleModel).HasColumnName("AracModeli");
            entity.Property(gv => gv.VehicleColor).HasColumnName("AracRengi");
            entity.Property(gv => gv.VehicleBrand).HasColumnName("AracMarkasi");
            entity.Property(gv => gv.GuestSurname).HasColumnName("MisafirSoyadi");
            entity.Property(gv => gv.TcNo).HasColumnName("TcNo");
            entity.Property(gv => gv.Block).HasColumnName("Blok");
            entity.Property(gv => gv.Apartment).HasColumnName("Daire");
            entity.Property(gv => gv.ResidentSurname).HasColumnName("SakinSoyadi");
            entity.Property(gv => gv.PassType).HasColumnName("GecisTipi");
            entity.Property(gv => gv.VisitDuration).HasColumnName("ZiyaretSuresi");
            entity.Property(gv => gv.DurationUnit).HasColumnName("SureBirimi");
            entity.Property(gv => gv.StopOnExit).HasColumnName("CikistaDurdur");
            entity.Property(gv => gv.GuestCancelled).HasColumnName("MisafirIptalEdildi");
            entity.Property(gv => gv.DenyExitIfOvertime).HasColumnName("SureAsimindaCikisEngelle");
        });

        modelBuilder.Entity<MailServerConfiguration>(entity =>
        {
            entity.ToTable("TabloMailSunucuYapilandirma");
            entity.HasKey(msc => msc.Id);
            entity.Property(msc => msc.Id).HasColumnName("ID");
            entity.Property(msc => msc.MailType).HasColumnName("MailTipi");
            entity.Property(msc => msc.SmtpServer).HasColumnName("SmtpSunucu");
            entity.Property(msc => msc.SmtpPort).HasColumnName("SmtpPort");
            entity.Property(msc => msc.SenderEmail).HasColumnName("GondericiEmail");
            entity.Property(msc => msc.SenderPassword).HasColumnName("GondericiSifre");
            entity.Property(msc => msc.UseSslTls).HasColumnName("SslTlsKullan");
            entity.Property(msc => msc.IsActive).HasColumnName("Aktif");
            entity.Property(msc => msc.CreatedDate).HasColumnName("OlusturmaTarihi");
            entity.Property(msc => msc.UpdatedDate).HasColumnName("GuncellemeTarihi");
        });

        modelBuilder.Entity<SubscriberPrice>(entity =>
        {
            entity.ToTable("TabloAboneFiyat");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.AboneId).HasColumnName("Aboneid");
            entity.Property(e => e.TarifeAdi).HasColumnName("Tarifeadi");
            entity.Property(e => e.Fiyat).HasColumnName("Fiyat").HasPrecision(18, 2);
            entity.Property(e => e.BaslangicTarihi).HasColumnName("Baslangictarihi");
            entity.Property(e => e.BitisTarihi).HasColumnName("Bitistarihi");
            entity.Property(e => e.OdemeTarihi).HasColumnName("Odemetarihi");
            entity.Property(e => e.OdemeTipiAdi).HasColumnName("Odemetipiadi");
            entity.Property(e => e.Operator).HasColumnName("Operator");
            entity.Property(e => e.Aciklama).HasColumnName("Aciklama");
            entity.Property(e => e.AylikGirisSayisi).HasColumnName("Aylikgirissayisi");
            entity.Property(e => e.MevcutGirisSayisi).HasColumnName("Mevcutgirissayisi");
            entity.Property(e => e.Sinirsiz).HasColumnName("Sinirsiz");
            entity.Property(e => e.KotaSifirlamaTarihi).HasColumnName("Kotasifirlamatarihi");
            entity.Property(e => e.LokasyonID).HasColumnName("LokasyonID");
        });

        modelBuilder.Entity<SubscriberRefund>(entity =>
        {
            entity.ToTable("TabloAboneIade");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.AboneId).HasColumnName("Aboneid");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.IadeTutari).HasColumnName("Iadetutari").HasPrecision(18, 2);
            entity.Property(e => e.IadeTarihi).HasColumnName("Iadetarihi");
            entity.Property(e => e.Operator).HasColumnName("Operator");
            entity.Property(e => e.Aciklama).HasColumnName("Aciklama");
        });

        modelBuilder.Entity<DebtorList>(entity =>
        {
            entity.ToTable("TabloBorcluListesi");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.BorcTutari).HasColumnName("Borctutari").HasPrecision(18, 2);
            entity.Property(e => e.BorcTarihi).HasColumnName("Borctarihi");
            entity.Property(e => e.TarifeAdi).HasColumnName("Tarifeadi");
            entity.Property(e => e.Aciklama).HasColumnName("Aciklama");
            entity.Property(e => e.Odendi).HasColumnName("Odendi");
            entity.Property(e => e.OdemeTarihi).HasColumnName("Odemetarihi");
            entity.Property(e => e.LokasyonID).HasColumnName("LokasyonID");
        });

        modelBuilder.Entity<HgsTahsilat>(entity =>
        {
            entity.ToTable("TabloHgsTahsilat");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.Tarihsaat).HasColumnName("Tarihsaat");
            entity.Property(e => e.AboneID).HasColumnName("AboneID");
            entity.Property(e => e.GecisID).HasColumnName("GecisID");
            entity.Property(e => e.HGSOdemeReferansNo).HasColumnName("HGSOdemeReferansNo");
            entity.Property(e => e.Fiyat).HasColumnName("Fiyat").HasPrecision(18, 2);
            entity.Property(e => e.LokasyonID).HasColumnName("LokasyonID");
            entity.Property(e => e.IslemOk).HasColumnName("islemOk");
            entity.Property(e => e.DataLog).HasColumnName("DataLog");
        });

        modelBuilder.Entity<CardTariffMapping>(entity =>
        {
            entity.ToTable("TabloKartTarifeEslestirme");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.KartID).HasColumnName("KartID");
            entity.Property(e => e.TarifeAdi).HasColumnName("TarifeAdi");
        });

        modelBuilder.Entity<PaymentType>(entity =>
        {
            entity.ToTable("TabloOdemeTipi");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.OdemeTipi).HasColumnName("Odemetipi");
            entity.Property(e => e.AsimdaUcretCiksin).HasColumnName("AsimdaUcretCiksin");
        });

        modelBuilder.Entity<PrepaidFee>(entity =>
        {
            entity.ToTable("TabloOnOdemeUcret");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.TarifeAdi).HasColumnName("TarifeAdi");
            entity.Property(e => e.Sure).HasColumnName("Sure");
            entity.Property(e => e.Fiyat).HasColumnName("Fiyat").HasPrecision(18, 2);
            entity.Property(e => e.KisiBasiUcret).HasColumnName("KisiBasiUcret").HasPrecision(18, 2);
            entity.Property(e => e.YazarKasaPlu).HasColumnName("YazarKasaPlu");
            entity.Property(e => e.Aciklama).HasColumnName("Aciklama");
        });

        modelBuilder.Entity<PlateTariffMapping>(entity =>
        {
            entity.ToTable("TabloPlakaTarifeEslestirme");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.TarifeAdi).HasColumnName("TarifeAdi");
            entity.Property(e => e.BolumAdi).HasColumnName("BolumAdi");
        });

        modelBuilder.Entity<PlateTimeExceed>(entity =>
        {
            entity.ToTable("TabloPlakaSureAsim");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.CikisTarihsaat).HasColumnName("CikisTarihsaat");
        });

        modelBuilder.Entity<CentralPaymentExit>(entity =>
        {
            entity.ToTable("TabloMerkeziOdemeCikis");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.IslemTarihsaat).HasColumnName("islemtarihsaat");
            entity.Property(e => e.CikisTarihsaat).HasColumnName("Cikistarihsaat");
        });

        modelBuilder.Entity<QueueNumber>(entity =>
        {
            entity.ToTable("TabloSira");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.SiraNo).HasColumnName("SiraNo").HasPrecision(18, 2);
        });

        modelBuilder.Entity<ValetParking>(entity =>
        {
            entity.ToTable("TabloVale");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.GirisTarihi).HasColumnName("GirisTarihi");
            entity.Property(e => e.CikisTarihi).HasColumnName("CikisTarihi");
            entity.Property(e => e.CikisYapti).HasColumnName("CikisYapti");
            entity.Property(e => e.AdiSoyadi).HasColumnName("AdiSoyadi");
            entity.Property(e => e.Telefon).HasColumnName("Telefon");
            entity.Property(e => e.Bilgi).HasColumnName("Bilgi");
            entity.Property(e => e.Notu).HasColumnName("Notu");
        });

        modelBuilder.Entity<Memorial>(entity =>
        {
            entity.ToTable("TabloMemorial");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Plaka).HasColumnName("Plaka");
            entity.Property(e => e.GirisTarihsaat).HasColumnName("Giristarihi");
            entity.Property(e => e.CikisTarihsaat).HasColumnName("Cikistarihi");
            entity.Property(e => e.GirisKamera).HasColumnName("Giriskamera");
            entity.Property(e => e.CikisKamera).HasColumnName("Cikiskamera");
            entity.Property(e => e.TarifeAdi).HasColumnName("Tarifeadi");
            entity.Property(e => e.Fiyat).HasColumnName("Fiyat").HasPrecision(18, 2);
            entity.Property(e => e.OdemeTipi).HasColumnName("Odemetipi");
            entity.Property(e => e.Operator).HasColumnName("Operator");
            entity.Property(e => e.Aciklama).HasColumnName("Aciklama");
            entity.Property(e => e.LokasyonID).HasColumnName("LokasyonID");
            entity.Property(e => e.AboneMi).HasColumnName("Abonemi");
            entity.Property(e => e.Sure).HasColumnName("Sure");
        });

        modelBuilder.Entity<ClientStation>(entity =>
        {
            entity.ToTable("TabloClient");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.LokasyonID).HasColumnName("LokasyonID");
            entity.Property(e => e.LokasyonAdi).HasColumnName("LokasyonAdi");
            entity.Property(e => e.IpAdresi).HasColumnName("IpAdresi");
            entity.Property(e => e.MacAdresi).HasColumnName("MacAdresi");
            entity.Property(e => e.Aktif).HasColumnName("Aktif");
            entity.Property(e => e.SonSinyal).HasColumnName("SonSinyal");
            entity.Property(e => e.Versiyon).HasColumnName("Versiyon");
            entity.Property(e => e.ClientTipi).HasColumnName("ClientTipi");
        });

        modelBuilder.Entity<SystemCode>(entity =>
        {
            entity.ToTable("TabloCode");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.KodTipi).HasColumnName("KodTipi");
            entity.Property(e => e.KodDegeri).HasColumnName("KodDegeri");
            entity.Property(e => e.Aciklama).HasColumnName("Aciklama");
            entity.Property(e => e.SiraIndex).HasColumnName("SiraIndex");
            entity.Property(e => e.Aktif).HasColumnName("Aktif");
        });

        modelBuilder.Entity<VersionInfo>(entity =>
        {
            entity.ToTable("TabloVersiyon");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.LokasyonID).HasColumnName("LokasyonID");
            entity.Property(e => e.Versiyon).HasColumnName("Versiyon");
            entity.Property(e => e.LokasyonAdi).HasColumnName("LokasyonAdi");
            entity.Property(e => e.AktifKullanici).HasColumnName("AktifKullanici");
            entity.Property(e => e.BaslangicSaati).HasColumnName("BaslangicSaati");
            entity.Property(e => e.ProgramUpTime).HasColumnName("ProgramUpTime");
        });

        modelBuilder.Entity<WebApiQueue>(entity =>
        {
            entity.ToTable("TabloWebApi");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.LokasyonID).HasColumnName("LokasyonID");
            entity.Property(e => e.TarihSaat).HasColumnName("TarihSaat");
            entity.Property(e => e.WebApiGonder).HasColumnName("WebApiGonder");
            entity.Property(e => e.WebApiLink).HasColumnName("WebApiLink");
            entity.Property(e => e.WebApiData).HasColumnName("WebApiData");
            entity.Property(e => e.WebApiIslemOkData).HasColumnName("WebApislemOkData");
            entity.Property(e => e.WebApiContentType).HasColumnName("WebApiContentType");
            entity.Property(e => e.WebApiGonderildi).HasColumnName("WebApiGonderildi");
        });

        modelBuilder.Entity<SpeedCorridorCamera>(entity =>
        {
            entity.ToTable("TabloHizKoridorKamera");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.KameraAdi).HasColumnName("KameraAdi");
            entity.Property(e => e.KameraIP).HasColumnName("KameraIP");
            entity.Property(e => e.KameraID).HasColumnName("KameraID");
            entity.Property(e => e.HizLimiti).HasColumnName("HizLimiti");
            entity.Property(e => e.Yon).HasColumnName("Yon");
            entity.Property(e => e.Mesafe).HasColumnName("Mesafe");
            entity.Property(e => e.EslesmeKameraID).HasColumnName("EslesmeKameraID");
        });
    }
}