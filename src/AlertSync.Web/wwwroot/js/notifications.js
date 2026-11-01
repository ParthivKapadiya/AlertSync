(() => {
    if (!window.signalR) {
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .build();

    connection.on("notification", (payload) => {
        const content = document.querySelector(".content");
        if (!content || !payload || !payload.message) {
            return;
        }

        const note = document.createElement("div");
        note.className = "panel";
        note.style.marginBottom = "16px";
        note.textContent = payload.message;
        content.prepend(note);

        const bell = document.querySelector(".topbar-actions .icon-btn");
        if (!bell) {
            return;
        }

        let count = bell.querySelector(".count");
        if (!count) {
            count = document.createElement("span");
            count.className = "count";
            count.textContent = "0";
            bell.appendChild(count);
        }

        count.textContent = String((parseInt(count.textContent, 10) || 0) + 1);
    });

    connection.start().catch(() => { });
})();
