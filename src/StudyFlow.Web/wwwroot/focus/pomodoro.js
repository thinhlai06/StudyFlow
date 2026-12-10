const settings = document.querySelectorAll("[data-sf-pomodoro] [data-sf-setting]");

for (const input of settings) {
    input.addEventListener("input", () => {
        const invalid = !input.validity.valid;
        input.classList.toggle("is-invalid", invalid);
        input.setAttribute("aria-invalid", String(invalid));
    });
}
