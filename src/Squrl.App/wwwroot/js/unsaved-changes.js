window.squrlUnsavedChanges = (() => {
    let isDirty = false;

    let historyGuardActive = false;
    let restoringHistory = false;

    let originalHistoryState = null;
    let guardUrl = null;

    const message =
        "You have unsaved changes. Are you sure you want to leave?";

    function removeHistoryGuard() {
        if (!historyGuardActive) {
            return;
        }

        // Remove our extra history entry without changing the URL.
        history.replaceState(
            originalHistoryState,
            "",
            guardUrl
        );

        historyGuardActive = false;
        originalHistoryState = null;
        guardUrl = null;
    }

    function addHistoryGuard() {
        if (historyGuardActive) {
            return;
        }

        originalHistoryState = history.state;
        guardUrl = location.href;

        const guardState = {
            ...(originalHistoryState &&
            typeof originalHistoryState === "object"
                ? originalHistoryState
                : {}),
            __squrlUnsavedGuard: true
        };

        history.pushState(
            guardState,
            "",
            guardUrl
        );

        historyGuardActive = true;
    }

    function handleClick(event) {
        if (!isDirty || event.defaultPrevented) {
            return;
        }

        if (
            event.button !== 0 ||
            event.ctrlKey ||
            event.shiftKey ||
            event.altKey ||
            event.metaKey
        ) {
            return;
        }

        const target = event.target;

        if (!(target instanceof Element)) {
            return;
        }

        const link = target.closest("a[href]");

        if (!link) {
            return;
        }

        if (
            link.target &&
            link.target.toLowerCase() !== "_self"
        ) {
            return;
        }

        if (
            link.hasAttribute("download") ||
            link.closest('[data-enhance-nav="false"]')
        ) {
            return;
        }

        const targetUrl = new URL(link.href, location.href);

        if (targetUrl.origin !== location.origin) {
            return;
        }

        // Ignore links that only change the fragment.
        if (
            targetUrl.pathname === location.pathname &&
            targetUrl.search === location.search &&
            targetUrl.hash !== location.hash
        ) {
            return;
        }

        if (!window.confirm(message)) {
            event.preventDefault();
            event.stopImmediatePropagation();
            return;
        }

        // The user approved navigation.
        isDirty = false;
        removeHistoryGuard();
    }

    function handlePopState(event) {
        if (restoringHistory) {
            restoringHistory = false;
            event.stopImmediatePropagation();
            return;
        }

        if (!isDirty || !historyGuardActive) {
            return;
        }

        // The browser has moved from our guard entry
        // back to the original entry on this same page.
        event.stopImmediatePropagation();

        if (!window.confirm(message)) {
            // Re-create the guard entry.
            history.pushState(
                {
                    ...(originalHistoryState &&
                    typeof originalHistoryState === "object"
                        ? originalHistoryState
                        : {}),
                    __squrlUnsavedGuard: true
                },
                "",
                guardUrl
            );

            historyGuardActive = true;
            return;
        }

        // Allow the actual Back navigation.
        isDirty = false;
        historyGuardActive = false;

        originalHistoryState = null;
        guardUrl = null;

        history.back();
    }

    function handleBeforeUnload(event) {
        if (!isDirty) {
            return;
        }

        event.preventDefault();
        event.returnValue = "";
    }

    // Capture clicks before Blazor's enhanced-navigation handlers.
    document.addEventListener("click", handleClick, true);

    window.addEventListener("popstate", handlePopState, true);

    window.addEventListener("beforeunload", handleBeforeUnload);

    return {
        setDirty(value) {
            isDirty = value;

            if (value) {
                addHistoryGuard();
            } else {
                removeHistoryGuard();
            }
        },

        isDirty() {
            return isDirty;
        },

        confirmNavigation() {
            return window.confirm(message);
        }
    };
})();
