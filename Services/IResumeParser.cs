using System.Threading.Tasks;

namespace ResumeScreener.Services
{
    public class ResumeParseResult
    {
        public string FullText { get; set; } = "";
        public string Email { get; set; } = "";
        public int ExperienceYears { get; set; } = 0;
        public System.Collections.Generic.List<string> Skills { get; set; } = new();
        public System.Collections.Generic.List<string> Education { get; set; } = new();
        public System.Collections.Generic.List<string> Projects { get; set; } = new();
    }

    public interface IResumeParser
    {
        Task<ResumeParseResult> ParseFromFileAsync(string filePath);
    }
}
