document.addEventListener("DOMContentLoaded", function () {
    const toggle = document.querySelector(".category-toggle");
    const list = document.querySelector(".category-list");

    toggle.addEventListener("click", function () {
        list.classList.toggle("show");
        toggle.classList.toggle("active");
    });
});
