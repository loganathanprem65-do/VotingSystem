using System.ComponentModel.DataAnnotations;

namespace VotingSystem.Models
{
    public class Candidate
    {
        public int CandidateId { get; set; }

        [Required]
        public string Name { get; set; }

        public string PhotoUrl { get; set; }

        public int VoteCount { get; set; } = 0;
        public bool IsActive { get; set; } = true;

    }
}
