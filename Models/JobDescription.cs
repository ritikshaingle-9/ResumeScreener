using System.Collections.Generic;

namespace ResumeScreener.Models
{
    public class JobDescription
    {
        public string Role { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> RequiredSkills { get; set; } = new List<string>();  // <- List<string>
        public int MinExperienceYears { get; set; } = 0;
    }
}
