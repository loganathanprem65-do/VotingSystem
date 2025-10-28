using Microsoft.AspNetCore.SignalR;

namespace VotingSystem.Hubs
{
    public class VoteHub : Hub
    {
        // Called when vote count updates to broadcast to all clients
        public async Task SendVoteUpdate()
        {
            await Clients.All.SendAsync("ReceiveVoteUpdate");
        }

        // Optional: called when a session starts or ends
        public async Task SendSessionUpdate(string message)
        {
            await Clients.All.SendAsync("ReceiveSessionUpdate", message);
        }
    }
}
