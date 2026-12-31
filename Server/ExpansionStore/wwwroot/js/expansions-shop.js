if (/ Servo\//.test(navigator.userAgent)) {
    document.documentElement.classList.add('duckium');
    (function () {
        var tinted = {};

        function readStyle(element, name) {
            var style = element.getAttribute('style') || '';
            var match = new RegExp('(?:^|;)\\s*' + name + '\\s*:\\s*([^;]+)').exec(style);
            return match ? match[1].trim() : '';
        }

        function makeTinted(url, color, done) {
            var key = url + '|' + color;
            var entry = tinted[key];
            if (typeof entry === 'string') {
                done(entry);
                return;
            }
            if (entry) {
                entry.push(done);
                return;
            }
            tinted[key] = [done];
            var image = new Image();
            image.onload = function () {
                var canvas = document.createElement('canvas');
                canvas.width = image.naturalWidth;
                canvas.height = image.naturalHeight;
                var context = canvas.getContext('2d');
                context.drawImage(image, 0, 0);
                context.globalCompositeOperation = 'source-in';
                context.fillStyle = color;
                context.fillRect(0, 0, canvas.width, canvas.height);
                var waiting = tinted[key];
                var data = canvas.toDataURL();
                tinted[key] = data;
                for (var i = 0; i < waiting.length; i++) {
                    waiting[i](data);
                }
            };
            image.onerror = function () {
                tinted[key] = '';
            };
            image.src = url;
        }

        function fixIcon(element) {
            var mask = readStyle(element, 'mask-image') || readStyle(element, '-webkit-mask-image');
            var match = /url\(\s*['"]?([^'")]+)['"]?\s*\)/.exec(mask);
            var color = readStyle(element, 'background-color');
            if (!match || !color) {
                return;
            }
            var named = /^var\(\s*(--[^,)\s]+)/.exec(color);
            if (named) {
                color = getComputedStyle(element).getPropertyValue(named[1]).trim();
                if (!color) {
                    return;
                }
            }
            var key = match[1] + '|' + color;
            if (element.__duckiumKey === key && element.style.backgroundImage.indexOf('data:') >= 0) {
                return;
            }
            element.__duckiumKey = key;
            makeTinted(match[1], color, function (data) {
                if (!data || element.__duckiumKey !== key) {
                    return;
                }
                element.style.backgroundImage = 'url(' + data + ')';
            });
        }

        function fixAll(root) {
            if (!root.querySelectorAll) {
                return;
            }
            if (root.classList && root.classList.contains('textures-icon--tinted')) {
                fixIcon(root);
            }
            var icons = root.querySelectorAll('.textures-icon--tinted');
            for (var i = 0; i < icons.length; i++) {
                fixIcon(icons[i]);
            }
        }

        function start() {
            fixAll(document.body);
            new MutationObserver(function (changes) {
                for (var i = 0; i < changes.length; i++) {
                    var change = changes[i];
                    if (change.type === 'attributes') {
                        if (change.target.classList && change.target.classList.contains('textures-icon--tinted')) {
                            fixIcon(change.target);
                        }
                        continue;
                    }
                    for (var j = 0; j < change.addedNodes.length; j++) {
                        fixAll(change.addedNodes[j]);
                    }
                }
            }).observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['style', 'class'] });
        }

        if (document.body) {
            start();
        } else {
            document.addEventListener('DOMContentLoaded', start);
        }
    })();
    (function () {
        var FOLDER = '/ExpansionStore.Server/shop/';
        var NOISE = { file: 'Animation_NOISE_frames.webp', columns: 4, rows: 6, starts: [], length: 2000, loop: true };
        var STAMP = {
            file: 'Animation_STORE_frames.webp',
            columns: 4,
            rows: 5,
            starts: [0, 1600, 1640, 1680, 1720, 1760, 1800, 1840, 1880, 1920, 1960, 2000, 2040, 2080, 3520, 3560, 3600, 3640],
            length: 3680,
            loop: false
        };
        var keep = [];

        for (var start = 0; start < 24; start++) {
            NOISE.starts.push((start * NOISE.length) / 24);
        }

        [NOISE, STAMP].forEach(function (sheet) {
            var image = new Image();
            image.src = FOLDER + sheet.file;
            keep.push(image);
        });

        function showFrame(video, sheet, frame) {
            var column = frame % sheet.columns;
            var row = Math.floor(frame / sheet.columns);
            video.style.backgroundPosition = (column * 100) / (sheet.columns - 1) + '% ' + (row * 100) / (sheet.rows - 1) + '%';
        }

        function prepare(video, sheet) {
            video.style.backgroundImage = 'url(' + FOLDER + sheet.file + ')';
            video.style.backgroundSize = sheet.columns * 100 + '% ' + sheet.rows * 100 + '%';
            showFrame(video, sheet, 0);
        }

        function play(video, sheet, onEnd) {
            var began = performance.now();
            var shown = 0;

            function step() {
                if (!video.isConnected) {
                    return;
                }

                var time = performance.now() - began;
                if (time >= sheet.length && !sheet.loop) {
                    onEnd();
                    return;
                }

                time = time % sheet.length;
                var frame = 0;
                while (frame + 1 < sheet.starts.length && sheet.starts[frame + 1] <= time) {
                    frame++;
                }
                if (frame !== shown) {
                    shown = frame;
                    showFrame(video, sheet, frame);
                }

                var next = frame + 1 < sheet.starts.length ? sheet.starts[frame + 1] : sheet.length;
                setTimeout(step, Math.max(1, next - time));
            }

            step();
        }

        window.duckiumStamp = function (video) {
            play(video, STAMP, function () {
                video.dispatchEvent(new Event('ended'));
            });
        };

        function fixVideos() {
            var videos = document.querySelectorAll('video');
            for (var i = 0; i < videos.length; i++) {
                var source = videos[i].getAttribute('src') || '';
                if (videos[i].style.backgroundImage) {
                    continue;
                }
                if (source.indexOf('NOISE') >= 0) {
                    prepare(videos[i], NOISE);
                    play(videos[i], NOISE);
                } else if (source.indexOf('STORE') >= 0) {
                    prepare(videos[i], STAMP);
                }
            }
        }

        new MutationObserver(fixVideos).observe(document.documentElement, { childList: true, subtree: true });
    })();
    (function () {
        var BOLD = '0.018em 0 0 currentColor, -0.018em 0 0 currentColor, 0 0.018em 0 currentColor, 0 -0.018em 0 currentColor';
        function fixRules(rules) {
            for (var i = 0; i < rules.length; i++) {
                var rule = rules[i];
                if (rule.cssRules && rule.cssRules.length && !rule.selectorText) {
                    fixRules(rule.cssRules);
                    continue;
                }
                if (!rule.selectorText || !rule.style) {
                    continue;
                }
                var weight = rule.style.getPropertyValue('font-weight');
                var shadow = rule.style.getPropertyValue('text-shadow');
                if (parseInt(weight, 10) >= 600 || weight === 'bold' || weight === 'bolder') {
                    rule.style.setProperty('font-weight', '400');
                    rule.style.setProperty('text-shadow', shadow && shadow !== 'none' ? BOLD + ', ' + shadow : BOLD);
                } else if (shadow && shadow !== 'none' && rule.selectorText.indexOf('purchase-banner__title') >= 0) {
                    rule.style.setProperty('text-shadow', BOLD + ', ' + shadow);
                }
            }
        }

        function fixSheets() {
            for (var i = 0; i < document.styleSheets.length; i++) {
                var sheet = document.styleSheets[i];
                var owner = sheet.ownerNode;
                try {
                    var count = sheet.cssRules.length;
                    if (!owner || count === 0 || owner.__duckiumRules === count) {
                        continue;
                    }
                    owner.__duckiumRules = count;
                    fixRules(sheet.cssRules);
                } catch (error) {
                }
            }
        }

        fixSheets();
        document.addEventListener('DOMContentLoaded', fixSheets);
        window.addEventListener('load', fixSheets);
        document.addEventListener('load', fixSheets, true);
        setInterval(fixSheets, 1000);
    })();
    (function () {
        var SELECTOR = '.button__content, .button__label, .countdown__label, .countdown__value, .truncate, .category-tree-node__label, .category-tree__root-label, .s-category-header__secondary, .s-category-header__primary, .product-card__title, .product-card__subtitle, .product-card__additional-subtitle-desc, .product-horizontal-carousel__name, .product-horizontal-carousel__description, .ticket-body, .catalog-item-purchase__price';
        var pending = false;

        function lastText(element) {
            var walker = document.createTreeWalker(element, NodeFilter.SHOW_TEXT);
            var found = null;
            var node = walker.nextNode();
            while (node) {
                if (node.nodeValue.trim()) {
                    found = node;
                }
                node = walker.nextNode();
            }
            return found;
        }

        function write(node, value) {
            node.__duckiumSet = value;
            if (node.nodeValue !== value) {
                node.nodeValue = value;
            }
        }

        function fits(element) {
            return element.scrollWidth <= element.clientWidth + 1;
        }

        function fit(element, force) {
            var node = lastText(element);
            if (!node) {
                return;
            }
            if (node.__duckiumFull === undefined || node.nodeValue !== node.__duckiumSet) {
                node.__duckiumFull = node.nodeValue;
                force = true;
            }
            var full = node.__duckiumFull;
            var width = element.clientWidth;
            if (width === 0) {
                return;
            }
            if (node.nodeValue === full) {
                if (fits(element)) {
                    element.__duckiumWidth = width;
                    return;
                }
            } else if (!force && element.__duckiumWidth === width) {
                return;
            }
            element.__duckiumWidth = width;
            write(node, full);
            if (fits(element)) {
                return;
            }
            var low = 0;
            var high = full.length;
            while (low < high) {
                var middle = Math.ceil((low + high) / 2);
                node.nodeValue = full.slice(0, middle).replace(/\s+$/, '') + '\u2026';
                if (fits(element)) {
                    low = middle;
                } else {
                    high = middle - 1;
                }
            }
            write(node, full.slice(0, low).replace(/\s+$/, '') + '\u2026');
        }

        function fullText(element) {
            var node = lastText(element);
            if (!node) {
                return '';
            }
            if (node.__duckiumFull === undefined || node.nodeValue !== node.__duckiumSet) {
                node.__duckiumFull = node.nodeValue;
            }
            return node.__duckiumFull;
        }

        function shareRow(row, force) {
            var labels = row.children;
            if (labels.length < 2 || row.clientWidth === 0) {
                return;
            }
            var key = row.clientWidth + '';
            for (var i = 0; i < labels.length; i++) {
                key += '|' + fullText(labels[i]);
            }
            if (!force && row.__duckiumRow === key) {
                return;
            }
            row.__duckiumRow = key;
            var widths = [];
            for (i = 0; i < labels.length; i++) {
                labels[i].style.flex = '';
                var node = lastText(labels[i]);
                if (node) {
                    write(node, node.__duckiumFull);
                }
            }
            for (i = 0; i < labels.length; i++) {
                widths.push(labels[i].getBoundingClientRect().width);
            }
            for (i = 0; i < labels.length; i++) {
                labels[i].style.flex = '0 0 ' + widths[i] + 'px';
            }
        }

        function fitAll(force) {
            pending = false;
            var rows = document.querySelectorAll('.product-card__subtitle-row');
            for (var r = 0; r < rows.length; r++) {
                shareRow(rows[r], force === true);
            }
            var elements = document.querySelectorAll(SELECTOR);
            for (var i = 0; i < elements.length; i++) {
                fit(elements[i], force === true);
            }
        }

        function later() {
            if (!pending) {
                pending = true;
                setTimeout(fitAll, 50);
            }
        }

        function start() {
            fitAll();
            new MutationObserver(function (changes) {
                for (var i = 0; i < changes.length; i++) {
                    var target = changes[i].target;
                    if (changes[i].type === 'characterData' && target.nodeValue === target.__duckiumSet) {
                        continue;
                    }
                    later();
                    return;
                }
            }).observe(document.body, { childList: true, subtree: true, characterData: true });
            window.addEventListener('resize', later);
            setInterval(fitAll, 1000);
            if (document.fonts && document.fonts.ready) {
                document.fonts.ready.then(function () {
                    fitAll(true);
                });
            }
        }

        if (document.body) {
            start();
        } else {
            document.addEventListener('DOMContentLoaded', start);
        }
    })();
}
(function () {
    var RANGE = 75;
    var layer = null;
    var targetX = 0;
    var currentX = 0;
    var running = false;

    function find() {
        layer = document.querySelector('.parallax-wrapper');
        return layer !== null;
    }

    function step() {

        currentX += (targetX - currentX) * 0.06;

        if (layer) {
            layer.style.transform = 'translate3d(' + currentX.toFixed(2) + 'px, 0, 0)';
        }

        if (Math.abs(targetX - currentX) > 0.1) {
            requestAnimationFrame(step);
        } else {
            running = false;
        }
    }

    document.addEventListener('mousemove', function (event) {
        if (layer === null && !find()) {
            return;
        }

        var x = (event.clientX / window.innerWidth) * 2 - 1;
        targetX = -x * RANGE;

        if (!running) {
            running = true;
            requestAnimationFrame(step);
        }
    }, { passive: true });
})();

window.shopExit = function () {
    if (window.vuplex) {
        window.vuplex.postMessage({ type: 'closeShop', payload: {} });
    } else if (typeof window.duckium?.send === 'function') {
        window.duckium.send('CloseShop');
    }
};

(function () {

    function post(message) {
        if (window.vuplex) {
            window.vuplex.postMessage(message);
        }
    }

    window.shopSound = function (name) {
        post({ type: name });
    };

    var voiceGallery;
    var voiceObserver = new MutationObserver(function () {
        if (voiceGallery && !voiceGallery.isConnected) {
            voiceGallery = null;
            voiceObserver.disconnect();
            sendVoicePreview('');
        }
    });

    function sendVoicePreview(soundId) {
        if (typeof window.duckium?.send === 'function') {
            window.duckium.send('VoicePreview', soundId);
        } else {
            post({ type: 'playSoundPreview', soundId: soundId });
        }
    }

    window.shopPlaySoundPreview = function (soundId) {
        voiceGallery = document.querySelector('.product-gallery');
        if (voiceGallery) {
            voiceObserver.observe(document.body, { childList: true, subtree: true });
        }
        sendVoicePreview(soundId);
    };

    window.shopNotify = function (summary, detail) {
        post({ type: 'shopNotification', severity: 'error', summary: summary, detail: detail });
    };

    document.addEventListener('keydown', function (event) {
        if (event.key !== 'Escape') {
            return;
        }

        var mask = document.querySelector('.s-dialog__mask');
        var back = document.querySelector('.catalog-item-nav__back-btn');
        if (mask) {
            mask.click();
        } else if (back) {
            back.click();
        } else {
            window.shopExit();
        }
    });

    var rules = [
        ['.category-tree__root-button', 'MainMenuButtonHover', 'MainMenuButtonClick'],
        ['.category-tree-node__button', 'SubMenuButtonHover', 'SubMenuButtonClick'],
        ['.product-horizontal-carousel__arrow', 'OfferSlideHover', 'OfferSlideClick'],
        ['.product-horizontal-carousel__media', 'OfferCardHover', 'OfferCardClick'],
        ['.s-counter__button', 'ButtonHover', 'PlusButtonClick'],
        ['.button, .btn, .tab, .s-tab-view__tab, .user-balance', 'ButtonHover', 'ButtonClick'],
        ['.product-card', 'OfferCardHover', null],
        ['.product-card > a', null, 'OfferCardClick'],
    ];

    function match(target, index) {
        for (var i = 0; i < rules.length; i++) {
            var element = target.closest && target.closest(rules[i][0]);
            if (element && rules[i][index]) {
                return { element: element, sound: rules[i][index] };
            }
        }

        return null;
    }

    document.addEventListener('mouseover', function (event) {
        var hit = match(event.target, 1);
        if (hit && !(event.relatedTarget && hit.element.contains(event.relatedTarget)) && !hit.element.disabled) {
            window.shopSound(hit.sound);
        }
    }, { passive: true });

    document.addEventListener('click', function (event) {
        var hit = match(event.target, 2);
        if (!hit || hit.element.disabled) {
            return;
        }

        window.shopSound(hit.sound);
        if (hit.sound === 'OfferSlideClick') {
            window.shopSound('OfferSlideAnimationStart');
        }

        var theme = hit.element.dataset && hit.element.dataset.soundTheme;
        if (theme) {
            post({ type: 'shopChangeSoundThemeEvent', theme: theme });
        }
    }, true);

    var dialog = null;

    window.shopPurchaseDialog = function (dotnet) {
        dialog = dotnet;
    };

    function countdown(element) {
        var end = performance.now() + (parseInt(element.dataset.countdownMs, 10) || 0);

        function tick() {
            if (!element.isConnected) {
                return;
            }

            var left = Math.max(0, end - performance.now());
            var minutes = Math.floor(left / 60000);
            var seconds = Math.floor(left / 1000) % 60;
            var millis = Math.floor(left % 1000);
            element.textContent = String(minutes).padStart(2, '0') + ':' + String(seconds).padStart(2, '0') + '.' + String(millis).padStart(3, '0');

            if (left > 0) {
                requestAnimationFrame(tick);
            } else if (dialog) {
                dialog.invokeMethodAsync('CountdownComplete');
            }
        }

        requestAnimationFrame(tick);
    }

    document.addEventListener('animationend', function (event) {
        var image = event.target;
        if (image.tagName === 'VIDEO' || !image.classList.contains('purchase-banner__img--mono') || event.animationName.indexOf('reveal-wipe') === -1) {
            return;
        }

        var media = image.closest('.purchase-banner__media');
        if (media) {
            media.querySelectorAll('.purchase-banner__scanline, video.purchase-banner__img--mono').forEach(function (node) {
                node.style.visibility = 'hidden';
            });

            var accepted = media.querySelector('video.purchase-banner__video:not(.purchase-banner__img--mono)');
            if (accepted) {
                accepted.play().catch(function () {});
                if (window.duckiumStamp) {
                    window.duckiumStamp(accepted);
                }
            }
        }

        if (dialog) {
            dialog.invokeMethodAsync('WipeEnded');
        }
    }, true);

    ['Animation_NOISE_BG_EKRAN_animation_2menshecontrst.webm', 'Animation_STORE_2pt.webm', 'Animation_NOISE_BG_EKRAN.webm'].forEach(function (name) {
        var video = document.createElement('video');
        video.preload = 'auto';
        video.muted = true;
        video.src = '/ExpansionStore.Server/shop/' + name; 
        video.load();
    });

    window.shopSignTransaction = function (transactionId) {
        post({ type: 'needTransactionSign', transactionId: transactionId });
    };

    new MutationObserver(function (mutations) {
        mutations.forEach(function (mutation) {
            mutation.addedNodes.forEach(function (node) {
                if (node.nodeType !== 1) {
                    return;
                }
                if (node.matches('.s-dialog') || node.querySelector('.s-dialog')) {
                    window.shopSound('GenericPopupOpen');
                }
                (node.matches('[data-countdown-ms]') ? [node] : node.querySelectorAll('[data-countdown-ms]')).forEach(countdown);
            });
            mutation.removedNodes.forEach(function (node) {
                if (node.nodeType === 1 && (node.matches('.s-dialog') || node.querySelector('.s-dialog'))) {
                    window.shopSound('GenericPopupClose');
                }
            });
        });
    }).observe(document.documentElement, { childList: true, subtree: true });
})();

(function () {

    function size(grid) {

        for (var pass = 0; pass < 3; pass++) {
            var cell = grid.clientWidth / 4;
            if (!cell) {
                return;
            }

            var height = cell * (parseInt(grid.dataset.rows, 10) || 0);
            if (grid.style.height === height + 'px') {
                break;
            }

            grid.style.setProperty('--grid-cell-height', cell + 'px');
            grid.style.height = height + 'px';
        }

        grid.classList.remove('grid-stack--pending');
    }

    var observer = new ResizeObserver(function (entries) {
        entries.forEach(function (entry) { size(entry.target); });
    });

    var watched = new WeakSet();

    window.shopLayoutMosaic = function () {
        document.querySelectorAll('.grid-stack').forEach(function (grid) {
            size(grid);

            if (!watched.has(grid)) {
                watched.add(grid);
                observer.observe(grid);
            }
        });
    };

    window.shopLayoutMosaic();
})();

(function () {

    function parts(arrow) {
        var carousel = arrow.closest('.product-horizontal-carousel');
        if (!carousel) {
            return null;
        }

        var viewport = carousel.querySelector('.product-horizontal-carousel__viewport');
        var track = carousel.querySelector('.product-horizontal-carousel__track');

        return (viewport && track) ? { carousel: carousel, viewport: viewport, track: track } : null;
    }

    function step(track) {
        var slide = track.firstElementChild;
        if (!slide) {
            return 0;
        }

        var gap = parseFloat(getComputedStyle(track).columnGap) || 0;

        return slide.getBoundingClientRect().width + gap;
    }

    function apply(p, offset) {
        var limit = Math.max(0, p.track.scrollWidth - p.viewport.clientWidth);
        var next = Math.min(Math.max(0, offset), limit);

        p.track.dataset.offset = next;
        p.track.style.transform = 'translateX(' + -next + 'px)';

        var arrows = p.carousel.querySelectorAll('.product-horizontal-carousel__arrow');
        if (arrows.length === 2) {
            arrows[0].disabled = next <= 0;
            arrows[1].disabled = next >= limit - 0.5;
        }
    }

    document.addEventListener('click', function (event) {
        var arrow = event.target.closest && event.target.closest('.product-horizontal-carousel__arrow');
        if (!arrow || arrow.disabled) {
            return;
        }

        var p = parts(arrow);
        if (!p) {
            return;
        }

        var back = arrow === p.carousel.querySelector('.product-horizontal-carousel__arrow');
        var offset = parseFloat(p.track.dataset.offset) || 0;

        apply(p, offset + (back ? -step(p.track) : step(p.track)));
    });

    window.shopLayoutCarousels = function () {
        document.querySelectorAll('.product-horizontal-carousel').forEach(function (carousel) {
            var arrow = carousel.querySelector('.product-horizontal-carousel__arrow');
            var p = arrow && parts(arrow);
            if (p) {
                apply(p, parseFloat(p.track.dataset.offset) || 0);
            }
        });
    };
})();

(function () {
    var posted = false;

    function hideLoader() {
        if (posted || !window.vuplex) {
            return;
        }
        posted = true;
        window.vuplex.postMessage({ type: 'shopHideLoader', payload: {} });
    }
    if (document.readyState === 'complete') {
        hideLoader();
    } else {
        window.addEventListener('load', hideLoader);
    }
})();

document.addEventListener('dragstart', function (event) {
    event.preventDefault();
});

window.addEventListener('click', function (event) {
    if (event.button !== 0 || !(event.altKey || event.ctrlKey || event.shiftKey || event.metaKey)) {
        return;
    }

    var link = event.target && event.target.closest ? event.target.closest('a[href]') : null;
    if (!link) {
        return;
    }

    var url = new URL(link.href, location.href);
    if (url.origin !== location.origin || url.pathname.indexOf('/shop/') !== 0) {
        return;
    }

    event.preventDefault();
    event.stopPropagation();

    var target = url.pathname + url.search + url.hash;
    if (window.Blazor && typeof window.Blazor.navigateTo === 'function') {
        window.Blazor.navigateTo(target);
    } else {
        location.href = target;
    }
}, true);

window.shopPurchased = function (name, count) {
    if (window.vuplex) {
        window.vuplex.postMessage({ type: 'expansionPurchased', name: name, count: count || 1 });
    }
};

window.shopNotifyText = function (text) {
    if (window.vuplex) {
        window.vuplex.postMessage({ type: 'expansionNotify', text: text });
    }
};

(function () {
    var hovered = null;

    function onScreen(image) {
        var place = image.getBoundingClientRect();
        return place.width > 0 && place.bottom > 0 && place.top < window.innerHeight;
    }

    function update() {
        document.querySelectorAll('img[data-moving]').forEach(function (image) {
            var plays = image.dataset.movingMode === 'loop' ? onScreen(image) : hovered !== null && hovered.contains(image);
            var wanted = plays ? image.dataset.moving : image.dataset.still;
            if (wanted && image.getAttribute('src') !== wanted) {
                image.setAttribute('src', wanted);
            }
        });
    }

    document.addEventListener('mouseover', function (event) {
        var card = event.target && event.target.closest ? event.target.closest('.product-card') : null;
        if (card !== hovered) {
            hovered = card;
            update();
        }
    });

    document.documentElement.addEventListener('mouseleave', function () {
        hovered = null;
        update();
    });

    setInterval(update, 300);
})();

(function () {
    if (navigator.userAgent.indexOf('Servo/') < 0) {
        return;
    }

    var WIDTH = 10;
    var bar = document.createElement('div');
    var thumb = document.createElement('div');
    bar.className = 'duckium-scrollbar';
    thumb.className = 'duckium-scrollbar__thumb';
    bar.appendChild(thumb);

    var area = null;
    var barHeight = 0;
    var thumbHeight = 0;
    var dragFrom = null;

    function moveThumb() {
        var most = area.scrollHeight - area.clientHeight;
        var top = most > 0 ? (area.scrollTop / most) * (barHeight - thumbHeight) : 0;
        thumb.style.transform = 'translateY(' + Math.round(top) + 'px)';
    }

    function update() {
        var found = document.querySelector('.main-page__content .panel-with-overlay__scroll');
        var needed = found !== null && found.scrollHeight > found.clientHeight + 1;
        if (found !== null) {
            var padding = needed ? WIDTH + 'px' : '';
            if (found.style.paddingRight !== padding) {
                found.style.paddingRight = padding;
            }
        }
        if (!needed) {
            area = null;
            bar.remove();
            return;
        }

        area = found;
        if (!bar.isConnected) {
            document.body.appendChild(bar);
        }

        var box = area.getBoundingClientRect();
        barHeight = box.height;
        thumbHeight = Math.max(30, Math.round((area.clientHeight / area.scrollHeight) * barHeight));
        bar.style.left = box.right - WIDTH + 'px';
        bar.style.top = box.top + 'px';
        bar.style.height = barHeight + 'px';
        thumb.style.height = thumbHeight + 'px';
        moveThumb();
    }

    document.addEventListener('scroll', function (event) {
        if (area !== null && event.target === area) {
            moveThumb();
        }
    }, true);

    thumb.addEventListener('mousedown', function (event) {
        dragFrom = { y: event.clientY, scroll: area.scrollTop };
        event.preventDefault();
    });

    document.addEventListener('mousemove', function (event) {
        if (dragFrom === null || area === null) {
            return;
        }
        var most = area.scrollHeight - area.clientHeight;
        area.scrollTop = dragFrom.scroll + ((event.clientY - dragFrom.y) * most) / (barHeight - thumbHeight);
        moveThumb();
    });

    document.addEventListener('mouseup', function () {
        dragFrom = null;
    });

    setInterval(update, 100);
})();
