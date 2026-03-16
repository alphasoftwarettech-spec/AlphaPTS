using System.Drawing;

namespace AlphaPTS.UI
{
    public static class ColorScheme
    {
        // Ana renkler - Daha soft ve göz yormayan
        public static readonly Color Background = Color.FromArgb(240, 242, 245);
        public static readonly Color Panel = Color.FromArgb(255, 255, 255);
        public static readonly Color Border = Color.FromArgb(220, 223, 230);
        
        // Text renkleri
        public static readonly Color TextPrimary = Color.FromArgb(33, 37, 41);
        public static readonly Color TextSecondary = Color.FromArgb(108, 117, 125);
        public static readonly Color TextLight = Color.FromArgb(134, 142, 150);
        
        // Buton renkleri - Daha açık tonlar
        public static readonly Color Primary = Color.FromArgb(41, 128, 185);      // Mavi
        public static readonly Color Success = Color.FromArgb(39, 174, 96);       // Yeşil
        public static readonly Color Warning = Color.FromArgb(243, 156, 18);      // Turuncu
        public static readonly Color Danger = Color.FromArgb(231, 76, 60);        // Kırmızı
        public static readonly Color Info = Color.FromArgb(52, 152, 219);         // Açık Mavi
        public static readonly Color Secondary = Color.FromArgb(149, 165, 166);   // Gri
        
        // Durum renkleri - Soft
        public static readonly Color StatusConnected = Color.FromArgb(46, 204, 113);
        public static readonly Color StatusError = Color.FromArgb(231, 76, 60);
        public static readonly Color StatusWarning = Color.FromArgb(241, 196, 15);
        public static readonly Color StatusIdle = Color.FromArgb(189, 195, 199);
        
        // Kamera panel renkleri
        public static readonly Color CameraPanelHeader = Color.FromArgb(52, 73, 94);
        public static readonly Color CameraPanelFooter = Color.FromArgb(236, 240, 241);
        public static readonly Color CameraPanelVideo = Color.FromArgb(44, 62, 80);
        
        // Liste renkleri
        public static readonly Color ListHeaderBackground = Color.FromArgb(236, 240, 241);
        public static readonly Color ListAlternateRow = Color.FromArgb(250, 251, 252);
        public static readonly Color ListSelectedRow = Color.FromArgb(224, 242, 254);
        
        // Log renkleri - Daha açık
        public static readonly Color LogSuccess = Color.FromArgb(209, 242, 235);
        public static readonly Color LogError = Color.FromArgb(248, 215, 218);
        public static readonly Color LogWarning = Color.FromArgb(255, 243, 205);
        
        // Card/Panel arka plan
        public static readonly Color CardBackground = Color.FromArgb(248, 249, 250);
    }
}
