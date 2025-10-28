namespace VotingSystem.Models
{
    public class ElectionReport
    {
        public int CandidateId { get; set; }   
        public string Name { get; set; }       
        public string PhotoUrl { get; set; }   
        public int VoteCount { get; set; }     
    }
}
