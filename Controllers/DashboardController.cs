using Microsoft.AspNetCore.Mvc;
using ResumeScreener.Models;
using ResumeScreener.Data;
using System.Linq;
using System.Collections.Generic;


namespace ResumeScreener.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(string skill = "", int minExp = 0, string education = "")
        {
            var candidates = _context.Candidates.AsQueryable();

            // --- Filters ---
            if (!string.IsNullOrEmpty(skill))
                candidates = candidates.Where(c => c.Skills.Contains(skill));
            if (minExp > 0)
                candidates = candidates.Where(c => c.YearsOfExperience >= minExp);
            if (!string.IsNullOrEmpty(education))
                candidates = candidates.Where(c => c.Education.Contains(education));

            // --- Convert to list to modify ---
            var candidateList = candidates.OrderByDescending(c => c.MatchScore).ToList();

            // --- Feature 6: Calculate Missing Skills ---
            // In real project, get from JobDescription table or input form
            var jobSkills = new List<string> { "Java", "C#", "React", "SQL" };

            foreach (var candidate in candidateList)
            {
                var candidateSkills = candidate.Skills.Split(',').Select(s => s.Trim()).ToList();
                candidate.MissingSkills = jobSkills.Except(candidateSkills).ToList();
            }

            // --- Feature 6: Top 3 Candidates ---
            var topCandidates = candidateList.Take(3).ToList();
            ViewBag.TopCandidates = topCandidates;

            return View(candidateList);
        }
    }
}
