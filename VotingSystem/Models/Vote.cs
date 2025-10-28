using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VotingSystem.Models
{
    public class Vote
    {
        [Key]
        public int VoteId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int CandidateId { get; set; }

        // Optional navigation properties
        [ForeignKey("UserId")]
        public User User { get; set; }

        [ForeignKey("CandidateId")]
        public Candidate Candidate { get; set; }
    }
}
