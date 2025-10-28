using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using VotingSystem.Data;
using VotingSystem.Hubs;
using VotingSystem.Models;
using System.Globalization;

namespace VotingSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VotingController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IHubContext<VoteHub> _hubContext;

        public VotingController(AppDbContext context, IHubContext<VoteHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // Cast a vote
        [HttpPost("vote")]
        public async Task<IActionResult> Vote(int userId, int candidateId)
        {
            var session = _context.VotingSessions.FirstOrDefault(s => s.IsActive);
            if (session == null) return BadRequest("Voting not active");

            var existingVote = _context.Votes.FirstOrDefault(v => v.UserId == userId && v.CandidateId == candidateId);
            if (existingVote != null) return BadRequest("User has already voted for this candidate");

            var vote = new Vote
            {
                UserId = userId,
                CandidateId = candidateId
            };

            _context.Votes.Add(vote);

            var candidate = _context.Candidates.FirstOrDefault(c => c.CandidateId == candidateId);
            if (candidate != null) candidate.VoteCount++;

            await _context.SaveChangesAsync();

            // Notify all connected clients about the update
            await _hubContext.Clients.All.SendAsync("ReceiveVoteUpdate");
            return Ok("Vote recorded successfully");
        }
        [HttpGet("live-results")]
        public IActionResult GetLiveResults()
        {
            try
            {
                var candidates = _context.Candidates
                    .Select(c => new
                    {
                        c.Name,
                        c.PhotoUrl,
                        VoteCount = _context.Votes.Count(v => v.CandidateId == c.CandidateId)
                    })
                    .OrderByDescending(c => c.VoteCount)
                    .ToList();

                return Ok(candidates);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }


        // Validate voter
        [HttpGet("validate")]
        public IActionResult ValidateVoter(string voterId, string dob)
        {
           
            if (!DateTime.TryParse(dob, out DateTime parsedDob))
                return BadRequest("Invalid date format");

          
            parsedDob = DateTime.SpecifyKind(parsedDob.Date, DateTimeKind.Utc);

            
            var user = _context.Users
                .AsEnumerable() 
                .FirstOrDefault(u =>
                    u.VoterId.Equals(voterId, StringComparison.OrdinalIgnoreCase) &&
                    u.DateOfBirth.Date == parsedDob.Date
                );

            if (user != null)
                return Ok(new { message = "Valid user" });

            return NotFound("User not found");
        }





        [HttpGet("results")]
        public IActionResult GetResults()
        {
            var candidates = _context.Candidates
                .Select(c => new {
                    c.CandidateId,
                    c.Name,
                    c.PhotoUrl,
                    c.VoteCount
                })
                .ToList();

            return Ok(candidates);
        }


    }
}
