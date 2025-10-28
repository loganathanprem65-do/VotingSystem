using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Drawing;
using VotingSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace VotingSystem.Services
{
    public class PdfService
    {
        public byte[] GenerateElectionResultPdf(List<Candidate> candidates)
        {
            if (candidates == null || candidates.Count == 0)
                throw new ArgumentException("Candidate list cannot be empty.");

            var totalVotes = candidates.Sum(c => c.VoteCount);
            var winner = candidates.OrderByDescending(c => c.VoteCount).FirstOrDefault();

            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(20);
                    page.PageColor(Colors.Black);
                    page.DefaultTextStyle(x => x.FontSize(14).FontColor(Colors.White));

                    // Header
                    page.Header()
                        .Text("🗳️ UPS DICE Election Results")
                        .SemiBold()
                        .FontSize(22)
                        .FontColor(Color.FromHex("#FFD700")) // Gold
                        .AlignCenter();

                    // Content
                    page.Content()
                        .Column(col =>
                        {
                            col.Spacing(15);

                            foreach (var candidate in candidates)
                            {
                                col.Item().Column(inner =>
                                {
                                    inner.Spacing(5);

                                    inner.Item().Row(row =>
                                    {
                                        // Candidate Image (ensure local path)
                                        row.ConstantItem(80)
                                           .Image(candidate.PhotoUrl, ImageScaling.FitArea);

                                        // Candidate Name and Votes
                                        row.RelativeItem().Column(info =>
                                        {
                                            info.Item()
                                                .Text(candidate.Name)
                                                .SemiBold()
                                                .FontSize(16)
                                                .FontColor(candidate.CandidateId == winner?.CandidateId
                                                    ? Color.FromHex("#FFD700") // Gold for winner
                                                    : Colors.White);

                                            info.Item()
                                                .Text($"Votes: {candidate.VoteCount}")
                                                .FontSize(14)
                                                .FontColor(Color.FromHex("#00FFFF")); // Cyan
                                        });

                                        // Winner Badge
                                        if (candidate.CandidateId == winner?.CandidateId)
                                        {
                                            row.ConstantItem(100)
                                                .Text("🏆 WINNER")
                                                .FontColor(Color.FromHex("#FFD700")) // Gold
                                                .Bold()
                                                .FontSize(14);
                                        }
                                    });

                                    // Horizontal gray line
                                    inner.Item()
                                         .Box()
                                         .Height(1)
                                         .Background(Color.FromHex("#808080")); // Gray line
                                });
                            }

                            // Total votes at the end
                            col.Item()
                               .Text($"Total Votes: {totalVotes}")
                               .FontSize(16)
                               .Bold()
                               .FontColor(Color.FromHex("#00FFFF")); // Cyan
                        });

                    // Footer
                    page.Footer()
                        .AlignCenter()
                        .Text($"Generated on {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC")
                        .FontSize(10)
                        .FontColor(Color.FromHex("#808080")); // Gray
                });
            }).GeneratePdf();

            return pdfBytes;
        }
    }
}
