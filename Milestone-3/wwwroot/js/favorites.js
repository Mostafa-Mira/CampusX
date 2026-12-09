document.querySelectorAll(".favorite-form").forEach(form => {
    const button = form.querySelector("button");
    const label = button.querySelector(".favorite-label");
    const initialText = label.textContent;

    form.addEventListener("submit", event => {
        if (button.disabled) {
            event.preventDefault();
            return;
        }

        button.disabled = true;
        label.textContent = "Saving…";
    });

    window.addEventListener("pageshow", () => {
        button.disabled = false;
        label.textContent = initialText;
    });
});
