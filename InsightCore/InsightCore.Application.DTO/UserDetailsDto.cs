using System;
using System.Collections.Generic;
using System.Text;

namespace InsightCore.Application.DTO
{
    public class UserDetailsDto
    {
        public StudentDetailDto Student { get; set; }
        public CoachDetailDto Coach { get; set; }
        public string? ProfilePictureKey { get; set; }
        public string? BannerPictureKey { get; set; }
        public string? PreferredLanguage { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsSupervisor { get; set; }
        public CoachEntitlementDto? Subscription { get; set; }
    }
}
