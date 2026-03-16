using System;

namespace AlphaPTS.Models
{
    /// <summary>
    /// Geçiş Grubu modeli - Araçların erişim haklarını gruplar
    /// </summary>
    public class AccessGroup
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public AccessGroup()
        {
            IsActive = true;
            CreatedDate = DateTime.Now;
        }
    }
}
