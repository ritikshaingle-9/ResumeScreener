using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Linq;

namespace ResumeScreener.Services
{
    public class ResumeParser : IResumeParser
    {
        // small built-in skill keywords - you can expand this list or load from JSON later
        private static readonly string[] KnownSkillKeywords = new[] {
            "c#", ".net", "asp.net", "asp.net core", "sql", "sql server", "azure", "aws",
            "docker", "kubernetes", "react", "javascript", "python", "java", "node"
        };

        public async Task<ResumeParseResult> ParseFromFileAsync(string filePath)
        {
            var r = new ResumeParseResult();

            if (!File.Exists(filePath)) return r;

            var ext = Path.GetExtension(filePath).ToLowerInvariant();
            string text = "";

            // For now support TXT only (if you later add PDF/DOCX packages, add logic here)
            if (ext == ".txt")
            {
                text = await File.ReadAllTextAsync(filePath);
            }
            else
            {
                // fallback: try to read as text to be safe
                try { text = await File.ReadAllTextAsync(filePath); } catch { text = ""; }
            }

            r.FullText = text ?? "";

            // email
            var m = Regex.Match(r.FullText, @"[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}");
            r.Email = m.Success ? m.Value : "";

            // skills - simple keyword matching
            var foundSkills = KnownSkillKeywords
                .Where(k => r.FullText.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(s => s.ToUpperInvariant())
                .Distinct()
                .ToList();
            r.Skills = foundSkills;

            // education: search for degree keywords (simple)
            var degreeKeywords = new[] { "bachelor", "b.sc", "b.tech", "b.e", "master", "m.sc", "m.tech", "mba", "phd" };
            r.Education = degreeKeywords.Where(k => r.FullText.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                                        .Select(s => s.ToUpperInvariant()).Distinct().ToList();

            // projects: look for "project" headings (very basic)
            var projectMatches = Regex.Matches(r.FullText, @"(?i)(project[:\s\-].{0,200})");
            r.Projects = projectMatches.Select(x => x.Value.Trim()).Distinct().ToList();

            // experience estimation: prefer explicit "X years" or compute from date ranges
            r.ExperienceYears = EstimateExperienceYears(r.FullText);

            return r;
        }

        private int EstimateExperienceYears(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;

            // 1) look for explicit "X year(s)"
            var m = Regex.Match(text, @"(\d{1,2})\s+years?", RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out var num))
            {
                return num;
            }

            // 2) look for date ranges like "2018 - 2023" or "Jan 2019 - Present"
            var rangeRegex = new Regex(@"\b(19|20)\d{2}\b\s*(?:-|to|–)\s*(?:Present|present|(19|20)\d{2})", RegexOptions.IgnoreCase);
            var matches = rangeRegex.Matches(text);
            double totalYears = 0;
            foreach (System.Text.RegularExpressions.Match match in matches)
            {
                try
                {
                    var parts = Regex.Split(match.Value, @"(?:-|to|–)", RegexOptions.IgnoreCase);
                    if (parts.Length >= 2)
                    {
                        var startStr = Regex.Match(parts[0], @"(19|20)\d{2}").Value;
                        var endStr = Regex.Match(parts[1], @"(19|20)\d{2}").Value;
                        if (int.TryParse(startStr, out var startYear))
                        {
                            double endYear;
                            if (string.IsNullOrEmpty(endStr))
                                endYear = DateTime.UtcNow.Year;
                            else if (int.TryParse(endStr, out var ey))
                                endYear = ey;
                            else endYear = DateTime.UtcNow.Year;

                            totalYears += Math.Max(0, endYear - startYear);
                        }
                    }
                }
                catch { /* ignore parsing issues */ }
            }
            if (totalYears > 0) return (int)Math.Round(totalYears);

            // fallback 0
            return 0;
        }
    }
}
