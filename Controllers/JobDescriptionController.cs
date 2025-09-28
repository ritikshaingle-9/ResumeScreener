// Controllers/JobDescriptionController.cs
using ResumeScreener.Models;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

public class JobDescriptionController : Controller
{
    private static List<JobDescription> _jobDescriptions = new List<JobDescription>();

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(JobDescription model, string RequiredSkillsInput)
    {
        if (!string.IsNullOrEmpty(RequiredSkillsInput))
        {
            model.RequiredSkills = new List<string>(RequiredSkillsInput.Split(','));
        }

        _jobDescriptions.Add(model); // Later replace with DB storage
        TempData["Success"] = "Job description saved!";
        return RedirectToAction("List");
    }

    [HttpGet]
    public IActionResult List()
    {
        return View(_jobDescriptions);
    }
}
