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
    SortThemLimitFrameRate__deps: ['$Browser'],
    SortThemLimitFrameRate: function (fps) {
        var raf = Browser.requestAnimationFrame;
        var step = 1000 / fps;
        var tolerance = 4;
        var next = 0;
        Browser.requestAnimationFrame = function (func) {
            if (func !== Browser.mainLoop.runner) { raf(func); return; }
            raf(function tick(time) {
                var late = time - next;
                if (late < -tolerance) { raf(tick); return; }
                if (late > step) next = time + step;
                else next += step + (late < tolerance ? late * 0.5 : 0);
                func(time);
            });
        };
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
