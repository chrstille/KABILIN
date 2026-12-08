(() => {
    const scene = document.querySelector('[data-auth-scene]');
    if (!scene) return;

    const panel = scene.querySelector('.auth-main');
    let navigating = false;

    document.addEventListener('click', async event => {
        const link = event.target.closest('[data-auth-switch]');
        if (!link || event.defaultPrevented || event.button !== 0 || event.ctrlKey ||
            event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        if (navigating) return;
        navigating = true;
        const url = new URL(link.href);
        const returnUrl = new URL(location.href).searchParams.get('returnUrl') ||
            panel.querySelector('[name="returnUrl"]')?.value;
        if (returnUrl) url.searchParams.set('returnUrl', returnUrl);

        scene.classList.add('is-switching');
        panel.inert = true;
        scene.setAttribute('aria-busy', 'true');
        try {
            // A quick response gets one uninterrupted glide. Centre the logo only on a slow connection.
            const waiting = setTimeout(() => scene.classList.add('is-waiting'), 180);
            getComputedStyle(panel).opacity;
            const exit = Promise.all(panel.getAnimations().map(animation => animation.finished.catch(() => {})));
            let html;
            try {
                const response = await fetch(url);
                if (!response.ok || response.redirected) throw new Error('Navigation required');
                html = await response.text();
            } finally {
                clearTimeout(waiting);
            }
            const page = new DOMParser().parseFromString(html, 'text/html');
            const destination = page.querySelector('[data-auth-scene]');
            if (!destination) throw new Error('Navigation required');
            const registering = destination.classList.contains('is-wide');
            scene.dataset.travelTo = registering ? 'register' : 'login';
            scene.classList.remove('is-waiting');
            await exit;
            panel.replaceChildren(...destination.querySelector('.auth-main').childNodes);
            scene.classList.toggle('is-wide', registering);
            scene.querySelector('.auth-disclaimer').hidden = !registering;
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
        } catch {
            location.assign(url.href);
        }
    });

    window.addEventListener('popstate', () => location.replace(location.href));
})();
