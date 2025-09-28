// Controllers/ResumesController.cs
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Logging;

namespace ResumeScreener.Controllers
{
    public class ResumesController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ResumesController> _logger;
        private readonly string _uploadFolder;
        private readonly string _metaFile;
        private static readonly string[] permittedExtensions = { ".txt" }; // Only TXT for now

        public ResumesController(IWebHostEnvironment env, ILogger<ResumesController> logger)
        {
            _env = env;
            _logger = logger;
            _uploadFolder = Path.Combine(_env.WebRootPath, "uploads");
            _metaFile = Path.Combine(_uploadFolder, "metadata.json");
            if (!Directory.Exists(_uploadFolder)) Directory.CreateDirectory(_uploadFolder);
        }

        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile resume)
        {
            if (resume == null || resume.Length == 0)
            {
                ModelState.AddModelError("resume", "Please choose a file.");
                return View();
            }

            var ext = Path.GetExtension(resume.FileName).ToLowerInvariant();
            if (!permittedExtensions.Contains(ext))
            {
                ModelState.AddModelError("resume", "Invalid file type. Allowed: txt");
                return View();
            }

            if (resume.Length > 10 * 1024 * 1024) // Max 10 MB
            {
                ModelState.AddModelError("resume", "File too large. Max 10 MB.");
                return View();
            }

            var storedFileName = $"{Guid.NewGuid()}{ext}";
            var storedPath = Path.Combine(_uploadFolder, storedFileName);

            try
            {
                using (var stream = new FileStream(storedPath, FileMode.Create))
                {
                    await resume.CopyToAsync(stream);
                }

                // Extract email and skills only from TXT
                var extractedText = await System.IO.File.ReadAllTextAsync(storedPath);
                var email = ExtractEmail(extractedText);
                var skills = ExtractSkills(extractedText);

                // Save metadata
                var meta = LoadMetadata();
                meta.Add(new ResumeMeta
                {
                    OriginalFileName = resume.FileName,
                    StoredFileName = storedFileName,
                    UploadTime = DateTime.UtcNow,
                    Size = resume.Length,
                    ContentType = resume.ContentType ?? "",
                    Email = email,
                    Skills = skills
                });
                SaveMetadata(meta);

                TempData["Success"] = "File uploaded successfully.";
                return RedirectToAction("List");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving file");
                ModelState.AddModelError("", "Server error while saving file.");
                return View();
            }
        }

        [HttpGet]
        public IActionResult List()
        {
            var meta = LoadMetadata().OrderByDescending(m => m.UploadTime).ToList();
            return View(meta);
        }

        [HttpGet]
        public IActionResult Download(string id)
        {
            if (string.IsNullOrEmpty(id)) return BadRequest();
            var path = Path.Combine(_uploadFolder, id);
            if (!System.IO.File.Exists(path)) return NotFound();

            var provider = new FileExtensionContentTypeProvider();
            if (!provider.TryGetContentType(path, out var contentType))
            {
                contentType = "application/octet-stream";
            }

            var original = LoadMetadata().FirstOrDefault(m => m.StoredFileName == id)?.OriginalFileName ?? id;
            return PhysicalFile(path, contentType, original);
        }

        #region Helpers
        private List<ResumeMeta> LoadMetadata()
        {
            if (!System.IO.File.Exists(_metaFile)) return new List<ResumeMeta>();
            var json = System.IO.File.ReadAllText(_metaFile);
            return JsonSerializer.Deserialize<List<ResumeMeta>>(json) ?? new List<ResumeMeta>();
        }

        private void SaveMetadata(List<ResumeMeta> meta)
        {
            var json = JsonSerializer.Serialize(meta, new JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText(_metaFile, json);
        }

        private static string ExtractEmail(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var m = Regex.Match(text, @"[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}");
            return m.Success ? m.Value : "";
        }

        private static List<string> ExtractSkills(string text)
        {
            if (string.IsNullOrEmpty(text)) return new List<string>();
            var keywords = new[] { "c#", ".net", "asp.net", "sql", "azure", "docker", "kubernetes", "react", "javascript", "python", "java", "aws" };
            return keywords.Where(k => text.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                           .Select(s => s.ToUpperInvariant())
                           .Distinct()
                           .ToList();
        }
        #endregion

        public class ResumeMeta
        {
            public string OriginalFileName { get; set; } = "";
            public string StoredFileName { get; set; } = "";
            public DateTime UploadTime { get; set; }
            public long Size { get; set; }
            public string ContentType { get; set; } = "";
            public string Email { get; set; } = "";
            public List<string> Skills { get; set; } = new List<string>();
        }
    }
}
