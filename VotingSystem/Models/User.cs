using System;
using System.Collections.Generic;

namespace VotingSystem.Models
{
    public class User
    {
        public int UserId { get; set; }
        public string VoterId { get; set; }
        public DateTime DateOfBirth { get; set; }
        public bool HasVoted { get; set; } = false;
    }
}
