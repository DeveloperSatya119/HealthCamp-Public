// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

document.addEventListener("DOMContentLoaded", () => {
  const ensureAppLoader = () => {
    let overlay = document.getElementById("appLoaderOverlay");
    if (overlay) {
      return overlay;
    }

    overlay = document.createElement("div");
    overlay.id = "appLoaderOverlay";
    overlay.className = "app-loader-overlay";
    overlay.setAttribute("aria-hidden", "true");
    overlay.innerHTML = `
      <div class="app-loader-card" role="status" aria-live="polite">
        <span class="spinner-border spinner-border-sm text-primary" aria-hidden="true"></span>
        <span id="appLoaderText">Loading...</span>
      </div>
    `;
    document.body.appendChild(overlay);
    return overlay;
  };

  const showAppLoader = (text) => {
    const overlay = ensureAppLoader();
    const message = overlay.querySelector("#appLoaderText");
    if (message) {
      message.textContent = text || "Loading...";
    }

    overlay.classList.add("active");
    document.body.classList.add("app-loading");
  };

  const hideAppLoader = () => {
    const overlay = document.getElementById("appLoaderOverlay");
    overlay?.classList.remove("active");
    document.body.classList.remove("app-loading");
  };

  window.showAppLoader = showAppLoader;
  window.hideAppLoader = hideAppLoader;

  window.addEventListener("pageshow", () => {
    hideAppLoader();
  });

  document.querySelectorAll("a[data-app-loader='true']").forEach((link) => {
    link.addEventListener("click", (event) => {
      if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
        return;
      }

      const text = link.dataset.appLoaderText || "Loading...";
      showAppLoader(text);
      if (link.target === "_blank") {
        window.setTimeout(hideAppLoader, 1800);
      }
    });
  });

  document.querySelectorAll("form[data-app-loader-form='true']").forEach((form) => {
    form.addEventListener("submit", () => {
      if (window.jQuery?.validator && !window.jQuery(form).valid()) {
        return;
      }
      if (typeof form.checkValidity === "function" && !form.checkValidity()) {
        return;
      }

      const text = form.dataset.appLoaderText || "Loading...";
      showAppLoader(text);
    });
  });

  document.querySelectorAll(".toast").forEach((toastElement) => {
    bootstrap.Toast.getOrCreateInstance(toastElement).show();
  });

  document.querySelectorAll("form[data-loading-form]").forEach((form) => {
    form.addEventListener("submit", () => {
      if (window.jQuery?.validator && !window.jQuery(form).valid()) {
        return;
      }

      const submitButton = form.querySelector("button[type='submit']");
      if (!submitButton || submitButton.dataset.loading === "true") {
        return;
      }

      submitButton.dataset.loading = "true";
      submitButton.dataset.originalHtml = submitButton.innerHTML;
      submitButton.disabled = true;
      submitButton.innerHTML = `
        <span class="spinner-border spinner-border-sm me-2" aria-hidden="true"></span>
        <span>${submitButton.dataset.loadingText || "Saving..."}</span>
      `;

      form.querySelectorAll("button[type='submit']").forEach((button) => {
        button.disabled = true;
      });
    });
  });

  const shell = document.getElementById("adminShell");
  const toggle = document.getElementById("sidebarToggle");

  if (!shell || !toggle) {
    return;
  }

  const setCollapsed = (isCollapsed) => {
    shell.classList.toggle("sidebar-collapsed", isCollapsed);
    toggle.setAttribute("aria-expanded", String(!isCollapsed));
    toggle.setAttribute("aria-label", isCollapsed ? "Expand sidebar" : "Collapse sidebar");
    localStorage.setItem("adminSidebarCollapsed", String(isCollapsed));
  };

  setCollapsed(localStorage.getItem("adminSidebarCollapsed") === "true");
  toggle.addEventListener("click", () => {
    setCollapsed(!shell.classList.contains("sidebar-collapsed"));
  });

  document.querySelectorAll(".admin-menu-toggle").forEach((menuToggle) => {
    menuToggle.addEventListener("click", () => {
      if (shell.classList.contains("sidebar-collapsed")) {
        setCollapsed(false);
      }

      const group = menuToggle.closest(".admin-menu-group");
      const isOpen = group.classList.toggle("open");
      menuToggle.setAttribute("aria-expanded", String(isOpen));
    });
  });
});
