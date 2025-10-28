using System.ComponentModel.DataAnnotations;

namespace VotingSystem.Models
{
    public class VotingSession
    {
        public int VotingSessionId { get; set; }

        public bool IsActive { get; set; } = false;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }
    }
}
