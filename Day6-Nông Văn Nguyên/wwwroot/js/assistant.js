(() => {
    const form = document.getElementById("chat-form");
    const input = form.querySelector("textarea");
    const submit = form.querySelector("button");
    const chat = document.getElementById("conversation");
    let history = [];

    function showMessage(text, style) {
        const bubble = document.createElement("p");
        bubble.className = "rounded-3 p-3 shadow-sm text-break " + style;
        bubble.style.whiteSpace = "pre-wrap";
        bubble.textContent = text;
        chat.appendChild(bubble);
        chat.scrollTop = chat.scrollHeight;
        return bubble;
    }

    input.addEventListener("keydown", event => {
        if (event.key === "Enter" && !event.shiftKey && !event.isComposing) {
            event.preventDefault();
            form.requestSubmit();
        }
    });

    form.addEventListener("submit", async event => {
        event.preventDefault();
        const question = input.value.trim();
        if (!question || submit.disabled) return;

        const data = new FormData(form);
        for (const message of [...history, question]) data.append("messages", message);

        submit.disabled = true;
        input.disabled = true;
        input.value = "";
        showMessage(question, "bg-primary text-white ms-4");
        const reply = showMessage("Đang trả lời…", "bg-white me-4");

        try {
            const response = await fetch(form.action, { method: "POST", body: data });
            if (response.redirected || response.status === 401) {
                throw new Error("Phiên đăng nhập đã hết. Hãy đăng nhập lại.");
            }
            if (response.status === 429) throw new Error("Bạn đã gửi 10 câu trong một phút. Hãy chờ một chút.");
            if (!response.ok) {
                const knownError = [400, 502, 503, 504].includes(response.status)
                    && response.headers.get("content-type")?.startsWith("text/plain");
                const message = knownError ? await response.text() : "";
                throw new Error(message && message.length <= 200 && !/[\r\n]/.test(message)
                    ? message : "Trợ lý đang gặp lỗi. Vui lòng thử lại sau.");
            }

            const { answer } = await response.json();
            reply.textContent = answer;
            history = [...history, question, answer.slice(0, 2000)].slice(-6);
        } catch (error) {
            input.value = question;
            reply.classList.add("text-danger");
            reply.textContent = error instanceof TypeError ? "Không thể kết nối máy chủ." : error.message;
        } finally {
            submit.disabled = false;
            input.disabled = false;
            chat.scrollTop = chat.scrollHeight;
            if (form.closest(".offcanvas.show")) input.focus();
        }
    });
})();
