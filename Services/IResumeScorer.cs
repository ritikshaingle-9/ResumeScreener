using ResumeScreener.Services;
using System.Collections.Generic;

namespace ResumeScreener.Services
{
    public class ScoreResult
    {
        public double Score { get; set; }
        public double SkillScore { get; set; }
        public double ExperienceScore { get; set; }
        public double EducationScore { get; set; }
        public List<string> MissingSkills { get; set; } = new();
    }

    public interface IResumeScorer
    {
        ScoreResult Score(ResumeParseResult parsed, ResumeScreener.Models.JobDescription job);
    }
}
