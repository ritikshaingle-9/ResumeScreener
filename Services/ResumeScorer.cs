using System;
using System.Linq;
using System.Collections.Generic;
using ResumeScreener.Models;

namespace ResumeScreener.Services
{
    public class ResumeScorer : IResumeScorer
    {
        // weights for the final score (tweakable)
        private const double SkillsWeight = 0.6;
        private const double ExperienceWeight = 0.3;
        private const double EducationWeight = 0.1;

        public ScoreResult Score(ResumeParseResult parsed, JobDescription job)
        {
            var result = new ScoreResult();

            // normalize required skills (case-insensitive)
            var req = job.RequiredSkills ?? new List<string>();
            var reqList = req.Select(r => r.Trim()).Where(r => !string.IsNullOrWhiteSpace(r)).ToList();

            // skill match
            if (reqList.Count == 0)
            {
                result.SkillScore = 100;
            }
            else
            {
                var matched = reqList.Count(r => parsed.Skills.Any(s => s.IndexOf(r, StringComparison.OrdinalIgnoreCase) >= 0));
                result.SkillScore = (double)matched / reqList.Count * 100.0;
                result.MissingSkills = reqList.Where(r => !parsed.Skills.Any(s => s.IndexOf(r, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
            }

            // experience score: cap at 100%
            if (job.MinExperienceYears <= 0)
            {
                result.ExperienceScore = 100;
            }
            else
            {
                result.ExperienceScore = Math.Min(100, (double)parsed.ExperienceYears / job.MinExperienceYears * 100.0);
            }

            // education score: 100 if any education keywords found
            result.EducationScore = parsed.Education != null && parsed.Education.Count > 0 ? 100 : 0;

            // weighted final score
            result.Score = Math.Round(
                (result.SkillScore * SkillsWeight) +
                (result.ExperienceScore * ExperienceWeight) +
                (result.EducationScore * EducationWeight),
                2);

            return result;
        }
    }
}
