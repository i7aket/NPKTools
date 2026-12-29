// The only JavaScript in the app, and only for what .NET cannot reach by itself: local storage, the
// clipboard and the address bar. Everything else — the calculation, the link, reading a picked file — is
// managed code. Loaded only by a calculator that stores its setup or keeps it in the address.

export function load(key) {
    try {
        return localStorage.getItem(key);
    } catch {
        // Private-browsing modes and blocked site data throw rather than returning null. Losing the
        // saved state is a inconvenience; failing to start the app over it would not be.
        return null;
    }
}

export function save(key, json) {
    try {
        localStorage.setItem(key, json);
        return true;
    } catch {
        return false;
    }
}

export function clear(key) {
    try {
        localStorage.removeItem(key);
    } catch {
        // Nothing to do: it is already unreachable.
    }
}

// Not NavigationManager.NavigateTo: on a page that is not all interactive that fetches the whole page again
// for every edit, and everywhere it asks the navigation guards of the page whether the reader may leave.
// The state is Blazor's own, and it needs it back to tell Back from Forward.
export function address(url) {
    history.replaceState(history.state, '', url);
}

// Somebody pastes a link into the open page. Blazor passes a new fragment on only where its router is
// interactive, which is not so on a page where the calculator alone is. There the browser tells of a pasted link,
// and Blazor's enhanced navigation of one that was clicked.
export function watch(component) {
    const changed = () => component.invokeMethodAsync('OpenAddress', location.href);
    addEventListener('hashchange', changed);
    globalThis.Blazor?.addEventListener?.('enhancedload', changed);
    return {
        stop: () => {
            removeEventListener('hashchange', changed);
            globalThis.Blazor?.removeEventListener?.('enhancedload', changed);
        },
    };
}

export async function copy(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        // Denied permission, or an insecure origin. The caller shows the link so it can be copied by
        // hand, so a false here is a nudge rather than a failure.
        return false;
    }
}

const LANGUAGE_KEY = 'npktools.language';

// The interface language is remembered apart from the recipe, because it belongs to the reader rather
// than to the calculation: a link arriving from another country must not change it.
export function language() {
  try {
    return localStorage.getItem(LANGUAGE_KEY) ?? navigator.language ?? '';
  } catch {
    return navigator.language ?? '';
  }
}

export function setLanguage(tag) {
  try {
    localStorage.setItem(LANGUAGE_KEY, tag);
  } catch {
    // Private browsing refuses to store. The choice then lasts for this tab, which is enough.
  }
}
