"use strict";

// Bu değişkenler Chat.cshtml içinde global scope'ta tanımlanmıştı ve ORADA TANIMLANMALIDIR.
// const currentSignalRUserId = "...";
// const currentUserFullName = "..."; 
// const currentUserRole = "...";

let selectedContactUserId = null;
let selectedContactUserName = null;
let activeChatConnection = null;

const userListElement = document.getElementById("userList");
const messagesAreaElement = document.getElementById("messagesArea");
const messageInputElement = document.getElementById("messageInput");
const sendButtonElement = document.getElementById("sendButton");
const chatHeaderUserNameElement = document.getElementById("chatWithUserName");
const chatHeaderUserStatusElement = document.getElementById("chatWithUserStatus");
const typingIndicatorElement = document.getElementById("typingIndicator");
const noChatSelectedElement = document.getElementById("noChatSelected");

document.addEventListener("DOMContentLoaded", function () {
    if (typeof signalR === 'undefined') {
        console.error("SignalR client library not found. Make sure signalr.min.js is loaded before chat.js.");
        if (noChatSelectedElement) noChatSelectedElement.innerHTML = '<p class="text-center text-danger p-4">Sohbet modülü yüklenemedi. Lütfen yönetici ile iletişime geçin.</p>';
        return;
    }
    if (typeof currentSignalRUserId === 'undefined' || currentSignalRUserId === null || currentSignalRUserId.trim() === "" ||
        typeof currentUserRole === 'undefined' || currentUserRole === null || currentUserRole.trim() === "" || currentUserRole === "Unknown") {
        console.error("User context (currentSignalRUserId or currentUserRole) not defined or invalid. Ensure these are correctly set in the CSHTML file before chat.js is loaded, and the user is authenticated.", { id: currentSignalRUserId, role: currentUserRole });
        if (noChatSelectedElement) noChatSelectedElement.innerHTML = '<p class="text-center text-danger p-4">Kullanıcı bilgileri yüklenemedi veya geçersiz. Sohbet başlatılamıyor.</p>';
        if (userListElement) userListElement.innerHTML = '';
        return;
    }

    setupSignalRConnection();
    loadContacts();

    if (sendButtonElement && messageInputElement) {
        const sendMessageForm = document.getElementById("sendMessageForm");
        if (sendMessageForm) {
            sendMessageForm.addEventListener("submit", function (event) {
                event.preventDefault();
                sendMessage();
            });
        }

        let typingTimer;
        const doneTypingInterval = 1500;

        messageInputElement.addEventListener('input', () => {
            if (selectedContactUserId && activeChatConnection && activeChatConnection.state === signalR.HubConnectionState.Connected) {
                activeChatConnection.invoke("UserTyping", selectedContactUserId, true).catch(err => console.error("UserTyping(true) error: ", err.toString()));
                clearTimeout(typingTimer);
                typingTimer = setTimeout(() => {
                    if (activeChatConnection && activeChatConnection.state === signalR.HubConnectionState.Connected) {
                        activeChatConnection.invoke("UserTyping", selectedContactUserId, false).catch(err => console.error("UserTyping(false) error: ", err.toString()));
                    }
                }, doneTypingInterval);
            }
        });
    }
});

function setupSignalRConnection() {
    activeChatConnection = new signalR.HubConnectionBuilder()
        .withUrl("/chathub")
        .withAutomaticReconnect([0, 2000, 5000, 10000, 15000, 30000])
        .configureLogging(signalR.LogLevel.Information)
        .build();

    activeChatConnection.on("ReceiveMessage", function (message) {
        console.log("Message received from Hub: ", message);
        if ((message.senderId === selectedContactUserId && message.receiverId === currentSignalRUserId) ||
            (message.receiverId === selectedContactUserId && message.senderId === currentSignalRUserId)) {
            appendMessageToUI(message.senderName, message.content, message.timestamp, message.senderId === currentSignalRUserId, message.senderProfilePictureUrl);
        } else {
            incrementUnreadCount(message.senderId);
        }
        updateContactLastMessage(message.senderId === currentSignalRUserId ? message.receiverId : message.senderId, message.content, message.senderId !== currentSignalRUserId && message.senderId !== selectedContactUserId);
    });

    activeChatConnection.on("ReceiveMessageHistory", function (messages) {
        console.log("Message history received: ", messages);
        if (messagesAreaElement) messagesAreaElement.innerHTML = "";
        if (messages && messages.length > 0) {
            if (noChatSelectedElement) noChatSelectedElement.classList.add('d-none');
            messages.forEach(msg => {
                appendMessageToUI(msg.senderName, msg.content, msg.timestamp, msg.isSentByCurrentUser, msg.senderProfilePictureUrl);
            });
        } else {
            if (noChatSelectedElement) {
                noChatSelectedElement.innerHTML = '<p class="text-center text-muted p-4">Bu kişiyle henüz mesajınız bulunmuyor.</p>';
                noChatSelectedElement.classList.remove('d-none');
            }
        }
    });

    activeChatConnection.on("UserOnline", function (userId) {
        console.log("User online from Hub: ", userId);
        updateUserStatusInList(userId, "Online", "text-success");
    });

    activeChatConnection.on("UserOffline", function (userId) {
        console.log("User offline from Hub: ", userId);
        updateUserStatusInList(userId, "Offline", "text-danger");
    });

    activeChatConnection.on("SetTyping", function (typingUserId, isTyping) {
        if (typingIndicatorElement && typingUserId === selectedContactUserId) {
            typingIndicatorElement.textContent = isTyping ? `${selectedContactUserName || 'Kişi'} yazıyor...` : "";
        }
    });

    activeChatConnection.start()
        .then(function () {
            console.log("SignalR Connected to ChatHub.");
        })
        .catch(function (err) {
            console.error("SignalR Connection Error: ", err.toString());
            if (noChatSelectedElement) noChatSelectedElement.innerHTML = '<p class="text-center text-danger p-4">Sohbet sunucusuna bağlanılamadı. Lütfen sayfayı yenileyin.</p>';
        });
}

function sendMessage() {
    if (!messageInputElement || !selectedContactUserId || !activeChatConnection || activeChatConnection.state !== signalR.HubConnectionState.Connected) {
        console.warn("Cannot send message. Conditions not met:", { input: messageInputElement?.id, contact: selectedContactUserId, connectionState: activeChatConnection?.state });
        return;
    }
    const message = messageInputElement.value.trim();
    if (message) {
        activeChatConnection.invoke("SendMessage", selectedContactUserId, message)
            .then(() => {
                messageInputElement.value = "";
                if (activeChatConnection && activeChatConnection.state === signalR.HubConnectionState.Connected) {
                    activeChatConnection.invoke("UserTyping", selectedContactUserId, false).catch(err => console.error("UserTyping(false) after send error: ", err.toString()));
                }
                if (typingIndicatorElement) typingIndicatorElement.textContent = "";
            })
            .catch(err => console.error("SendMessage Error: ", err.toString()));
    }
}

function appendMessageToUI(senderName, message, timestampString, isSentByCurrentUser, profilePicUrl) {
    if (!messagesAreaElement) return;
    if (noChatSelectedElement) noChatSelectedElement.classList.add('d-none');

    console.log("Raw timestamp string received by appendMessageToUI:", timestampString);
    const dateObject = new Date(timestampString);
    console.log("JavaScript Date object in appendMessageToUI:", dateObject.toString());
    const formattedTimestamp = formatMessageTimestamp(dateObject);
    console.log("Formatted time in appendMessageToUI:", formattedTimestamp);

    const messageWrapper = document.createElement("div");
    messageWrapper.classList.add("d-flex", "mb-3");
    messageWrapper.classList.add(isSentByCurrentUser ? "justify-content-end" : "justify-content-start");

    const messageBubble = document.createElement("div");
    messageBubble.classList.add("message-bubble", "p-2", "rounded", "shadow-sm");
    messageBubble.style.maxWidth = "70%";
    messageBubble.style.backgroundColor = isSentByCurrentUser ? "#0d6efd" : "#e9ecef";
    messageBubble.style.color = isSentByCurrentUser ? "white" : "#212529";
    if (isSentByCurrentUser) messageBubble.classList.add("message-sent"); else messageBubble.classList.add("message-received");

    const img = document.createElement("img");
    img.src = profilePicUrl || "/images/default_avatar.png";
    img.alt = senderName;
    img.classList.add("rounded-circle");
    img.style.width = "30px";
    img.style.height = "30px";
    img.style.objectFit = "cover";
    img.style.alignSelf = "flex-end";

    const textContentDiv = document.createElement("div");
    textContentDiv.classList.add("d-flex", "flex-column");

    const strongName = document.createElement("strong");
    strongName.classList.add("small", "mb-1");
    strongName.textContent = isSentByCurrentUser ? "Siz" : (senderName || "Bilinmeyen");
    strongName.style.color = isSentByCurrentUser ? "rgba(255,255,255,0.85)" : "#495057";

    const pMessage = document.createElement("p");
    pMessage.classList.add("mb-0");
    pMessage.style.wordBreak = "break-word";
    pMessage.textContent = message;

    textContentDiv.appendChild(strongName);
    textContentDiv.appendChild(pMessage);

    if (isSentByCurrentUser) {
        messageBubble.appendChild(textContentDiv);
        messageWrapper.appendChild(messageBubble);
        messageWrapper.appendChild(img);
        img.classList.add("ms-2");
    } else {
        messageWrapper.appendChild(img);
        messageBubble.appendChild(textContentDiv);
        messageWrapper.appendChild(messageBubble);
        img.classList.add("me-2");
    }

    const timeMeta = document.createElement("small");
    timeMeta.classList.add("message-meta", "d-block", (isSentByCurrentUser ? "text-end" : "text-start"), "mt-1");
    timeMeta.style.fontSize = "0.7em";
    timeMeta.style.color = "#adb5bd";
    timeMeta.textContent = formattedTimestamp;

    const outerWrapper = document.createElement("div");
    outerWrapper.classList.add("w-100");
    outerWrapper.appendChild(messageWrapper);
    outerWrapper.appendChild(timeMeta);

    messagesAreaElement.appendChild(outerWrapper);
    messagesAreaElement.scrollTop = messagesAreaElement.scrollHeight;
}

function formatMessageTimestamp(date) {
    if (!(date instanceof Date) || isNaN(date.valueOf())) {
        console.warn("formatMessageTimestamp received invalid date:", date);
        return "invalid date";
    }
    const today = new Date();
    const yesterday = new Date(today);
    yesterday.setDate(yesterday.getDate() - 1);

    if (date.toDateString() === today.toDateString()) {
        return date.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
    } else if (date.toDateString() === yesterday.toDateString()) {
        return "Dün, " + date.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
    } else {
        return date.toLocaleDateString('tr-TR', { day: '2-digit', month: 'short', year: '2-digit' }) + ", " + date.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
    }
}

function selectContact(contactElement, userId, userName) {
    if (selectedContactUserId === userId && messageInputElement && !messageInputElement.disabled) return;

    selectedContactUserId = userId;
    selectedContactUserName = userName;

    if (chatHeaderUserNameElement) chatHeaderUserNameElement.textContent = userName || "Sohbet";
    if (messageInputElement) { messageInputElement.disabled = false; messageInputElement.value = ""; messageInputElement.focus(); }
    if (sendButtonElement) sendButtonElement.disabled = false;
    if (noChatSelectedElement) noChatSelectedElement.classList.add('d-none');
    if (messagesAreaElement) messagesAreaElement.innerHTML = '<div class="text-center p-5"><div class="spinner-border text-primary" role="status"><span class="visually-hidden">Yükleniyor...</span></div><p class="mt-2 text-muted">Mesajlar yükleniyor...</p></div>';
    if (typingIndicatorElement) typingIndicatorElement.textContent = "";

    document.querySelectorAll("#userList .list-group-item").forEach(item => {
        item.classList.remove("active", "bg-primary", "text-white");
        item.querySelectorAll('.text-white-50').forEach(el => el.classList.remove('text-white-50'));
        item.querySelectorAll('.text-muted:not(.text-white-50)').forEach(el => el.classList.add('text-muted'));
    });

    if (contactElement) {
        contactElement.classList.add("active", "bg-primary", "text-white");
        contactElement.querySelectorAll('.text-muted').forEach(el => {
            el.classList.remove('text-muted');
            el.classList.add('text-white-50');
        });
    }

    resetUnreadCount(userId);
    updateUserStatusInList(userId, "...", "text-muted");

    if (activeChatConnection && activeChatConnection.state === signalR.HubConnectionState.Connected) {
        activeChatConnection.invoke("LoadMessageHistory", selectedContactUserId)
            .catch(err => {
                console.error("LoadMessageHistory Error: ", err.toString());
                if (messagesAreaElement) messagesAreaElement.innerHTML = '<p class="text-center text-danger p-4">Mesaj geçmişi yüklenirken bir hata oluştu.</p>';
            });
    } else {
        console.warn("Cannot load history: SignalR not connected.");
        if (messagesAreaElement) messagesAreaElement.innerHTML = '<p class="text-center text-danger p-4">Bağlantı hatası. Mesajlar yüklenemedi.</p>';
    }
}

async function loadContacts() {
    if (!userListElement) return;
    userListElement.innerHTML = '<div class="list-group-item text-center text-muted p-3"><div class="spinner-border spinner-border-sm" role="status"><span class="visually-hidden">Yükleniyor...</span></div> Kişiler yükleniyor...</div>';

    const contactsApiUrl = "/api/ChatContacts/allrelevant"; // Bu endpoint'i kullandığımızdan eminiz.
    try {
        const response = await fetch(contactsApiUrl);
        if (!response.ok) {
            // API'den hata mesajını almaya çalışalım (eğer JSON formatında bir hata mesajı dönüyorsa)
            let errorDetail = `Sunucu ${response.status} koduyla yanıt verdi.`;
            try {
                const errorJson = await response.json();
                if (errorJson && errorJson.message) {
                    errorDetail = errorJson.message;
                } else if (response.statusText) {
                    errorDetail = response.statusText;
                }
            } catch (e) { /* JSON parse hatası olabilir, ilk mesaj kalsın */ }
            throw new Error(`API Hatası: ${errorDetail}. URL: ${contactsApiUrl}`);
        }
        const contacts = await response.json();
        console.log("Contacts loaded from API: ", contacts);
        populateUserList(contacts);
    } catch (error) {
        console.error("Kişi listesi yüklenemedi: ", error);
        if (userListElement) userListElement.innerHTML = `<div class="list-group-item text-center text-danger p-3">Kişi listesi yüklenemedi. ${error.message}</div>`;
    }
}

function populateUserList(contacts) {
    if (!userListElement) return;
    userListElement.innerHTML = "";

    const filteredContacts = contacts.filter(contact => contact.userId !== currentSignalRUserId);

    if (filteredContacts && filteredContacts.length > 0) {
        filteredContacts.forEach(contact => {
            const listItem = document.createElement("a");
            listItem.href = "#";
            listItem.classList.add("list-group-item", "list-group-item-action", "p-2", "d-flex", "align-items-center");
            listItem.dataset.userid = contact.userId;

            const img = document.createElement("img");
            img.src = contact.profilePictureUrl || "/images/default_avatar.png";
            img.alt = contact.fullName;
            img.classList.add("rounded-circle", "me-2");
            img.style.width = "35px";
            img.style.height = "35px";
            img.style.objectFit = "cover";

            const textContentDiv = document.createElement("div");
            textContentDiv.classList.add("flex-grow-1", "overflow-hidden", "me-2");

            const nameH6 = document.createElement("h6");
            nameH6.classList.add("mb-0", "text-truncate");
            nameH6.style.fontSize = "0.85rem";
            nameH6.textContent = contact.fullName || "İsimsiz Kullanıcı";
            if (contact.role === "Ogretmen") {
                nameH6.innerHTML += ' <span class="badge bg-info-subtle text-info-emphasis rounded-pill fw-normal" style="font-size:0.6em;">Eğitmen</span>';
            } else if (contact.role === "Ogrenci") {
                nameH6.innerHTML += ' <span class="badge bg-success-subtle text-success-emphasis rounded-pill fw-normal" style="font-size:0.6em;">Öğrenci</span>';
            }

            const lastMessageSmall = document.createElement("small");
            lastMessageSmall.id = `lastMessage-${contact.userId}`;
            lastMessageSmall.classList.add("text-muted", "d-block", "text-truncate");
            lastMessageSmall.style.fontSize = "0.75em";
            lastMessageSmall.textContent = "";

            textContentDiv.appendChild(nameH6);
            textContentDiv.appendChild(lastMessageSmall);

            const statusBadgeWrapper = document.createElement("div");
            statusBadgeWrapper.classList.add("ms-auto", "d-flex", "flex-column", "align-items-end", "text-nowrap");

            const statusSmall = document.createElement("small");
            statusSmall.id = `userStatus-${contact.userId}`;
            statusSmall.classList.add("text-muted");
            statusSmall.style.fontSize = "0.65em";
            statusSmall.textContent = "";

            const unreadBadge = document.createElement("span");
            unreadBadge.classList.add("badge", "bg-danger", "rounded-pill", "mt-1", "d-none");
            unreadBadge.id = `unreadCount-${contact.userId}`;
            unreadBadge.style.fontSize = "0.6em";
            unreadBadge.textContent = "0";

            statusBadgeWrapper.appendChild(statusSmall);
            statusBadgeWrapper.appendChild(unreadBadge);

            listItem.appendChild(img);
            listItem.appendChild(textContentDiv);
            listItem.appendChild(statusBadgeWrapper);

            listItem.addEventListener("click", function (e) {
                e.preventDefault();
                selectContact(listItem, contact.userId, contact.fullName);
            });
            userListElement.appendChild(listItem);
        });
    } else {
        userListElement.innerHTML = '<p class="p-3 text-muted text-center">Görüşülecek kişi bulunamadı.</p>';
    }
}

function updateUserStatusInList(userId, statusText, statusClass) {
    const statusElement = document.getElementById(`userStatus-${userId}`);
    if (statusElement) {
        statusElement.textContent = statusText;
        statusElement.className = "";
        statusElement.classList.add(statusClass, "small");
        statusElement.style.fontSize = "0.65em";
    }
    if (userId === selectedContactUserId && chatHeaderUserStatusElement) {
        chatHeaderUserStatusElement.textContent = statusText;
        chatHeaderUserStatusElement.className = "";
        chatHeaderUserStatusElement.classList.add(statusClass, "small", "ms-2");
        chatHeaderUserStatusElement.style.fontSize = "0.8em";
    }
}

function updateContactLastMessage(contactId, message, isNewUnread = false) {
    const lastMessageElement = document.getElementById(`lastMessage-${contactId}`);
    if (lastMessageElement) {
        const shortMessage = message.length > 20 ? message.substring(0, 17) + "..." : message;
        lastMessageElement.textContent = shortMessage;
        lastMessageElement.title = message;

        const contactListItem = lastMessageElement.closest('.list-group-item');
        if (contactListItem) {
            if (isNewUnread && contactId !== selectedContactUserId && !contactListItem.classList.contains("active")) {
                contactListItem.classList.add("fw-bold", "list-group-item-info");
            } else if (contactId === selectedContactUserId || contactListItem.classList.contains("active")) {
                contactListItem.classList.remove("fw-bold", "list-group-item-info", "list-group-item-warning");
            }
        }
    }
}

function incrementUnreadCount(contactId) {
    if (contactId === selectedContactUserId) return;

    const unreadBadge = document.getElementById(`unreadCount-${contactId}`);
    if (unreadBadge) {
        let count = parseInt(unreadBadge.textContent || "0");
        count++;
        unreadBadge.textContent = count;
        if (count > 0) {
            unreadBadge.classList.remove("d-none");
        }
    }
    const contactListItem = document.querySelector(`#userList .list-group-item[data-userid="${contactId}"]`);
    if (contactListItem && !contactListItem.classList.contains("active")) {
        contactListItem.classList.add("fw-bold", "list-group-item-info");
    }
}

function resetUnreadCount(contactId) {
    const unreadBadge = document.getElementById(`unreadCount-${contactId}`);
    if (unreadBadge) {
        unreadBadge.textContent = "0";
        unreadBadge.classList.add("d-none");
    }
    const contactListItem = document.querySelector(`#userList .list-group-item[data-userid="${contactId}"]`);
    if (contactListItem) {
        contactListItem.classList.remove("fw-bold", "list-group-item-info", "list-group-item-warning");
    }
}