(() => {
  const header = document.getElementById("siteHeader");
  if (header) {
    window.addEventListener("scroll", () => {
      header.style.boxShadow = window.scrollY > 8 ? "0 10px 30px rgba(18,17,15,.08)" : "none";
    }, { passive: true });
  }

  const toastMsg = document.body.dataset.toast;
  if (toastMsg) {
    const t = document.createElement("div");
    t.className = "toast show";
    t.textContent = toastMsg;
    document.body.appendChild(t);
    setTimeout(() => t.classList.remove("show"), 2500);
  }

  const sheet = document.getElementById("searchSheet");
  const openBtn = document.getElementById("searchOpen");
  const closeBtn = document.getElementById("searchClose");
  const input = document.getElementById("mobileSearch");

  const openSearch = () => {
    if (!sheet) return;
    sheet.hidden = false;
    document.body.classList.add("search-open");
    requestAnimationFrame(() => input?.focus());
  };
  const closeSearch = () => {
    if (!sheet) return;
    sheet.hidden = true;
    document.body.classList.remove("search-open");
  };

  openBtn?.addEventListener("click", openSearch);
  closeBtn?.addEventListener("click", closeSearch);
  sheet?.addEventListener("click", (e) => {
    if (e.target === sheet) closeSearch();
  });
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape") closeSearch();
  });

  const video = document.getElementById("heroVideo");
  if (video) {
    const reduce = matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduce) {
      video.removeAttribute("autoplay");
      video.pause();
    } else {
      const reveal = () => video.classList.add("is-live");
      video.addEventListener("playing", reveal, { once: true });
      const start = () => video.play().catch(() => {});
      if (video.readyState >= 2) start();
      else video.addEventListener("canplay", start, { once: true });
    }
  }
})();
