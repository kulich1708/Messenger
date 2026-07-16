const PAGE_SIZE = 30;

const state = {
  token: localStorage.getItem("token"),
  userId: Number(localStorage.getItem("userId") || 0),
  login: localStorage.getItem("login") || "",
  chats: [],
  currentChatId: null,
  oldestMessageId: null,
  hasMoreOlder: false,
  hub: null,
  searchMode: false,
};

const $ = (id) => document.getElementById(id);

async function api(path, options = {}) {
  const headers = { "Content-Type": "application/json", ...(options.headers || {}) };
  if (state.token) headers.Authorization = `Bearer ${state.token}`;

  const res = await fetch(path, { ...options, headers });
  if (res.status === 204) return null;

  const text = await res.text();
  const data = text ? JSON.parse(text) : null;
  if (!res.ok) throw new Error(data?.error || `HTTP ${res.status}`);
  return data;
}

function showAuth(error = "") {
  $("auth").classList.remove("hidden");
  $("app").classList.add("hidden");
  $("authError").textContent = error;
}

function showApp() {
  $("auth").classList.add("hidden");
  $("app").classList.remove("hidden");
  $("meLabel").textContent = state.login;
}

function saveSession(auth) {
  state.token = auth.token;
  state.userId = auth.userId;
  state.login = auth.login;
  localStorage.setItem("token", auth.token);
  localStorage.setItem("userId", String(auth.userId));
  localStorage.setItem("login", auth.login);
}

function clearSession() {
  state.token = null;
  state.userId = 0;
  state.login = "";
  state.chats = [];
  state.currentChatId = null;
  state.oldestMessageId = null;
  state.hasMoreOlder = false;
  state.searchMode = false;
  state.hub = null;
  localStorage.clear();

  $("chatList").innerHTML = "";
  $("messages").innerHTML = "";
  $("chatTitle").textContent = "";
  $("chatMeta").textContent = "";
  $("searchQuery").value = "";
  $("messageText").value = "";
  $("chatView").classList.add("hidden");
  $("profileView").classList.add("hidden");
  $("emptyChat").classList.remove("hidden");
  $("groupTools").classList.add("hidden");
  updateOlderButton();
  toggleComposer(null);
}

async function registerOrLogin(kind) {
  try {
    const auth = await api(`/api/auth/${kind}`, {
      method: "POST",
      body: JSON.stringify({
        login: $("login").value.trim(),
        password: $("password").value,
      }),
    });
    saveSession(auth);
    showApp();
    await startHub();
    await loadChats();
  } catch (e) {
    showAuth(e.message);
  }
}

async function startHub() {
  if (state.hub) {
    await state.hub.stop();
    state.hub = null;
  }

  state.hub = new signalR.HubConnectionBuilder()
    .withUrl(`/hubs/chat?access_token=${encodeURIComponent(state.token)}`)
    .withAutomaticReconnect()
    .build();

  state.hub.on("messageReceived", async (msg) => {
    if (msg.chatId === state.currentChatId && !state.searchMode) {
      appendMessage(msg, false);
      scrollToBottom();
    }
    try {
      await state.hub.invoke("AckDelivered", msg.id);
      await state.hub.invoke("AckRead", [msg.id]);
    } catch (_) {}
    await loadChats();
  });

  state.hub.onreconnecting(() => setHubStatus("переподключение…"));
  state.hub.onreconnected(async () => {
    setHubStatus("онлайн");
    if (state.currentChatId) await state.hub.invoke("JoinChat", state.currentChatId);
  });
  state.hub.onclose(() => setHubStatus("оффлайн"));

  await state.hub.start();
  setHubStatus("онлайн");
  if (state.currentChatId) {
    try {
      await state.hub.invoke("JoinChat", state.currentChatId);
    } catch (_) {
      state.currentChatId = null;
    }
  }
}

function setHubStatus(text) {
  $("hubStatus").textContent = text;
}

function isGroup(chat) {
  return chat.type === "Group" || chat.type === 1;
}

function displayLogin(value, fallbackId) {
  return value || `user-${fallbackId}`;
}

function chatTitle(chat) {
  if (isGroup(chat)) return chat.name || `Группа #${chat.id}`;
  const other = chat.participants.find((p) => p.userId !== state.userId);
  return other ? displayLogin(other.login, other.userId) : `Чат #${chat.id}`;
}

function chatSubtitle(chat) {
  if (isGroup(chat)) {
    const names = chat.participants.map((p) => displayLogin(p.login, p.userId)).join(", ");
    return `группа · ${names}`;
  }
  return "личный чат";
}

function isCurrentUserOwner(chat) {
  const me = chat?.participants.find((p) => p.userId === state.userId);
  return me?.role === "Owner" || me?.role === 2;
}

async function loadChats() {
  state.chats = await api("/api/chats");
  renderChatList();
}

function renderChatList() {
  const list = $("chatList");
  list.innerHTML = "";

  if (!state.chats.length) {
    list.innerHTML = `<li class="chat-item"><div class="sub">Пока нет чатов</div></li>`;
    return;
  }

  for (const chat of state.chats) {
    const li = document.createElement("li");
    li.className = `chat-item${chat.id === state.currentChatId ? " active" : ""}`;
    li.innerHTML = `
      <strong>${escapeHtml(chatTitle(chat))}</strong>
      <div class="sub">${escapeHtml(chatSubtitle(chat))}</div>`;
    li.onclick = () => openChat(chat.id);
    list.appendChild(li);
  }
}

async function openChat(chatId) {
  hideProfile();

  if (state.currentChatId && state.hub) {
    try { await state.hub.invoke("LeaveChat", state.currentChatId); } catch (_) {}
  }

  state.currentChatId = chatId;
  state.searchMode = false;
  state.oldestMessageId = null;
  state.hasMoreOlder = false;
  $("searchQuery").value = "";
  updateOlderButton();

  $("emptyChat").classList.add("hidden");
  $("chatView").classList.remove("hidden");
  $("messages").innerHTML = "";

  const chat = state.chats.find((c) => c.id === chatId);
  $("chatTitle").textContent = chat ? chatTitle(chat) : `Чат #${chatId}`;
  $("chatMeta").textContent = chat
    ? chat.participants
        .map((p) => `${displayLogin(p.login, p.userId)} (${p.role})`)
        .join(" · ")
    : "";

  const showOwnerTools = !!(chat && isGroup(chat) && isCurrentUserOwner(chat));
  $("groupTools").classList.toggle("hidden", !showOwnerTools);

  renderChatList();

  if (state.hub?.state === signalR.HubConnectionState.Connected) {
    await state.hub.invoke("JoinChat", chatId);
  }

  const messages = await api(`/api/chats/${chatId}/messages?limit=${PAGE_SIZE}`);
  for (const m of messages) appendMessage(m, false);
  if (messages.length) state.oldestMessageId = messages[0].id;
  state.hasMoreOlder = messages.length >= PAGE_SIZE;
  updateOlderButton();
  scrollToBottom();
}

function updateOlderButton() {
  const show = !state.searchMode && state.hasMoreOlder && !!state.oldestMessageId;
  $("btnOlder").classList.toggle("hidden", !show);
}

function appendMessage(m, prepend) {
  const el = document.createElement("div");
  el.className = `msg${m.userId === state.userId ? " mine" : ""}`;
  el.dataset.id = m.id;
  const author = displayLogin(m.login, m.userId);
  el.innerHTML = `
    <div class="meta">${escapeHtml(author)} · ${new Date(m.createdAt).toLocaleString()}</div>
    <div>${escapeHtml(m.text)}</div>`;
  const box = $("messages");
  if (prepend) box.prepend(el);
  else box.appendChild(el);
}

async function loadOlder() {
  if (!state.currentChatId || !state.oldestMessageId || state.searchMode || !state.hasMoreOlder) return;
  const messages = await api(
    `/api/chats/${state.currentChatId}/messages?beforeMessageId=${state.oldestMessageId}&limit=${PAGE_SIZE}`
  );

  if (!messages.length) {
    state.hasMoreOlder = false;
    updateOlderButton();
    return;
  }

  const box = $("messages");
  const prevHeight = box.scrollHeight;
  for (let i = messages.length - 1; i >= 0; i--) appendMessage(messages[i], true);
  state.oldestMessageId = messages[0].id;
  state.hasMoreOlder = messages.length >= PAGE_SIZE;
  updateOlderButton();
  box.scrollTop = box.scrollHeight - prevHeight;
}

async function sendMessage(e) {
  e.preventDefault();
  const text = $("messageText").value.trim();
  if (!text || !state.currentChatId) return;

  const msg = await api(`/api/chats/${state.currentChatId}/messages`, {
    method: "POST",
    body: JSON.stringify({ text, clientMessageId: crypto.randomUUID() }),
  });

  if (!state.searchMode && !document.querySelector(`#messages .msg[data-id="${msg.id}"]`)) {
    appendMessage(msg, false);
    scrollToBottom();
  }
  $("messageText").value = "";
  await loadChats();
}

async function search() {
  const q = $("searchQuery").value.trim();
  if (!q || !state.currentChatId) return;
  state.searchMode = true;
  updateOlderButton();
  const messages = await api(
    `/api/chats/${state.currentChatId}/messages/search?q=${encodeURIComponent(q)}&limit=${PAGE_SIZE}`
  );
  $("messages").innerHTML = "";
  for (const m of messages.slice().reverse()) appendMessage(m, false);
}

async function clearSearch() {
  if (!state.currentChatId) return;
  await openChat(state.currentChatId);
}

function toggleComposer(kind) {
  $("newPersonalBox").classList.toggle("hidden", kind !== "personal");
  $("newGroupBox").classList.toggle("hidden", kind !== "group");
}

async function createPersonal() {
  const userId = Number($("personalUserId").value);
  if (!userId) return alert("Укажи userId собеседника");
  const chat = await api("/api/chats/personal", {
    method: "POST",
    body: JSON.stringify({ userId }),
  });
  $("personalUserId").value = "";
  toggleComposer(null);
  await loadChats();
  await openChat(chat.id);
}

async function createGroup() {
  const name = $("groupName").value.trim();
  if (!name) return alert("Укажи название группы");
  const chat = await api("/api/chats/group", {
    method: "POST",
    body: JSON.stringify({ name }),
  });
  $("groupName").value = "";
  toggleComposer(null);
  await loadChats();
  await openChat(chat.id);
}

async function addParticipant() {
  const userId = Number($("participantUserId").value);
  const role = $("participantRole").value;
  if (!userId || !state.currentChatId) return;
  await api(`/api/chats/${state.currentChatId}/participants`, {
    method: "POST",
    body: JSON.stringify({ userId, role }),
  });
  $("participantUserId").value = "";
  await loadChats();
  await openChat(state.currentChatId);
}

async function removeParticipant() {
  const userId = Number($("participantUserId").value);
  if (!userId || !state.currentChatId) return;
  await api(`/api/chats/${state.currentChatId}/participants/${userId}`, { method: "DELETE" });
  $("participantUserId").value = "";
  await loadChats();
  await openChat(state.currentChatId);
}

function hideProfile() {
  $("profileView").classList.add("hidden");
}

async function openProfile() {
  if (state.currentChatId && state.hub) {
    try { await state.hub.invoke("LeaveChat", state.currentChatId); } catch (_) {}
  }
  state.currentChatId = null;
  renderChatList();

  $("emptyChat").classList.add("hidden");
  $("chatView").classList.add("hidden");
  $("profileView").classList.remove("hidden");

  const profile = await api("/api/profile");
  $("profileMeta").textContent = `id ${profile.userId} · создан ${new Date(profile.createdAt).toLocaleString()}`;
  $("profileLogin").value = profile.login;
  $("loginMsg").textContent = "";
  $("loginMsg").className = "form-msg";
  $("passwordMsg").textContent = "";
  $("passwordMsg").className = "form-msg";
  $("currentPassword").value = "";
  $("newPassword").value = "";
  $("newPasswordConfirm").value = "";
}

function closeProfile() {
  $("profileView").classList.add("hidden");
  $("emptyChat").classList.remove("hidden");
  $("chatView").classList.add("hidden");
}

async function saveLogin() {
  const login = $("profileLogin").value.trim();
  const msg = $("loginMsg");
  msg.className = "form-msg";
  try {
    const auth = await api("/api/profile/login", {
      method: "PUT",
      body: JSON.stringify({ login }),
    });
    saveSession(auth);
    showApp();
    await startHub();
    await loadChats();
    msg.textContent = "Логин обновлён";
    msg.classList.add("ok");
    $("profileMeta").textContent = `id ${auth.userId}`;
  } catch (e) {
    msg.textContent = e.message;
    msg.classList.add("err");
  }
}

async function savePassword() {
  const currentPassword = $("currentPassword").value;
  const newPassword = $("newPassword").value;
  const confirm = $("newPasswordConfirm").value;
  const msg = $("passwordMsg");
  msg.className = "form-msg";

  if (newPassword !== confirm) {
    msg.textContent = "Новые пароли не совпадают";
    msg.classList.add("err");
    return;
  }

  try {
    await api("/api/profile/password", {
      method: "PUT",
      body: JSON.stringify({ currentPassword, newPassword }),
    });
    $("currentPassword").value = "";
    $("newPassword").value = "";
    $("newPasswordConfirm").value = "";
    msg.textContent = "Пароль обновлён";
    msg.classList.add("ok");
  } catch (e) {
    msg.textContent = e.message;
    msg.classList.add("err");
  }
}

function scrollToBottom() {
  const box = $("messages");
  box.scrollTop = box.scrollHeight;
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

$("btnRegister").onclick = () => registerOrLogin("register");
$("btnLogin").onclick = () => registerOrLogin("login");
$("btnLogout").onclick = async () => {
  const hub = state.hub;
  clearSession();
  if (hub) {
    try { await hub.stop(); } catch (_) {}
  }
  showAuth();
};
$("btnProfile").onclick = () => openProfile().catch((e) => alert(e.message));
$("btnCloseProfile").onclick = () => closeProfile();
$("btnSaveLogin").onclick = () => saveLogin();
$("btnSavePassword").onclick = () => savePassword();
$("btnNewPersonal").onclick = () => toggleComposer("personal");
$("btnNewGroup").onclick = () => toggleComposer("group");
$("btnCancelPersonal").onclick = () => toggleComposer(null);
$("btnCancelGroup").onclick = () => toggleComposer(null);
$("btnCreatePersonal").onclick = () => createPersonal().catch((e) => alert(e.message));
$("btnCreateGroup").onclick = () => createGroup().catch((e) => alert(e.message));
$("btnOlder").onclick = () => loadOlder().catch((e) => alert(e.message));
$("btnSearch").onclick = () => search().catch((e) => alert(e.message));
$("btnClearSearch").onclick = () => clearSearch().catch((e) => alert(e.message));
$("btnAddParticipant").onclick = () => addParticipant().catch((e) => alert(e.message));
$("btnRemoveParticipant").onclick = () => removeParticipant().catch((e) => alert(e.message));
$("sendForm").onsubmit = (e) => sendMessage(e).catch((err) => alert(err.message));

(async function init() {
  if (!state.token) {
    showAuth();
    return;
  }
  try {
    showApp();
    await startHub();
    await loadChats();
  } catch (_) {
    clearSession();
    showAuth("Сессия истекла, войди снова");
  }
})();
