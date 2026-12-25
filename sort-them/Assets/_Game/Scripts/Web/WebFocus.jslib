mergeInto(LibraryManager.library, {
    SortThemRestoreFocus: function () {
        setTimeout(function () {
            try { window.focus(); } catch (e) {}
            try { if (Module && Module.canvas) Module.canvas.focus(); } catch (e) {}
        }, 0);
    },
    SortThemCanvasHeight: function () {
        try { return Math.round(Module.canvas.getBoundingClientRect().height) | 0; } catch (e) { return 0; }
    },
    SortThemHideYandexBanner: function () {
        var warned = false;
        var warn = function (e) {
            if (!warned) console.warn('hideBannerAdv failed: ' + e);
            warned = true;
        };
        var hide = function () {
            try { window.bridge.platform.sdk.adv.hideBannerAdv().catch(warn); } catch (e) { warn(e); }
        };
        hide();
        if (window.sortThemBannerWatch) return;
        window.sortThemBannerWatch = setInterval(function () {
            try {
                window.bridge.platform.sdk.adv.getBannerAdvStatus().then(function (status) {
                    if (status && status.stickyAdvIsShowing) hide();
                }).catch(warn);
            } catch (e) { warn(e); }
        }, 3000);
    }
});
