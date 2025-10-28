using iText.IO.Font.Constants;
using iText.IO.Image;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Borders;
using iText.Layout.Element;
using iText.Layout.Properties;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using VotingSystem.Data;
using VotingSystem.Hubs;
using VotingSystem.Models;
using VotingSystem.Services;

namespace VotingSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<VoteHub> _hub;

        public AdminController(AppDbContext context, IWebHostEnvironment env, IHubContext<VoteHub> hub)
        {
            _context = context;
            _env = env;
            _hub = hub;
        }

        // ---------------- Add Candidate ----------------
        [HttpPost("add-candidate")]
        public async Task<IActionResult> AddCandidate([FromForm] string name, [FromForm] IFormFile photo)
        {
            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new { message = "Candidate name is required." });

            if (photo == null || photo.Length == 0)
                return BadRequest(new { message = "Photo is required." });

            var imagesFolder = Path.Combine(_env.WebRootPath, "images");
            Directory.CreateDirectory(imagesFolder);

            var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(photo.FileName)}";
            var imagePath = Path.Combine(imagesFolder, uniqueFileName);

            using (var stream = new FileStream(imagePath, FileMode.Create))
                await photo.CopyToAsync(stream);

            var candidate = new Candidate
            {
                Name = name,
                PhotoUrl = "/images/" + uniqueFileName,
                IsActive = false
            };

            _context.Candidates.Add(candidate);
            await _context.SaveChangesAsync();

            await _hub.Clients.All.SendAsync("ReceiveSessionUpdate", $"✅ New candidate added: {name}");

            return Ok(new { message = "✅ Candidate added successfully!" });
        }

        // ---------------- Add User ----------------
        [HttpPost("add-user")]
        public async Task<IActionResult> AddUser([FromBody] User user)
        {
            if (user == null || string.IsNullOrWhiteSpace(user.VoterId))
                return BadRequest(new { message = "VoterId is required." });

            if (user.DateOfBirth == default)
                return BadRequest(new { message = "DateOfBirth is required." });

            try
            {
                var exists = await _context.Users.AnyAsync(u => u.VoterId == user.VoterId);
                if (exists)
                    return BadRequest(new { message = "❌ User with this VoterId already exists!" });

                user.HasVoted = false;
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                return Ok(new { message = "✅ User added successfully!" });
            }
            catch (Exception ex)
            {
                var inner = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { message = inner });
            }
        }

        // ---------------- Reset Users ----------------
        [HttpPost("reset-users")]
        public async Task<IActionResult> ResetUsers()
        {
            var users = await _context.Users.ToListAsync();
            if (!users.Any())
                return NotFound(new { message = "No users found!" });

            foreach (var u in users)
                u.HasVoted = false;

            var candidates = await _context.Candidates.ToListAsync();
            foreach (var c in candidates)
                c.VoteCount = 0;

            await _context.SaveChangesAsync();
            return Ok(new { message = "♻️ All users and candidates have been reset for the next election." });
        }


        // ---------------- Start Election ----------------
        [HttpPost("start-election")]
        public async Task<IActionResult> StartElection([FromForm] DateTime startTime, [FromForm] DateTime endTime)
        {
            try
            {
                // Treat incoming times as local, then convert to UTC for database
                startTime = DateTime.SpecifyKind(startTime, DateTimeKind.Local).ToUniversalTime();
                endTime = DateTime.SpecifyKind(endTime, DateTimeKind.Local).ToUniversalTime();

                // Either fetch existing election or create new one
                var election = await _context.VotingSessions.FirstOrDefaultAsync(s => s.IsActive);
                if (election == null)
                {
                    election = new VotingSession
                    {
                        StartTime = startTime,
                        EndTime = endTime,
                        IsActive = true
                    };
                    _context.VotingSessions.Add(election);
                }
                else
                {
                    election.StartTime = startTime;
                    election.EndTime = endTime;
                    election.IsActive = true;
                    _context.VotingSessions.Update(election);
                }

                // Activate all candidates
                var candidates = await _context.Candidates.ToListAsync();
                foreach (var c in candidates)
                    c.IsActive = true;
                _context.Candidates.UpdateRange(candidates);

                await _context.SaveChangesAsync();

                return Ok(new { message = "✅ Election started and candidates activated!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
        [HttpPost("end-election")]
        public async Task<IActionResult> EndElection()
        {
            try
            {
                Console.WriteLine("⚡ Ending election...");

                // 1️⃣ Find the active voting session
                var activeSession = await _context.VotingSessions.FirstOrDefaultAsync(s => s.IsActive);
                if (activeSession == null)
                {
                    Console.WriteLine("❌ No active session found.");
                    return BadRequest(new { message = "No active election session found." });
                }

                // 2️⃣ End the session
                activeSession.IsActive = false;
                activeSession.EndTime = DateTime.UtcNow;
                _context.VotingSessions.Update(activeSession);

                // 3️⃣ Deactivate all candidates
                var candidates = await _context.Candidates.ToListAsync();
                foreach (var c in candidates)
                    c.IsActive = false;
                _context.Candidates.UpdateRange(candidates);

                // 4️⃣ Save changes
                await _context.SaveChangesAsync();

                Console.WriteLine("✅ Election ended successfully.");
                return Ok(new { message = "✅ Election has been ended successfully!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ Error ending election: " + ex.Message);
                return StatusCode(500, new { message = ex.Message });
            }
        }



        // ---------------- Delete All Candidates ----------------
        [HttpDelete("delete-all-candidates")]
        public async Task<IActionResult> DeleteAllCandidates()
        {
            var candidates = await _context.Candidates.ToListAsync();
            if (!candidates.Any())
                return NotFound(new { message = "No candidates found!" });

            _context.Candidates.RemoveRange(candidates);
            await _context.SaveChangesAsync();

            await _hub.Clients.All.SendAsync("ReceiveSessionUpdate", "🗑️ All candidates deleted!");

            return Ok(new { message = "✅ All candidates have been deleted!" });
        }

        // ---------------- Get Election Status ----------------
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            var session = _context.VotingSessions.FirstOrDefault(s => s.IsActive);
            return Ok(new
            {
                started = session != null,
                startTime = session?.StartTime.ToLocalTime(),
                endTime = session?.EndTime.ToLocalTime()
            });
        }
        [HttpGet("generateReport")]
        public IActionResult GenerateElectionReport()
        {
            var candidates = _context.Candidates.ToList();

            if (!candidates.Any())
                return BadRequest("No candidates found to generate report.");

            int totalVotesAll = candidates.Sum(c => c.VoteCount);

            // Determine winner(s)
            int maxVotes = candidates.Max(c => c.VoteCount);
            var winners = candidates.Where(c => c.VoteCount == maxVotes).ToList();

            using (MemoryStream ms = new MemoryStream())
            {
                PdfWriter writer = new PdfWriter(ms);
                PdfDocument pdf = new PdfDocument(writer);
                Document document = new Document(pdf);

                PdfFont boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
                PdfFont regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

                // Title
                document.Add(new Paragraph("🗳️ Election Report")
                    .SetFont(boldFont)
                    .SetFontSize(22)
                    .SetTextAlignment(TextAlignment.CENTER));

                // Date
                document.Add(new Paragraph($"Date: {DateTime.Now}")
                    .SetFont(regularFont)
                    .SetFontSize(10)
                    .SetTextAlignment(TextAlignment.RIGHT));

                // Candidate-wise vote count
                document.Add(new Paragraph("\nCandidate-wise Vote Count:\n")
                    .SetFont(boldFont)
                    .SetFontSize(14));

                foreach (var candidate in candidates)
                {
                    var table = new Table(2).UseAllAvailableWidth();

                    string imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", candidate.PhotoUrl.TrimStart('/'));
                    if (System.IO.File.Exists(imagePath))
                    {
                        var imageData = ImageDataFactory.Create(imagePath);
                        var img = new iText.Layout.Element.Image(imageData).SetWidth(60).SetHeight(60);
                        table.AddCell(new Cell().Add(img).SetBorder(Border.NO_BORDER));
                    }
                    else
                    {
                        table.AddCell(new Cell().Add(new Paragraph("[No Image]")).SetBorder(Border.NO_BORDER));
                    }

                    double percentage = totalVotesAll > 0 ? ((double)candidate.VoteCount / totalVotesAll) * 100 : 0;
                    var details = new Paragraph($"{candidate.Name}\nVotes: {candidate.VoteCount} ({percentage:F1}%)")
                        .SetFont(boldFont)
                        .SetFontSize(12);

                    table.AddCell(new Cell().Add(details).SetBorder(Border.NO_BORDER));
                    document.Add(table);
                    document.Add(new Paragraph("\n"));
                }

                // Total votes
                document.Add(new Paragraph($"\nTotal Votes: {totalVotesAll}")
                    .SetFont(boldFont)
                    .SetTextAlignment(TextAlignment.CENTER));

                // Winner section
                string winnerText = winners.Count == 1
                    ? $"🏆 Winner: {winners[0].Name} ({winners[0].VoteCount} votes)"
                    : $"🏆 Winners (Tie): {string.Join(", ", winners.Select(w => $"{w.Name} ({w.VoteCount} votes)"))}";

                document.Add(new Paragraph("\n" + winnerText)
                    .SetFont(boldFont)
                    .SetFontSize(16)
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFontColor(ColorConstants.GREEN));

                document.Close();

                string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "reports");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string fileName = $"ElectionReport_{DateTime.Now:yyyyMMddHHmmss}.pdf";
                string filePath = Path.Combine(folderPath, fileName);
                System.IO.File.WriteAllBytes(filePath, ms.ToArray());

                return File(ms.ToArray(), "application/pdf", fileName);
            }
        }
        [HttpGet("/api/user/last-election-pdf")]
        public IActionResult GetLastElectionPdf()
        {
            // Ensure folder path
            string reportsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "reports");

            if (!Directory.Exists(reportsFolder))
                return NotFound("No reports folder found.");

            // Get all PDF files
            var files = Directory.GetFiles(reportsFolder, "*.pdf");
            if (files.Length == 0)
                return NotFound("No election reports found.");

            // Order by creation time descending safely
            var lastFile = files
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.CreationTime)
                .First();

            var fileBytes = System.IO.File.ReadAllBytes(lastFile.FullName);
            var fileName = lastFile.Name;

            return File(fileBytes, "application/pdf", fileName);
        }




    }

}

