import { dotnet } from "./_framework/dotnet.js";
import * as bridge from "./_content/CushtyUI.Web.BrowserWasm/browserwasm-bridge.mjs";

// CushtyUI's script passes a finger on as a mouse, which can't scroll by dragging. This gives the app the first finger
// as a touch, before that script hears of it.
function passTouches(canvas, host) {
    let finger = null;
    let from = null;
    const steps = { pointerdown: 0, pointermove: 1, pointerup: 2, pointercancel: 3 };
    for (const [name, step] of Object.entries(steps)) {
        window.addEventListener(name, (e) => {
            if (e.pointerType !== "touch" || e.target !== canvas) {
                return;
            }
            e.stopImmediatePropagation();
            e.preventDefault(); // no mouse events after it, which would take the focus from a text field
            if (step === 0 && finger === null) {
                finger = e.pointerId;
                from = e;
            }
            if (e.pointerId === finger) {
                const box = canvas.getBoundingClientRect();
                const x = e.clientX - box.left, y = e.clientY - box.top;
                host.OnTouch(step, x, y);
                if (step === 2 && Math.hypot(e.clientX - from.clientX, e.clientY - from.clientY) < 10) {
                    bridge.tapped(x, y);
                }
                finger = step < 2 ? finger : null;
            }
        }, { capture: true });
    }
}

// A phone's keyboard covers the page without changing its size. This keeps the app in the part that shows, and undoes the
// browser's own scrolling to the field: the app does that.
function followKeyboard(canvas) {
    const view = window.visualViewport;
    if (!view) {
        return;
    }
    const fit = () => {
        if (view.scale > 1.01) {
            return; // zoomed in by the reader
        }
        canvas.style.height = window.innerHeight - view.height > 1 ? `${view.height}px` : "";
        window.scrollTo(0, 0);
    };
    view.addEventListener("resize", fit);
    view.addEventListener("scroll", fit);
}

const status = document.getElementById("status");
try {
    const { setModuleImports, getAssemblyExports, runMain } = await dotnet.create();
    setModuleImports("cushtyui-browserwasm", bridge);
    const host = (await getAssemblyExports("CushtyApps")).CushtyUI.Web.BrowserWasm.BrowserWasmHost;

    await runMain(); // the app's own file, whose CushtyApp.Run says what to show
    const canvas = document.getElementById("app");
    passTouches(canvas, host);
    followKeyboard(canvas);
    await bridge.mountCanvas(canvas, host);
    requestAnimationFrame(() => status.remove());
} catch (error) {
    status.textContent = `The app didn't start: ${error.message ?? error}`;
    throw error;
}
