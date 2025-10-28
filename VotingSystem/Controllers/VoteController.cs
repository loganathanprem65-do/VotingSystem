using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VotingSystem.Data;
using VotingSystem.Models;

namespace VotingSystem.Controllers
{
    [Route("api/vote")]
    [ApiController]
    public class VoteController : ControllerBase
    {
        private readonly AppDbContext _context;

        public VoteController(AppDbContext context)
        {
            _context = context;
        }

        // Get active candidates
        [HttpGet("candidates")]
        public IActionResult GetCandidates()
        {
            var candidates = _context.Candidates
                .Where(c => c.IsActive)
                .Select(c => new { c.CandidateId, c.Name, c.PhotoUrl, c.VoteCount })
                .ToList();

            return Ok(candidates);
        }

        // Cast vote (no timestamp)
        [HttpPost("cast")]
        public async Task<IActionResult> CastVote([FromForm] string voterId, [FromForm] int candidateId)
        {
            try
            {
                // Find user by voterId only
                var user = _context.Users.AsNoTracking().FirstOrDefault(u => u.VoterId == voterId);
                if (user == null)
                    return NotFound(new { message = "❌ Invalid Voter ID!" });

                if (user.HasVoted)
                    return BadRequest(new { message = "⚠️ You have already voted!" });

                var candidate = _context.Candidates.AsNoTracking().FirstOrDefault(c => c.CandidateId == candidateId);
                if (candidate == null)
                    return NotFound(new { message = "❌ Candidate not found!" });

                // Only update the fields we care about
                _context.Users.Attach(user);
                user.HasVoted = true;

                _context.Candidates.Attach(candidate);
                candidate.VoteCount++;

                await _context.SaveChangesAsync();

                return Ok(new { message = $"✅ Vote successfully casted for {candidate.Name}!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "❌ Server error: " + ex.Message });
            }
        }


    }
}
