using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ResumeScreener.Models;
using ResumeScreener.Services;

namespace ResumeScreener.Controllers
{
    public class JobDescriptionController : Controller
    {
        // In-memory store (replace with DB later)
        private static List<JobDescription> _jobDescriptions = new List<JobDescription>();

        private readonly IWebHostEnvironment _env;
        private readonly IResumeParser _parser;
        private readonly IResumeScorer _scorer;
        private readonly ILogger<JobDescriptionController> _logger;

        public JobDescriptionController(
            IWebHostEnvironment env,
            IResumeParser parser,
            IResumeScorer scorer,
            ILogger<JobDescriptionController> logger)
        {
            _env = env;
            _parser = parser;
            _scorer = scorer;
            _logger = logger;
        }

        // Show form to create job description
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // Save job description
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(JobDescription model, string RequiredSkillsInput)
        {
            if (!string.IsNullOrWhiteSpace(RequiredSkillsInput))
            {
                model.RequiredSkills = RequiredSkillsInput.Split(',')
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
            }

            _jobDescriptions.Add(model);
            TempData["Success"] = "Job description saved!";
            return RedirectToAction("List");
        }

        // Show all saved job descriptions
        [HttpGet]
        public IActionResult List()
        {
            return View(_jobDescriptions);
        }

        // Evaluate resumes against a job description
        [HttpGet]
        public async Task<IActionResult> Evaluate(int id = -1)
        {
            JobDescription job;

            if (id < 0) job = _jobDescriptions.LastOrDefault();
            else if (id < _jobDescriptions.Count) job = _jobDescriptions[id];
            else job = null;

            if (job == null) return RedirectToAction("List");

            // Load uploaded resume metadata
            var uploadFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads");
            var metaFile = Path.Combine(uploadFolder, "metadata.json");
            var metas = new List<JsonElement>();
            if (System.IO.File.Exists(metaFile))
            {
                var json = await System.IO.File.ReadAllTextAsync(metaFile);
                metas = JsonSerializer.Deserialize<List<JsonElement>>(json) ?? new List<JsonElement>();
            }

            var results = new List<CandidateScoreViewModel>();

            foreach (var meta in metas)
            {
                string storedName = meta.GetProperty("StoredFileName").GetString() ?? "";
                string originalName = meta.GetProperty("OriginalFileName").GetString() ?? "";

                var filePath = Path.Combine(uploadFolder, storedName);

                var parsed = await _parser.ParseFromFileAsync(filePath);
                var score = _scorer.Score(parsed, job);

                results.Add(new CandidateScoreViewModel
                {
                    OriginalFileName = originalName,
                    StoredFileName = storedName,
                    Email = parsed.Email ?? "",
                    Score = score.Score,
                    SkillScore = score.SkillScore,
                    ExperienceScore = score.ExperienceScore,
                    EducationScore = score.EducationScore,
                    MissingSkills = score.MissingSkills ?? new List<string>(),
                    SkillsFound = parsed.Skills ?? new List<string>(),
                    ExperienceYears = parsed.ExperienceYears
                });
            }

            // Order by total score descending
            var ordered = results.OrderByDescending(r => r.Score).ToList();
            return View("Evaluate", ordered);
        }

        // ViewModel for evaluation results
        public class CandidateScoreViewModel
        {
            public string OriginalFileName { get; set; } = "";
            public string StoredFileName { get; set; } = "";
            public string Email { get; set; } = "";
            public double Score { get; set; }
            public double SkillScore { get; set; }
            public double ExperienceScore { get; set; }
            public double EducationScore { get; set; }
            public List<string> MissingSkills { get; set; } = new List<string>();
            public List<string> SkillsFound { get; set; } = new List<string>();
            public int ExperienceYears { get; set; }
        }
    }
}
