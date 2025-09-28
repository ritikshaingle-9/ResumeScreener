using System.Collections.Generic;

namespace ResumeScreener.Models
{
    public class Candidate
    {
        public int Id { get; set; }

        // Initialize string properties to avoid nullable warnings
        public string Name { get; set; } = string.Empty;
        public string Skills { get; set; } = string.Empty; // e.g., "Java, SQL, React"
        public int YearsOfExperience { get; set; }
        public string Education { get; set; } = string.Empty;
        public int MatchScore { get; set; } = 0; // e.g., 85

        // Feature 6: Missing skills
        public List<string> MissingSkills { get; set; } = new List<string>();
    }
}
