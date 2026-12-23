
"use strict";

document.addEventListener("DOMContentLoaded", function () {

    if (typeof signalR === "undefined") {
        console.error("SignalR library not loaded.");
        return;
    }

    const notificationLink = document.querySelector(
        'a[href="/Notifications"]'
    );

    if (!notificationLink) {
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/notificationHub")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveNotification", function (message) {

        // Update unread notification count
        let badge = notificationLink.querySelector(".badge");

        if (badge) {
            let count = parseInt(badge.textContent) || 0;
            badge.textContent = count + 1;
        } else {
            badge = document.createElement("span");
            badge.className = "badge bg-danger";
            badge.textContent = "1";
            notificationLink.appendChild(document.createTextNode(" "));
            notificationLink.appendChild(badge);
        }

        // Show incoming notification
        alert(message);
    });

    connection.start()
        .then(function () {
            console.log("SignalR connected successfully.");
        })
        .catch(function (error) {
            console.error("SignalR connection failed:", error);
        });
});
