(() => {
    const scene = document.querySelector('[data-auth-scene]');
    if (!scene) return;

    const panel = scene.querySelector('.auth-main');
    let navigating = false;

    // The other page is fetched ahead of time (idle, hover, focus, touch), so the click never waits on the network.
    const cache = new Map();
    const FRESH_MS = 30000;
    const targetUrl = link => {
        const url = new URL(link.href);
        const returnUrl = new URL(location.href).searchParams.get('returnUrl') ||
            panel.querySelector('[name="returnUrl"]')?.value;
        if (returnUrl) url.searchParams.set('returnUrl', returnUrl);
        return url;
    };
    const load = async url => {
        const response = await fetch(url);
        if (!response.ok || response.redirected) throw new Error('Navigation required');
        return new DOMParser().parseFromString(await response.text(), 'text/html');
    };
    const prefetch = link => {
        const url = targetUrl(link);
        const hit = cache.get(url.href);
        if (hit && Date.now() - hit.at < FRESH_MS) return;
        const promise = load(url);
        promise.catch(() => cache.delete(url.href));
        cache.set(url.href, { promise, at: Date.now() });
    };
    const take = url => {
        const hit = cache.get(url.href);
        cache.delete(url.href); // each parsed page is used once, so a later visit always gets a fresh form
        return hit && Date.now() - hit.at < FRESH_MS ? hit.promise : load(url);
    };
    const warm = () => {
        const link = panel.querySelector('[data-auth-switch]');
        if (link) prefetch(link);
    };
    const warmWhenIdle = () => ('requestIdleCallback' in window ? requestIdleCallback(warm, { timeout: 1500 }) : setTimeout(warm, 300));
    const hint = event => {
        const link = event.target.closest?.('[data-auth-switch]');
        if (link) prefetch(link);
    };
    document.addEventListener('pointerover', hint);
    document.addEventListener('focusin', hint);
    document.addEventListener('touchstart', hint, { passive: true });
    warmWhenIdle();

    document.addEventListener('click', async event => {
        const link = event.target.closest('[data-auth-switch]');
        if (!link || event.defaultPrevented || event.button !== 0 || event.ctrlKey ||
            event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        if (navigating) return;
        navigating = true;
        const url = targetUrl(link);
        const pending = take(url);

        // The logo, backdrop and old form all start moving on the click; the destination is known from the link.
        scene.dataset.travelTo = /\/register\/?$/i.test(url.pathname) ? 'register' : 'login';
        scene.classList.add('is-switching');
        panel.inert = true;
        scene.setAttribute('aria-busy', 'true');
        try {
            // Only a genuinely slow response parks the logo in the centre; a normal one is one continuous glide.
            const waiting = setTimeout(() => scene.classList.add('is-waiting'), 700);
            getComputedStyle(panel).opacity;
            const exit = Promise.all(panel.getAnimations().map(animation => animation.finished.catch(() => {})));
            let page;
            try {
                page = await pending;
            } finally {
                clearTimeout(waiting);
            }
            const destination = page.querySelector('[data-auth-scene]');
            if (!destination) throw new Error('Navigation required');
            const registering = destination.classList.contains('is-wide');
            scene.dataset.travelTo = registering ? 'register' : 'login';
            scene.classList.remove('is-waiting');
            await exit;
            panel.replaceChildren(...destination.querySelector('.auth-main').childNodes);
            scene.classList.toggle('is-wide', registering);
            const disclaimer = scene.querySelector('.auth-disclaimer');
            if (disclaimer) disclaimer.hidden = !registering;
            document.title = page.title;
            history.pushState({ kabilinAuth: true }, '', url);
            window.jQuery?.validator?.unobtrusive.parse(panel);
            // Establish the new form's start position while it is still transparent.
            getComputedStyle(panel).transform;
            delete scene.dataset.travelTo;
            scene.classList.remove('is-switching');
            scene.removeAttribute('aria-busy');
            panel.inert = false;
            window.scrollTo({top: 0, behavior: 'instant'});
            const heading = panel.querySelector('h1');
            heading.tabIndex = -1;
            heading.focus({preventScroll: true});
            navigating = false;
            warmWhenIdle();
        } catch {
            location.assign(url.href);
        }
    });

    window.addEventListener('popstate', () => location.replace(location.href));
})();
