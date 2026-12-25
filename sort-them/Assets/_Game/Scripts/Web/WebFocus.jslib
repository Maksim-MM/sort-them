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
        try {
            window.bridge.platform.sdk.adv.hideBannerAdv().catch(function (e) { console.warn('hideBannerAdv failed: ' + e); });
        } catch (e) { console.warn('hideBannerAdv failed: ' + e); }
    }
});
