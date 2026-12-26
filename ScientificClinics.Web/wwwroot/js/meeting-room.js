// Built-in meeting room. Uses AgoraRTC 4.23.0 (wwwroot/js/AgoraRTC_N-4.23.0.js). Everything comes from data-*
// attributes of #room; the page only ever holds a short-lived token.
(function () {
    "use strict";
    const room = document.getElementById("room");
    if (!room) return;
    const data = room.dataset;
    const antiforgery = room.querySelector('input[name="__RequestVerificationToken"]').value;
    const byId = (id) => document.getElementById(id);

    function show(text) {
        const box = byId("room-message");
        box.textContent = text;
        box.classList.remove("d-none");
    }

    function post(url, keepalive) {
        return fetch(url, {
            method: "POST",
            keepalive: !!keepalive,
            credentials: "same-origin",
            body: new URLSearchParams({ __RequestVerificationToken: antiforgery })
        });
    }

    // Counts down to a moment fixed on load from the SERVER's seconds, so a wrong PC clock does not matter.
    function countdown(seconds, done) {
        const end = Date.now() + seconds * 1000;
        const tick = () => {
            const left = Math.max(0, Math.round((end - Date.now()) / 1000));
            const label = byId("countdown");
            if (label) label.textContent = Math.floor(left / 60) + ":" + String(left % 60).padStart(2, "0");
            if (left === 0) { clearInterval(timer); done(); }
        };
        const timer = setInterval(tick, 1000);
        tick();
    }

    if (data.state === "TooEarly") {
        countdown(Math.min(Number(data.secondsToOpen) + 1, 2000000), () => location.reload());
        return;
    }
    if (data.state !== "Open") return;

    const client = AgoraRTC.createClient({ mode: "rtc", codec: "vp8" });
    let mic = null, camera = null, screen = null, inCall = false;

    function tile(uid) {
        let element = byId("user-" + uid);
        if (!element) {
            const container = document.createElement("div");
            container.className = "video-container";
            container.id = "user-container-" + uid;
            element = document.createElement("div");
            element.className = "video-player";
            element.id = "user-" + uid;
            container.appendChild(element);
            byId("video-streams").appendChild(container);
        }
        return element;
    }
    const removeTile = (uid) => byId("user-container-" + uid)?.remove();

    client.on("user-published", async (user, mediaType) => {
        await client.subscribe(user, mediaType);
        if (mediaType === "video") user.videoTrack.play(tile(user.uid));
        if (mediaType === "audio") user.audioTrack.play();
    });
    client.on("user-unpublished", (user, mediaType) => { if (mediaType === "video") removeTile(user.uid); });
    client.on("user-left", (user) => removeTile(user.uid));

    // Attendance decides who gets the money, so keep trying and tell the person if it cannot be recorded.
    async function reportJoined() {
        for (let attempt = 0; attempt < 5 && inCall; attempt++) {
            try {
                if ((await post(data.joinedUrl)).ok) return;
            } catch (error) { console.error(error); }
            await new Promise((resolve) => setTimeout(resolve, 3000));
        }
        if (inCall) show("تعذر تسجيل حضورك. غادر الاجتماع ثم ادخل مرة اخرى.");
    }

    async function join() {
        byId("join-btn").disabled = true;
        try {
            await client.join(data.appId, data.channel, data.token, Number(data.uid));
        } catch (error) {
            console.error(error);
            show("تعذر الاتصال بالاجتماع. حدث الصفحة وحاول مرة اخرى.");
            byId("join-btn").disabled = false;
            return;
        }
        inCall = true;
        byId("join-btn").style.display = "none";
        byId("stream-controls").style.display = "flex";
        reportJoined();

        // A missing or blocked device must not stop the other one.
        try { mic = await AgoraRTC.createMicrophoneAudioTrack(); await client.publish(mic); }
        catch (error) { console.error(error); show("لا يمكن استخدام الميكروفون."); }
        try { camera = await AgoraRTC.createCameraVideoTrack(); camera.play(tile(data.uid)); await client.publish(camera); }
        catch (error) { console.error(error); show("لا يمكن استخدام الكاميرا."); }
    }

    async function leave(report) {
        if (!inCall) return;
        inCall = false;
        for (const track of [mic, camera, screen]) { track?.stop(); track?.close(); }
        mic = camera = screen = null;
        await client.leave();
        byId("video-streams").replaceChildren();
        byId("stream-controls").style.display = "none";
        byId("join-btn").style.display = "";
        byId("join-btn").disabled = false;
        if (report) await post(data.leftUrl);
    }

    async function stopSharing() {
        if (!screen) return;
        await client.unpublish(screen);
        screen.close();
        screen = null;
        byId("screen-btn").textContent = "مشاركة الشاشة";
        if (camera) { await client.publish(camera); camera.play(tile(data.uid)); }
    }

    async function toggleScreen() {
        if (screen) return stopSharing();
        try {
            const track = await AgoraRTC.createScreenVideoTrack({}, "disable");
            if (camera) { await client.unpublish(camera); camera.stop(); }
            screen = track;
            await client.publish(screen);
            screen.play(tile(data.uid));
            screen.on("track-ended", stopSharing);
            byId("screen-btn").textContent = "ايقاف المشاركة";
        } catch (error) {
            console.error(error);   // the person closed the screen picker
        }
    }

    async function toggle(track, button, onText, offText) {
        if (!track) return;
        const muted = !track.muted;
        await track.setMuted(muted);
        button.textContent = muted ? offText : onText;
    }

    byId("join-btn").addEventListener("click", join);
    byId("leave-btn").addEventListener("click", () => leave(true));
    byId("mic-btn").addEventListener("click", (e) => toggle(mic, e.target, "كتم الصوت", "تشغيل الصوت"));
    byId("camera-btn").addEventListener("click", (e) => toggle(camera, e.target, "ايقاف الكاميرا", "تشغيل الكاميرا"));
    byId("screen-btn").addEventListener("click", toggleScreen);
    window.addEventListener("pagehide", () => { if (inCall) post(data.leftUrl, true); });

    countdown(Number(data.secondsToClose), async () => {
        try { await leave(true); } finally { location.assign(data.backUrl); }
    });
})();
