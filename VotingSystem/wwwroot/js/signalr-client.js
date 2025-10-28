const connection = new signalR.HubConnectionBuilder()
    .withUrl("/voteHub")
    .configureLogging(signalR.LogLevel.Information)
    .build();

// Update candidates dynamically
async function updateResults() {
    const response = await fetch('/api/voting/results');
    const data = await response.json();

    const container = document.getElementById('candidatesContainer');
    const totalVotesDiv = document.getElementById('totalVotes');
    container.innerHTML = '';

    let totalVotes = 0;
    data.forEach(c => totalVotes += c.voteCount);
    totalVotesDiv.innerHTML = `Total Votes: ${totalVotes}`;

    if (data.length === 0) {
        document.getElementById('sessionMessage').innerHTML = "🕓 No election is currently active. Stay tuned!";
        return;
    }

    document.getElementById('sessionMessage').innerHTML = "";

    data.forEach(c => {
        const card = document.createElement('div');
        card.className = 'col-md-3 mb-3';
        card.innerHTML = `
            <div class="card shadow-lg">
                <img src="${c.photoUrl || 'https://via.placeholder.com/150'}" class="card-img-top" alt="${c.name}">
                <div class="card-body">
                    <h5 class="card-title">${c.name}</h5>
                    <div class="progress mb-2">
                        <div class="progress-bar" role="progressbar" style="width: ${totalVotes ? (c.voteCount / totalVotes * 100) : 0}%" aria-valuenow="${c.voteCount}" aria-valuemin="0" aria-valuemax="${totalVotes}">${c.voteCount} votes</div>
                    </div>
                </div>
            </div>
        `;
        container.appendChild(card);
    });
}

// SignalR Events
connection.on("ReceiveVoteUpdate", () => updateResults());
connection.on("ReceiveSessionUpdate", (message) => {
    document.getElementById('sessionMessage').innerHTML = message;
    updateResults();
});

// Start connection
connection.start().then(() => {
    console.log("SignalR connected");
    updateResults(); // initial load
}).catch(err => console.error(err.toString()));

// Admin Page Events
document.addEventListener('DOMContentLoaded', () => {
    const addForm = document.getElementById('addCandidateForm');
    if (addForm) {
        addForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const name = document.getElementById('candidateName').value;
            const photo = document.getElementById('candidatePhoto').value;

            await fetch('/api/admin/add-candidate', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ name, photoUrl: photo })
            });
            document.getElementById('candidateName').value = '';
            document.getElementById('candidatePhoto').value = '';
            updateResults();
        });

        const startBtn = document.getElementById('startSessionBtn');
        if (startBtn) {
            startBtn.addEventListener('click', async () => {
                await fetch('/api/admin/start-session', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(5) // 5 min session
                });
            });
        }

        const endBtn = document.getElementById('endSessionBtn');
        if (endBtn) {
            endBtn.addEventListener('click', async () => {
                await fetch('/api/admin/end-session', { method: 'POST' });
            });
        }
    }
});
