using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VotingSystem.Pages
{
    public class VoteModel : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public string VoterId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string DateOfBirth { get; set; }

        public void OnGet(string voterId, string dob)
        {
            VoterId = voterId;
            DateOfBirth = dob;
        }
    }
}
