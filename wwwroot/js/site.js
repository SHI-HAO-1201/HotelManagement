document.addEventListener("DOMContentLoaded", function () {
    const inventoryModalElement = document.getElementById("roomInventoryModal");
    const inventoryModalBody = document.getElementById("roomInventoryModalBody");
    const inventoryModalTitle = document.getElementById("roomInventoryModalTitle");
    const fullDetailsModal = document.getElementById("roomFullDetailsModal");

    function clearPageTransitionEffects() {
        document.getElementById("pageTransitionOverlay")?.classList.remove("is-leaving");
        document.getElementById("pageTransitionBar")?.classList.remove("is-active");
        document.querySelectorAll(".nav-link.is-clicked").forEach(function (link) {
            link.classList.remove("is-clicked");
        });
    }

    // Navigation transitions must not remain above Bootstrap dialogs.
    document.addEventListener("show.bs.modal", clearPageTransitionEffects);

    // Invoice QR dialogs must sit outside the transformed page animation root;
    // otherwise the body-level Bootstrap backdrop can render above the dialog.
    document.querySelectorAll(".invoice-qr-modal").forEach(function (content) {
        const modal = content.closest(".modal");
        if (modal && modal.parentElement !== document.body) {
            document.body.appendChild(modal);
        }
    });
    document.addEventListener("shown.bs.modal", clearPageTransitionEffects);
    document.addEventListener("click", function (event) {
        if (event.target.closest("[data-bs-toggle='modal'], [data-bs-target]")) {
            clearPageTransitionEffects();
        }
    });
    document.addEventListener("hidden.bs.modal", function () {
        if (!document.querySelector(".modal.show")) {
            document.body.classList.remove("modal-open");
            document.querySelectorAll(".modal-backdrop").forEach(function (backdrop) {
                backdrop.remove();
            });
        }
        clearPageTransitionEffects();
    });


    function closeRoomInventory() {
        if (!inventoryModalElement) return;

        if (inventoryModalBody) inventoryModalBody.scrollTop = 0;
        if (inventoryModalElement.open) inventoryModalElement.close();
        inventoryModalElement.classList.remove("is-open");
        document.body.classList.remove("room-inventory-open");
        clearPageTransitionEffects();
    }

    function openRoomInventory(trigger) {
        if (!inventoryModalElement || !inventoryModalBody || !inventoryModalTitle) return;

        const template = document.getElementById(trigger.dataset.summaryTemplate);
        if (!template) return;

        inventoryModalTitle.textContent = `Thông tin chính phòng ${trigger.dataset.roomNumber}`;
        inventoryModalBody.replaceChildren(template.content.cloneNode(true));
        inventoryModalBody.scrollTop = 0;

        if (typeof inventoryModalElement.showModal === "function") {
            if (!inventoryModalElement.open) inventoryModalElement.showModal();
        } else {
            inventoryModalElement.classList.add("is-open");
        }
        inventoryModalBody.scrollTop = 0;
        inventoryModalElement.scrollTop = 0;
        document.body.classList.add("room-inventory-open");
    }

    inventoryModalElement?.querySelector(".room-inventory-close")?.addEventListener("click", closeRoomInventory);
    inventoryModalElement?.addEventListener("close", function () {
        document.body.classList.remove("room-inventory-open");
        clearPageTransitionEffects();
    });
    inventoryModalElement?.addEventListener("click", function (event) {
        if (event.target === inventoryModalElement) closeRoomInventory();
    });
    const fullDetailsButton = document.getElementById("showRoomFullDetails");
    const closeFullDetails = function () {
        if (fullDetailsModal?.open) fullDetailsModal.close();
        document.body.classList.remove("room-inventory-open");
        clearPageTransitionEffects();
    };

    fullDetailsButton?.addEventListener("click", function () {
        if (!fullDetailsModal) return;
        const body = fullDetailsModal.querySelector(".room-inventory-body");
        if (body) body.scrollTop = 0;
        if (typeof fullDetailsModal.showModal === "function") fullDetailsModal.showModal();
        else fullDetailsModal.classList.add("is-open");
        if (body) body.scrollTop = 0;
        document.body.classList.add("room-inventory-open");
    });
    fullDetailsModal?.querySelector(".room-inventory-close")?.addEventListener("click", closeFullDetails);
    fullDetailsModal?.addEventListener("click", function (event) {
        if (event.target === fullDetailsModal) closeFullDetails();
    });
    fullDetailsModal?.addEventListener("close", function () {
        document.body.classList.remove("room-inventory-open");
        clearPageTransitionEffects();
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && (inventoryModalElement?.open || inventoryModalElement?.classList.contains("is-open"))) {
            closeRoomInventory();
        }
        if (event.key === "Escape" && (fullDetailsModal?.open || fullDetailsModal?.classList.contains("is-open"))) {
            closeFullDetails();
        }
    });

    document.querySelectorAll("[data-summary-template]").forEach(function (trigger) {
        trigger.addEventListener("dblclick", function () {
            openRoomInventory(trigger);
        });

        trigger.addEventListener("keydown", function (event) {
            if (event.key === "Enter" || event.key === " ") {
                event.preventDefault();
                openRoomInventory(trigger);
            }
        });
    });

    const progressBar = document.getElementById("pageTransitionBar");
    const overlay = document.getElementById("pageTransitionOverlay");
    const mainEl = document.querySelector("main");
    const navbar = document.querySelector(".hotel-navbar");
    const heroContent = document.querySelector(".hero-parallax");

    if (mainEl) {
        mainEl.classList.add("page-enter");
    }

    // 1. Tạo thanh tiến độ cuộn vàng ở mép dưới menu
    let scrollLine = null;
    if (navbar) {
        scrollLine = document.createElement("div");
        scrollLine.className = "scroll-progress-line";
        navbar.appendChild(scrollLine);
    }

    window.addEventListener("scroll", function () {
        const scrollTop = window.scrollY || document.documentElement.scrollTop;
        const docHeight = document.documentElement.scrollHeight - document.documentElement.clientHeight;
        if (scrollLine && docHeight > 0) {
            const pct = Math.min(100, Math.max(0, (scrollTop / docHeight) * 100));
            scrollLine.style.width = pct + "%";
        }

        // Parallax nhẹ cho nội dung Hero khi cuộn xuống
        if (heroContent && scrollTop < 550) {
            heroContent.style.transform = `translateY(${scrollTop * 0.14}px)`;
            heroContent.style.opacity = String(Math.max(0.25, 1 - scrollTop / 620));
        }
    }, { passive: true });

    // 2. Hiệu ứng chuyển trang khi nhấn menu
    document.querySelectorAll("a[href]").forEach(function (link) {
        link.addEventListener("click", function (e) {
            const href = link.getAttribute("href");
            if (
                !href ||
                href.startsWith("#") ||
                href.startsWith("javascript:") ||
                link.target === "_blank" ||
                e.ctrlKey ||
                e.metaKey ||
                e.shiftKey
            ) {
                return;
            }

            if (link.classList.contains("nav-link")) {
                link.classList.add("is-clicked");
            }
            if (progressBar) {
                progressBar.classList.add("is-active");
            }
            if (overlay) {
                overlay.classList.add("is-leaving");
            }
        });
    });

    // 3. Hiệu ứng chạy số tự động cho phần thống kê
    function animateCounter(el) {
        const target = parseFloat(el.dataset.countTarget);
        if (isNaN(target)) return;
        const suffix = el.dataset.countSuffix || "";
        const prefix = el.dataset.countPrefix || "";
        const decimals = parseInt(el.dataset.countDecimals || "0", 10);
        const padZero = el.dataset.countPad === "true";
        const duration = 1100;
        const startTime = performance.now();

        function step(now) {
            const progress = Math.min(1, (now - startTime) / duration);
            const eased = 1 - Math.pow(1 - progress, 3);
            const current = target * eased;
            let formatted = decimals > 0 ? current.toFixed(decimals) : Math.round(current).toString();
            if (padZero && formatted.length < 2) {
                formatted = "0" + formatted;
            }
            el.textContent = prefix + formatted + suffix;
            if (progress < 1) {
                requestAnimationFrame(step);
            }
        }
        requestAnimationFrame(step);
    }

    // 4. Hiệu ứng xuất hiện nối tiếp khi cuộn xuống từng phần
    const revealItems = document.querySelectorAll("[data-reveal]");
    if ("IntersectionObserver" in window) {
        const observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    const el = entry.target;
                    const delay = el.getAttribute("data-delay");
                    if (delay) {
                        el.style.setProperty("--reveal-delay", delay + "ms");
                    }
                    el.classList.add("is-visible");

                    el.querySelectorAll("[data-count-target]").forEach(animateCounter);
                    observer.unobserve(el);
                }
            });
        }, { threshold: 0.14, rootMargin: "0px 0px -40px 0px" });

        revealItems.forEach(function (el) {
            observer.observe(el);
        });
    } else {
        revealItems.forEach(function (el) {
            el.classList.add("is-visible");
        });
    }
});
