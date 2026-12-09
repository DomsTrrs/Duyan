// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll(".duyan-toast").forEach(toast => {
        const dismiss = () => {
            toast.classList.add("is-leaving");
            toast.addEventListener("animationend", () => toast.remove(), { once: true });
        };
        toast.querySelector(".duyan-toast__close").addEventListener("click", dismiss);
        toast.querySelector(".duyan-toast__bar").addEventListener("animationend", dismiss);
    });
});

